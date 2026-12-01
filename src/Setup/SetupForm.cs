// 安装界面
// ---------------------------------------------------------------------------
// 极简：显示安装位置、进度、一个「开始安装」按钮。
// 不写 %TEMP%，不做任何自解压。
// ---------------------------------------------------------------------------

using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FqSetup
{
    class SetupForm : Form
    {
        private Label lblTitle;
        private Label lblPath;
        private TextBox txtPath;
        private Button btnBrowse;
        private Button btnInstall;
        private Button btnCancel;
        private ProgressBar bar;
        private Label lblStatus;
        private CheckBox chkLaunch;
        private CheckBox chkDesktop;

        public SetupForm()
        {
            Text = Program.AppName + " 安装程序 v" + Program.Version;
            Width = 620;
            Height = 400;
            MinimumSize = new Size(560, 380);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(24, 24, 30);
            ForeColor = Color.FromArgb(235, 235, 240);
            Font = new Font("Microsoft YaHei UI", 9.5F);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            lblTitle = new Label();
            lblTitle.Text = "翻墙123  Windows 客户端";
            lblTitle.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(28, 24);
            Controls.Add(lblTitle);

            Label sub = new Label();
            sub.Text = "把本站装进独立窗口。安装到当前用户，不需要管理员权限。";
            sub.ForeColor = Color.FromArgb(160, 160, 170);
            sub.AutoSize = true;
            sub.Location = new Point(30, 62);
            Controls.Add(sub);

            Label lp = new Label();
            lp.Text = "安装位置";
            lp.ForeColor = Color.FromArgb(180, 180, 190);
            lp.AutoSize = true;
            lp.Location = new Point(30, 104);
            Controls.Add(lp);

            txtPath = new TextBox();
            txtPath.Text = Program.InstallDir;
            txtPath.Location = new Point(30, 126);
            txtPath.Width = Width - 150;
            txtPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtPath.BackColor = Color.FromArgb(16, 16, 20);
            txtPath.ForeColor = Color.FromArgb(220, 220, 230);
            txtPath.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(txtPath);

            btnBrowse = new Button();
            btnBrowse.Text = "浏览…";
            btnBrowse.Location = new Point(Width - 110, 124);
            btnBrowse.Size = new Size(80, 26);
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.FlatStyle = FlatStyle.Flat;
            btnBrowse.BackColor = Color.FromArgb(40, 40, 48);
            btnBrowse.ForeColor = Color.FromArgb(200, 200, 210);
            btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 70);
            btnBrowse.Click += (s, e) => Browse();
            Controls.Add(btnBrowse);

            chkDesktop = new CheckBox();
            chkDesktop.Text = "创建桌面快捷方式";
            chkDesktop.Checked = true;
            chkDesktop.AutoSize = true;
            chkDesktop.Location = new Point(30, 166);
            chkDesktop.ForeColor = Color.FromArgb(200, 200, 210);
            Controls.Add(chkDesktop);

            chkLaunch = new CheckBox();
            chkLaunch.Text = "安装完成后立即启动";
            chkLaunch.Checked = true;
            chkLaunch.AutoSize = true;
            chkLaunch.Location = new Point(210, 166);
            chkLaunch.ForeColor = Color.FromArgb(200, 200, 210);
            Controls.Add(chkLaunch);

            bar = new ProgressBar();
            bar.Location = new Point(30, 208);
            bar.Size = new Size(Width - 90, 8);
            bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bar.Style = ProgressBarStyle.Continuous;
            bar.Maximum = 100;
            bar.Value = 0;
            Controls.Add(bar);

            lblStatus = new Label();
            lblStatus.Text = "准备就绪";
            lblStatus.ForeColor = Color.FromArgb(150, 150, 160);
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(30, 226);
            Controls.Add(lblStatus);

            btnCancel = new Button();
            btnCancel.Text = "取消";
            btnCancel.Location = new Point(30, Height - 76);
            btnCancel.Size = new Size(120, 40);
            btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.BackColor = Color.FromArgb(40, 40, 48);
            btnCancel.ForeColor = Color.FromArgb(200, 200, 210);
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 70);
            btnCancel.Click += (s, e) => Close();
            Controls.Add(btnCancel);

            btnInstall = new Button();
            btnInstall.Text = "开始安装";
            btnInstall.Location = new Point(Width - 200, Height - 76);
            btnInstall.Size = new Size(170, 40);
            btnInstall.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnInstall.FlatStyle = FlatStyle.Flat;
            btnInstall.BackColor = Color.FromArgb(56, 189, 248);
            btnInstall.ForeColor = Color.FromArgb(11, 22, 34);
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            btnInstall.Click += async (s, e) => await DoInstallAsync();
            Controls.Add(btnInstall);

            AcceptButton = btnInstall;
        }

        private void Browse()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择安装位置";
                dlg.SelectedPath = Directory.Exists(txtPath.Text)
                    ? txtPath.Text
                    : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (dlg.ShowDialog() == DialogResult.OK)
                    txtPath.Text = Path.Combine(dlg.SelectedPath, Program.AppName);
            }
        }

        private async Task DoInstallAsync()
        {
            btnInstall.Enabled = false;
            btnBrowse.Enabled = false;
            txtPath.Enabled = false;
            btnCancel.Enabled = false;

            var progress = new Progress<string>(msg =>
            {
                lblStatus.Text = msg;
                int v = bar.Value + 11;
                bar.Value = v > 92 ? 92 : v;
            });

            try
            {
                await Task.Run(() =>
                {
                    Installer.Run(progress);
                });

                bar.Value = 100;
                lblStatus.Text = "安装完成";

                if (!chkDesktop.Checked)
                {
                    try
                    {
                        string lnk = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                            Program.AppName + ".lnk");
                        if (File.Exists(lnk)) File.Delete(lnk);
                    }
                    catch { }
                }

                if (chkLaunch.Checked)
                {
                    try
                    {
                        System.Diagnostics.Process.Start(
                            Path.Combine(Program.InstallDir, Program.AppExe));
                    }
                    catch { }
                }

                Close();
            }
            catch (Exception ex)
            {
                bar.Value = 0;
                lblStatus.Text = "安装失败";
                MessageBox.Show(
                    "安装失败：" + Environment.NewLine + Environment.NewLine + ex.Message +
                    Environment.NewLine + Environment.NewLine +
                    "如果提示权限不足，可尝试把安装位置改到 " +
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);

                btnInstall.Enabled = true;
                btnBrowse.Enabled = true;
                txtPath.Enabled = true;
                btnCancel.Enabled = true;
            }
        }
    }
}
