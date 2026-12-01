// 下载管理条：显示下载进度、完成后可打开文件夹
// ---------------------------------------------------------------------------
// 为什么需要：
//   客户端是网页容器，没有浏览器自带的下载管理器。
//   用户在站内点「下载」后，文件确实存到了硬盘，但窗口里没有任何提示，
//   用户不知道下载到哪、是否成功。
//
// 本组件：
//   · 顶部叠一条细进度条，显示文件名与百分比
//   · 下载完成后显示「已完成 点此打开文件夹」，点击打开所在目录
//   · 失败时显示原因
// ---------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FanQiang123
{
    class DownloadBar : Panel
    {
        private Label lblName;
        private Label lblAction;
        private ProgressBar bar;
        private Button btnClose;

        private string currentPath;

        public DownloadBar()
        {
            Visible = false;
            Height = 44;
            Dock = DockStyle.Top;
            BackColor = Color.FromArgb(22, 24, 30);
            Padding = new Padding(14, 0, 10, 0);

            lblName = new Label();
            lblName.AutoSize = false;
            lblName.Height = 44;
            lblName.Width = 460;
            lblName.TextAlign = ContentAlignment.MiddleLeft;
            lblName.ForeColor = Color.FromArgb(225, 225, 232);
            lblName.Font = new Font("Microsoft YaHei UI", 9F);
            lblName.Text = "正在下载…";
            Controls.Add(lblName);

            bar = new ProgressBar();
            bar.Height = 6;
            bar.Width = 160;
            bar.Maximum = 100;
            bar.Value = 0;
            bar.Top = 19;
            Controls.Add(bar);

            lblAction = new Label();
            lblAction.AutoSize = false;
            lblAction.Height = 44;
            lblAction.Width = 250;
            lblAction.TextAlign = ContentAlignment.MiddleLeft;
            lblAction.ForeColor = Color.FromArgb(56, 189, 248);
            lblAction.Cursor = Cursors.Hand;
            lblAction.Font = new Font("Microsoft YaHei UI", 9F);
            lblAction.Text = "";
            lblAction.Click += (s, e) => OpenFolder();
            Controls.Add(lblAction);

            btnClose = new Button();
            btnClose.Text = "×";
            btnClose.Width = 30;
            btnClose.Height = 30;
            btnClose.Top = 7;
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.BackColor = Color.Transparent;
            btnClose.ForeColor = Color.FromArgb(150, 150, 160);
            btnClose.Font = new Font("Microsoft YaHei UI", 12F);
            btnClose.Cursor = Cursors.Hand;
            btnClose.Click += (s, e) => { Visible = false; };
            Controls.Add(btnClose);

            Resize += (s, e) => LayoutChildren();
            LayoutChildren();
        }

        private void LayoutChildren()
        {
            int x = 14;

            // 名称占剩余宽度
            int actionW = 250;
            int barW = 160;
            int closeW = 32;

            lblName.Left = x;
            lblName.Width = Math.Max(120, Width - x - actionW - barW - closeW - 40);

            bar.Left = lblName.Left + lblName.Width + 12;

            lblAction.Left = bar.Left + barW + 14;
            lblAction.Width = actionW;

            btnClose.Left = Width - closeW - 6;
        }

        public void Begin(string fileName)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Begin(fileName))); return; }

            currentPath = null;
            Visible = true;
            lblName.Text = "正在下载 " + fileName;
            lblAction.Text = "0%";
            lblAction.ForeColor = Color.FromArgb(160, 160, 170);
            bar.Value = 0;
            bar.Visible = true;
            LayoutChildren();
        }

        public void Progress(long received, long total)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Progress(received, total))); return; }
            if (!Visible) Visible = true;

            if (total > 0)
            {
                int pct = (int)(received * 100 / total);
                if (pct < 0) pct = 0;
                if (pct > 100) pct = 100;
                bar.Value = pct;
                lblAction.Text = pct + "%  " + Fmt(received) + " / " + Fmt(total);
            }
            else
            {
                lblAction.Text = Fmt(received);
            }
            lblAction.ForeColor = Color.FromArgb(160, 160, 170);
        }

        public void Complete(string filePath)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Complete(filePath))); return; }

            currentPath = filePath;
            Visible = true;
            bar.Visible = false;
            bar.Value = 100;

            string name = Path.GetFileName(filePath);
            long size = 0;
            try { size = new FileInfo(filePath).Length; } catch { }

            lblName.Text = "下载完成：" + name + "  (" + Fmt(size) + ")";
            lblAction.Text = "点此打开所在文件夹  →";
            lblAction.ForeColor = Color.FromArgb(56, 189, 248);
            LayoutChildren();
        }

        public void Fail(string reason)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Fail(reason))); return; }

            Visible = true;
            bar.Visible = false;
            lblName.Text = "下载失败";
            lblAction.Text = (reason ?? "").Length > 40 ? (reason ?? "").Substring(0, 40) : (reason ?? "");
            lblAction.ForeColor = Color.FromArgb(248, 113, 113);
            LayoutChildren();
        }

        private void OpenFolder()
        {
            try
            {
                if (!string.IsNullOrEmpty(currentPath) && File.Exists(currentPath))
                {
                    // /select 让资源管理器直接选中该文件
                    Process.Start("explorer.exe", "/select,\"" + currentPath + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", DownloadsFolder());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开文件夹失败：" + ex.Message, "翻墙123",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public static string DownloadsFolder()
        {
            try
            {
                string d = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads");
                if (Directory.Exists(d)) return d;
            }
            catch { }

            return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        }

        private static string Fmt(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#") + " KB";
            if (bytes < 1024L * 1024 * 1024) return (bytes / 1024.0 / 1024.0).ToString("0.#") + " MB";
            return (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.##") + " GB";
        }
    }
}
