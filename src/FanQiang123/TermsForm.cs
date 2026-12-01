// 首次启动的条款同意对话框
// ---------------------------------------------------------------------------
// 作用：
//   1. 用户首次运行必须明确同意条款，才进入主界面
//   2. 同意后写标记文件，之后不再弹
//   3. 对话框内可查看完整 LICENSE.txt
//
// 标记位置：%LOCALAPPDATA%\FanQiang123\accepted.ver
// ---------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FanQiang123
{
    class TermsForm : Form
    {
        public const string CURRENT_VERSION = "1.0";

        static string MarkerDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FanQiang123");
            }
        }

        static string MarkerFile
        {
            get { return Path.Combine(MarkerDir, "accepted.ver"); }
        }

        // 已同意过当前版本就不弹
        public static bool AlreadyAccepted()
        {
            try
            {
                if (!File.Exists(MarkerFile)) return false;
                string v = File.ReadAllText(MarkerFile).Trim();
                return v == CURRENT_VERSION;
            }
            catch { return false; }
        }

        static void Remember()
        {
            try
            {
                Directory.CreateDirectory(MarkerDir);
                File.WriteAllText(MarkerFile, CURRENT_VERSION);
            }
            catch { }
        }

        public TermsForm()
        {
            Text = "翻墙123 · 使用条款";
            Width = 660;
            Height = 620;
            MinimumSize = new Size(560, 520);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(24, 24, 30);
            ForeColor = Color.FromArgb(235, 235, 240);
            Icon = LoadIconSafe();

            var title = new Label();
            title.Text = "使用条款与法律声明";
            title.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(28, 22);
            Controls.Add(title);

            var sub = new Label();
            sub.Text = "首次使用前，请阅读并同意以下条款。";
            sub.Font = new Font("Microsoft YaHei UI", 9.5F);
            sub.ForeColor = Color.FromArgb(160, 160, 170);
            sub.AutoSize = true;
            sub.Location = new Point(30, 58);
            Controls.Add(sub);

            var box = new RichTextBox();
            box.Location = new Point(30, 88);
            box.Size = new Size(Width - 76, Height - 250);
            box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            box.BackColor = Color.FromArgb(16, 16, 20);
            box.ForeColor = Color.FromArgb(210, 210, 220);
            box.BorderStyle = BorderStyle.None;
            box.ReadOnly = true;
            box.Font = new Font("Microsoft YaHei UI", 9.5F);
            box.Text = SummaryText();
            Controls.Add(box);

            var link = new LinkLabel();
            link.Text = "查看完整条款（LICENSE.txt）";
            link.LinkColor = Color.FromArgb(56, 189, 248);
            link.ActiveLinkColor = Color.FromArgb(125, 211, 252);
            link.AutoSize = true;
            link.Location = new Point(30, Height - 148);
            link.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            link.LinkClicked += (s, e) => OpenLicense();
            Controls.Add(link);

            var btnReject = new Button();
            btnReject.Text = "不同意并退出";
            btnReject.Size = new Size(160, 42);
            btnReject.Location = new Point(30, Height - 96);
            btnReject.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            btnReject.FlatStyle = FlatStyle.Flat;
            btnReject.BackColor = Color.FromArgb(40, 40, 48);
            btnReject.ForeColor = Color.FromArgb(200, 200, 210);
            btnReject.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 70);
            btnReject.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnReject);

            var btnAccept = new Button();
            btnAccept.Text = "同意并继续";
            btnAccept.Size = new Size(180, 42);
            btnAccept.Location = new Point(Width - 230, Height - 96);
            btnAccept.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            btnAccept.FlatStyle = FlatStyle.Flat;
            btnAccept.BackColor = Color.FromArgb(56, 189, 248);
            btnAccept.ForeColor = Color.FromArgb(11, 22, 34);
            btnAccept.FlatAppearance.BorderSize = 0;
            btnAccept.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            btnAccept.Click += (s, e) =>
            {
                Remember();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnAccept);

            AcceptButton = btnAccept;
            CancelButton = btnReject;
        }

        private static Icon LoadIconSafe()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }

        private static string SummaryText()
        {
            return
                "一、软件性质" + Environment.NewLine +
                "本软件是网页浏览容器，仅用于访问本站内容，不提供任何代理或 VPN 服务，" +
                "不含任何节点与订阅，不修改系统网络设置。" + Environment.NewLine +
                Environment.NewLine +
                "二、权利归属" + Environment.NewLine +
                "本软件的界面、布局、文案、数据结构及「翻墙123」名称与图标，著作权归本站所有。" +
                "站内收录的第三方应用资料，权利归各自开发者所有。" + Environment.NewLine +
                Environment.NewLine +
                "三、允许的使用" + Environment.NewLine +
                "在个人设备上免费运行本软件，浏览本站公开内容。" + Environment.NewLine +
                Environment.NewLine +
                "四、禁止的行为" + Environment.NewLine +
                "1. 抄袭本站界面设计、布局结构、原创文案或数据结构；" + Environment.NewLine +
                "2. 仿冒「翻墙123」名称或图标制作衍生版本，误导他人认为是官方版本；" + Environment.NewLine +
                "3. 未经书面许可再分发安装包或修改版本；" + Environment.NewLine +
                "4. 反编译、反汇编或破解本软件；" + Environment.NewLine +
                "5. 将本站内容用于商业目的（售卖、出租、捆绑、引流）；" + Environment.NewLine +
                "6. 批量爬取本站数据或造成异常负载；" + Environment.NewLine +
                "7. 删除或更换本软件中的版权与品牌标识。" + Environment.NewLine +
                Environment.NewLine +
                "五、隐私" + Environment.NewLine +
                "本软件不收集个人数据、不上传使用记录、无统计与广告 SDK。" + Environment.NewLine +
                Environment.NewLine +
                "六、免责" + Environment.NewLine +
                "本软件按「现状」提供，不作任何担保。站内第三方应用的使用风险由用户自行承担。" +
                "用户应遵守所在地区法律法规，因违反当地法律产生的后果由用户自负。" + Environment.NewLine +
                Environment.NewLine +
                "点击「同意并继续」表示你已阅读、理解并接受上述全部条款。";
        }

        private static void OpenLicense()
        {
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
                string f = Path.Combine(dir, "LICENSE.txt");
                if (File.Exists(f))
                {
                    Process.Start(new ProcessStartInfo(f) { UseShellExecute = true });
                }
                else
                {
                    MessageBox.Show("未找到 LICENSE.txt，请查看安装目录。", "翻墙123");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开失败：" + ex.Message, "翻墙123");
            }
        }
    }
}
