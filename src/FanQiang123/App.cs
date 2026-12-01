// 翻墙123 桌面客户端（WinForms + WebView2）
// ---------------------------------------------------------------------------
// 最简形态：一个窗口套网页，无地址栏、无标签、无菜单。
//
// 启动顺序（重要）：
//   1. 检查条款是否已同意；未同意则弹条款框，不同意直接退出
//   2. 解析启动地址
//   3. 显示主窗口
//
// 安全策略：
//   · 只允许白名单域名，站外链接交给系统浏览器
//   · 禁止右键菜单 / 开发者工具 / 浏览器快捷键 / 缩放
//   · 拒绝摄像头、麦克风、定位、通知等权限
//   · 禁止新开窗口
//   · 无托盘、无后台常驻，关窗即退
//
// 启动地址解析顺序：
//   1. 命令行：翻墙123.exe --url http://127.0.0.1:8899/
//   2. 同目录 config.ini 的 url=
//   3. 内置默认
//
// 依赖：WebView2 Runtime（Win11 自带；Win10 装一次）
// ---------------------------------------------------------------------------

using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace FanQiang123
{
    static class Program
    {
        // 允许访问的主域名（中文域名在 WebView2 内会规范化为 punycode）
        static readonly string[] ALLOWED_HOSTS = new string[]
        {
            "xn--123-rw7eh25o.com",   // 翻墙123.com
            "127.0.0.1",
            "localhost",
        };

        // 默认启动地址（正式站点）
        internal const string START_URL = "https://翻墙123.com/";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // ── 第一步：条款门槛（必须在主窗口之前）──
            if (!TermsForm.AlreadyAccepted())
            {
                using (var terms = new TermsForm())
                {
                    DialogResult r = terms.ShowDialog();
                    if (r != DialogResult.OK)
                    {
                        // 用户不同意：直接退出，不写标记
                        return;
                    }
                }
            }

            // ── 第二步：解析地址 ──
            string startUrl = ResolveStartUrl(args);

            // ── 第三步：主窗口 ──
            try
            {
                Application.Run(new MainForm(startUrl));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "启动失败：" + Environment.NewLine + Environment.NewLine + ex.Message +
                    Environment.NewLine + Environment.NewLine +
                    "若提示缺少 WebView2，请安装：" + Environment.NewLine +
                    "https://developer.microsoft.com/microsoft-edge/webview2/",
                    "翻墙123", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 地址来源优先级：命令行 > config.ini > 默认
        static string ResolveStartUrl(string[] args)
        {
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--url", StringComparison.OrdinalIgnoreCase)
                        && i + 1 < args.Length)
                        return args[i + 1];
                }

                string dir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
                string ini = Path.Combine(dir, "config.ini");

                if (File.Exists(ini))
                {
                    foreach (string raw in File.ReadAllLines(ini))
                    {
                        string line = raw.Trim();
                        if (line.StartsWith("url=", StringComparison.OrdinalIgnoreCase))
                        {
                            string v = line.Substring(4).Trim();
                            if (v.Length > 0) return v;
                        }
                    }
                }
            }
            catch { }

            return START_URL;
        }

        public static bool IsAllowed(Uri uri)
        {
            if (uri == null) return false;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;

            string h = uri.Host.ToLowerInvariant();

            foreach (string allow in ALLOWED_HOSTS)
            {
                string a = allow.ToLowerInvariant();
                if (h == a || h.EndsWith("." + a)) return true;
            }

            // 中文域名兜底：转 punycode 再比一次
            try
            {
                string ascii = new System.Globalization.IdnMapping()
                    .GetAscii(uri.Host).ToLowerInvariant();
                foreach (string allow in ALLOWED_HOSTS)
                {
                    string a = allow.ToLowerInvariant();
                    if (ascii == a || ascii.EndsWith("." + a)) return true;
                }
            }
            catch { }

            return false;
        }
    }

    class MainForm : Form
    {
        private WebView2 webView;
        private DownloadBar downloadBar;
        private readonly string startUrl;


        public MainForm(string url)
        {
            startUrl = url;

            Text = "翻墙123";
            Width = 1280;
            Height = 820;
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(9, 9, 13);
            Icon = LoadIconSafe();

            downloadBar = new DownloadBar();
            downloadBar.Dock = DockStyle.Top;
            Controls.Add(downloadBar);

            webView = new WebView2();
            webView.Dock = DockStyle.Fill;
            Controls.Add(webView);
            webView.BringToFront();     // 让网页占据剩余空间，下载条在顶部

            Load += async (s, e) => await InitAsync();
        }

        private static Icon LoadIconSafe()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }

        /* 处理站外链接：
           · 看起来是安装包/压缩包 → 用内置下载器下载，显示进度
           · 其他网页 → 交给系统默认浏览器 */
        private void HandleExternal(string url)
        {
            try
            {
                if (Downloader.LooksLikeFile(url))
                {
                    Downloader.StartAsync(url, downloadBar);
                }
                else
                {
                    System.Diagnostics.Process.Start(url);
                }
            }
            catch (Exception ex)
            {
                downloadBar.Fail(ex.Message);
            }
        }

        private async System.Threading.Tasks.Task InitAsync()
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, null, null);
                await webView.EnsureCoreWebView2Async(env);

                var core = webView.CoreWebView2;
                var s = core.Settings;

                s.AreDefaultContextMenusEnabled = false;
                s.AreDevToolsEnabled = false;
                s.IsStatusBarEnabled = false;
                s.AreBrowserAcceleratorKeysEnabled = false;
                s.IsZoomControlEnabled = false;
                s.IsPasswordAutosaveEnabled = false;
                s.IsGeneralAutofillEnabled = false;
                s.IsSwipeNavigationEnabled = false;

                core.NavigationStarting += (sender, e) =>
                {
                    Uri uri;
                    if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out uri)) return;

                    if (!Program.IsAllowed(uri))
                    {
                        e.Cancel = true;
                        HandleExternal(uri.AbsoluteUri);
                    }
                };

                /* ---------- 下载处理 ----------
                   客户端没有浏览器自带的下载管理器，用户点了「下载」后
                   文件确实落盘了，但界面上没有任何反馈，不知道下到哪。
                   这里接管下载：默认存到「下载」文件夹，显示进度，
                   完成后可一键打开所在目录。 */
                core.DownloadStarting += (sender, e) =>
                {
                    try
                    {
                        string dir = DownloadBar.DownloadsFolder();
                        System.IO.Directory.CreateDirectory(dir);

                        string suggested = e.ResultFilePath;
                        string name = string.IsNullOrEmpty(suggested)
                            ? "download.bin"
                            : System.IO.Path.GetFileName(suggested);

                        // 重名时加序号，避免覆盖
                        string target = System.IO.Path.Combine(dir, name);
                        if (System.IO.File.Exists(target))
                        {
                            string stem = System.IO.Path.GetFileNameWithoutExtension(name);
                            string ext = System.IO.Path.GetExtension(name);
                            int i = 1;
                            while (System.IO.File.Exists(target))
                            {
                                target = System.IO.Path.Combine(dir, stem + " (" + i + ")" + ext);
                                i++;
                            }
                        }

                        e.ResultFilePath = target;
                        // 不再按 Id 索引，直接用 op.ResultFilePath

                        downloadBar.Begin(name);

                        var op = e.DownloadOperation;
                        op.BytesReceivedChanged += (s2, a2) =>
                        {
                            try { downloadBar.Progress((long)op.BytesReceived, (long)op.TotalBytesToReceive); }
                            catch { }
                        };
                        op.StateChanged += (s2, a2) =>
                        {
                            try
                            {
                                if (op.State == Microsoft.Web.WebView2.Core.CoreWebView2DownloadState.Completed)
                                {
                                    downloadBar.Complete(op.ResultFilePath);
                                }
                                else if (op.State == Microsoft.Web.WebView2.Core.CoreWebView2DownloadState.Interrupted)
                                {
                                    downloadBar.Fail(op.InterruptReason.ToString());
                                }
                            }
                            catch { }
                        };
                    }
                    catch (Exception ex)
                    {
                        downloadBar.Fail(ex.Message);
                    }
                };
                /* ---------- 新窗口请求 ----------
                   站点的「确认下载」用 window.open(url, '_blank') 触发。
                   早期版本直接 Handled = true 丢弃请求，导致点下载毫无反应。
                   现在分两种情况：
                     · 是安装包/压缩包等文件 → 用内置下载器拉取，显示进度
                     · 普通网页 → 交给系统默认浏览器打开 */
                core.NewWindowRequested += (sender, e) =>
                {
                    e.Handled = true;

                    Uri uri;
                    if (Uri.TryCreate(e.Uri, UriKind.Absolute, out uri))
                    {
                        if (Program.IsAllowed(uri))
                        {
                            // 站内链接：直接在当前窗口导航
                            webView.Source = uri;
                        }
                        else
                        {
                            HandleExternal(uri.AbsoluteUri);
                        }
                    }
                };

                core.PermissionRequested += (sender, e) =>
                {
                    e.State = CoreWebView2PermissionState.Deny;
                };

                core.ProcessFailed += (sender, e) =>
                {
                    if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
                    {
                        MessageBox.Show("内置浏览器进程意外退出，请重新打开。", "翻墙123",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        Close();
                    }
                };

                // 允许按 F11 全屏（唯一保留的快捷键）
                webView.KeyDown += (sender, e) =>
                {
                    if (e.KeyCode == Keys.F11)
                    {
                        FormBorderStyle = FormBorderStyle.None;
                        WindowState = FormWindowState.Maximized;
                    }
                    else if (e.KeyCode == Keys.Escape && FormBorderStyle == FormBorderStyle.None)
                    {
                        FormBorderStyle = FormBorderStyle.Sizable;
                        WindowState = FormWindowState.Normal;
                    }
                };

                webView.Source = new Uri(startUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "内置浏览器初始化失败：" + Environment.NewLine + Environment.NewLine + ex.Message +
                    Environment.NewLine + Environment.NewLine +
                    "请确认已安装 WebView2 Runtime（Win11 自带）。" + Environment.NewLine +
                    "下载：https://developer.microsoft.com/microsoft-edge/webview2/",
                    "翻墙123", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }
    }
}
