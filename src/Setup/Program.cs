// 翻墙123 安装程序（自写，不依赖 Inno Setup）
// ---------------------------------------------------------------------------
// 为什么自己写：
//   Inno Setup 启动时必须把自身解压到 %TEMP%\is-XXXX.tmp。
//   在部分机器上（Temp 权限受限、杀软拦截、沙箱）这一步报
//   「无法创建目录 … 错误 5: 拒绝访问」，换压缩参数/换版本都无效。
//
// 本程序的策略：
//   客户端文件全部作为资源嵌在 exe 内，运行时直接写到安装目录，
//   全程不读写 %TEMP%，因此不受上述限制。
//
// 安装位置：%LOCALAPPDATA%\Programs\翻墙123   （不需要管理员）
// ---------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FqSetup
{
    static class Program
    {
        internal const string AppName = "翻墙123";
        internal const string AppExe = "翻墙123.exe";
        internal const string Version = "1.5.0";
        internal const string UninstallKey =
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FanQiang123";

        internal static string InstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", AppName);
            }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                if (args.Length > 0)
                {
                    string a0 = args[0].ToLowerInvariant();
                    if (a0 == "/uninstall" || a0 == "--uninstall")
                    {
                        Uninstaller.Run(true);
                        return;
                    }
                    if (a0 == "/silent")
                    {
                        int code = Installer.Run(null);
                        Environment.Exit(code);
                        return;
                    }
                }

                Application.Run(new SetupForm());
            }
            catch (Exception ex)
            {
                ShowFatal(ex);
            }
        }

        internal static void ShowFatal(Exception ex)
        {
            try
            {
                MessageBox.Show(
                    "安装程序出错：" + Environment.NewLine + Environment.NewLine +
                    ex.Message + Environment.NewLine + Environment.NewLine +
                    ex.GetType().FullName,
                    AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }
    }

    /* ==================== 安装逻辑 ==================== */
    static class Installer
    {
        // 资源名 → 目标文件名（含中文，安装时还原）
        static readonly KeyValuePair<string, string>[] Files =
        {
            new KeyValuePair<string, string>("R_APP",     "翻墙123.exe"),
            new KeyValuePair<string, string>("R_APPCFG",  "翻墙123.exe.config"),
            new KeyValuePair<string, string>("R_CORE",    "Microsoft.Web.WebView2.Core.dll"),
            new KeyValuePair<string, string>("R_WF",      "Microsoft.Web.WebView2.WinForms.dll"),
            new KeyValuePair<string, string>("R_WPF",     "Microsoft.Web.WebView2.Wpf.dll"),
            new KeyValuePair<string, string>("R_LOADER",  "WebView2Loader.dll"),
            new KeyValuePair<string, string>("R_CFG",     "config.ini"),
            new KeyValuePair<string, string>("R_LIC",     "LICENSE.txt"),
            new KeyValuePair<string, string>("R_README",  "使用说明.md"),
        };

        internal static int Run(IProgress<string> log)
        {
            string dir = Program.InstallDir;

            Report(log, "创建目录 " + dir);
            Directory.CreateDirectory(dir);

            Assembly asm = Assembly.GetExecutingAssembly();

            foreach (var kv in Files)
            {
                Report(log, "写入 " + kv.Value);
                using (Stream s = asm.GetManifestResourceStream(kv.Key))
                {
                    if (s == null) throw new Exception("安装包内缺少资源：" + kv.Key);

                    string target = Path.Combine(dir, kv.Value);
                    // 目标文件可能只读/被占用，先清属性
                    if (File.Exists(target))
                    {
                        try { File.SetAttributes(target, FileAttributes.Normal); } catch { }
                    }
                    using (FileStream fs = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        s.CopyTo(fs, 81920);
                    }
                }
            }

            Report(log, "创建快捷方式");
            Shortcuts.Create(dir);

            Report(log, "注册卸载信息");
            RegisterUninstall(dir);

            Report(log, "安装完成");
            return 0;
        }

        static void Report(IProgress<string> log, string msg)
        {
            if (log != null) log.Report(msg);
        }

        static void RegisterUninstall(string dir)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Program.UninstallKey))
            {
                k.SetValue("DisplayName", Program.AppName);
                k.SetValue("DisplayVersion", Program.Version);
                k.SetValue("Publisher", Program.AppName);
                k.SetValue("InstallLocation", dir);
                k.SetValue("DisplayIcon", Path.Combine(dir, Program.AppExe) + ",0");
                k.SetValue("UninstallString",
                    "\"" + Assembly.GetExecutingAssembly().Location + "\" /uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize",
                    (int)(new FileInfo(Assembly.GetExecutingAssembly().Location).Length / 1024),
                    RegistryValueKind.DWord);
            }
        }
    }

    /* ==================== 卸载逻辑 ==================== */
    static class Uninstaller
    {
        internal static void Run(bool confirm)
        {
            string dir = Program.InstallDir;

            if (confirm)
            {
                DialogResult r = MessageBox.Show(
                    "确定要卸载 " + Program.AppName + " 吗？" + Environment.NewLine + Environment.NewLine +
                    "安装目录：" + dir,
                    Program.AppName + " 卸载",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }

            // 先结束正在运行的客户端
            try
            {
                foreach (var p in System.Diagnostics.Process.GetProcessesByName("翻墙123"))
                {
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                }
            }
            catch { }

            // 删除快捷方式
            try { Shortcuts.Remove(); } catch { }

            // 删除注册表
            try { Registry.CurrentUser.DeleteSubKeyTree(Program.UninstallKey, false); } catch { }

            // 删除缓存目录
            try
            {
                string cache = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FanQiang123");
                if (Directory.Exists(cache)) Directory.Delete(cache, true);
            }
            catch { }

            // 安装目录：自身正被占用，交给 cmd 延迟删除
            try
            {
                string self = Assembly.GetExecutingAssembly().Location;
                string bat = Path.Combine(Path.GetTempPath(), "fq_uninst_" + Guid.NewGuid().ToString("N") + ".cmd");

                // 注意：这里写 bat 到 TEMP 只是卸载时的辅助，失败也不影响主流程
                string content =
                    "@echo off\r\n" +
                    "timeout /t 2 /nobreak >nul\r\n" +
                    "rd /s /q \"" + dir + "\"\r\n" +
                    "del /f /q \"" + bat + "\"\r\n";

                File.WriteAllText(bat, content, System.Text.Encoding.Default);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = bat,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                });
            }
            catch
            {
                // 兜底：直接删（自身文件会失败，其余成功）
                try { Directory.Delete(dir, true); } catch { }
            }

            if (confirm)
                MessageBox.Show("已卸载。", Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    /* ==================== 快捷方式（不依赖 COM 引用，用 WScript.Shell 晚绑定） ==================== */
    static class Shortcuts
    {
        static string DesktopLnk
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Program.AppName + ".lnk");
            }
        }

        static string StartMenuDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Program.AppName);
            }
        }

        internal static void Create(string installDir)
        {
            string target = Path.Combine(installDir, Program.AppExe);
            string workDir = installDir;

            MakeLnk(DesktopLnk, target, workDir, "翻墙123 桌面客户端");

            Directory.CreateDirectory(StartMenuDir);
            MakeLnk(Path.Combine(StartMenuDir, Program.AppName + ".lnk"),
                target, workDir, "翻墙123 桌面客户端");
            MakeLnk(Path.Combine(StartMenuDir, "使用说明.lnk"),
                Path.Combine(installDir, "使用说明.md"), installDir, "使用说明");
            MakeLnk(Path.Combine(StartMenuDir, "使用条款.lnk"),
                Path.Combine(installDir, "LICENSE.txt"), installDir, "使用条款");
        }

        internal static void Remove()
        {
            try { if (File.Exists(DesktopLnk)) File.Delete(DesktopLnk); } catch { }
            try { if (Directory.Exists(StartMenuDir)) Directory.Delete(StartMenuDir, true); } catch { }
        }

        static void MakeLnk(string lnkPath, string target, string workDir, string desc)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;

                object shell = Activator.CreateInstance(t);
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod,
                    null, shell, new object[] { lnkPath });

                Type lt = lnk.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { workDir });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { desc });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk,
                    new object[] { Path.Combine(workDir, Program.AppExe) + ",0" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);

                Marshal.ReleaseComObject(lnk);
                Marshal.ReleaseComObject(shell);
            }
            catch { }
        }
    }
}
