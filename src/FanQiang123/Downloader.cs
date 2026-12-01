// 外链下载器：用 HttpClient 自己下载，不依赖 window.open
// ---------------------------------------------------------------------------
// 为什么需要：
//   站点的「确认下载」是 window.open(url, '_blank')。
//   客户端把 NewWindowRequested 设成 Handled = true 会直接丢弃该请求，
//   于是点了下载毫无反应。
//
//   这里改为：拦截到外链下载地址后，用 HttpClient 自己拉取，
//   边下边更新 DownloadBar，完成提示打开文件夹。
//
// 判定「是下载文件」的规则：路径以常见安装包/压缩包后缀结尾，
// 或域名是 github.com 且路径含 /releases/download/。
// ---------------------------------------------------------------------------

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace FanQiang123
{
    static class Downloader
    {
        static readonly string[] FILE_EXTS =
        {
            ".exe", ".msi", ".zip", ".7z", ".rar", ".apk", ".dmg", ".pkg",
            ".tar", ".gz", ".tgz", ".bz2", ".xz", ".deb", ".rpm", ".appimage",
            ".msix", ".appx", ".iso", ".bin",
        };

        internal static bool LooksLikeFile(string url)
        {
            try
            {
                Uri u = new Uri(url);
                string path = u.AbsolutePath.ToLowerInvariant();

                foreach (string ext in FILE_EXTS)
                {
                    if (path.EndsWith(ext)) return true;
                }

                // GitHub Releases 的下载地址
                if (u.Host.EndsWith("github.com") && path.Contains("/releases/download/"))
                    return true;

                // 常见镜像/直链
                if (path.Contains("/download/") || path.Contains("/releases/download"))
                    return true;

                return false;
            }
            catch { return false; }
        }

        internal static void StartAsync(string url, DownloadBar bar)
        {
            Task.Run(async () =>
            {
                string target = null;
                try
                {
                    string dir = DownloadBar.DownloadsFolder();
                    Directory.CreateDirectory(dir);

                    using (var http = new HttpClient())
                    {
                        http.Timeout = TimeSpan.FromMinutes(30);
                        http.DefaultRequestHeaders.TryAddWithoutValidation(
                            "User-Agent",
                            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                            "(KHTML, like Gecko) Chrome/134.0.0.0 Safari/537.36");

                        using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                        {
                            resp.EnsureSuccessStatusCode();

                            /* 文件名优先取 Content-Disposition，其次取 URL 末段 */
                            string name = null;
                            if (resp.Content.Headers.ContentDisposition != null)
                            {
                                var cd = resp.Content.Headers.ContentDisposition;
                                name = cd.FileNameStar ?? cd.FileName;
                                if (!string.IsNullOrEmpty(name)) name = name.Trim('"');
                            }

                            if (string.IsNullOrEmpty(name))
                            {
                                name = Path.GetFileName(new Uri(url).AbsolutePath);
                            }

                            if (string.IsNullOrEmpty(name)) name = "download.bin";

                            // 去掉非法字符
                            foreach (char c in Path.GetInvalidFileNameChars())
                                name = name.Replace(c, '_');

                            target = UniqPath(dir, name);

                            long total = resp.Content.Headers.ContentLength ?? -1;

                            bar.Begin(name);

                            using (var src = await resp.Content.ReadAsStreamAsync())
                            using (var dst = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                            {
                                byte[] buf = new byte[81920];
                                long got = 0;
                                int n;
                                int tick = 0;

                                while ((n = await src.ReadAsync(buf, 0, buf.Length)) > 0)
                                {
                                    await dst.WriteAsync(buf, 0, n);
                                    got += n;

                                    if ((++tick % 8) == 0)
                                        bar.Progress(got, total);
                                }

                                bar.Progress(got, total);
                            }
                        }
                    }

                    bar.Complete(target);
                }
                catch (Exception ex)
                {
                    bar.Fail(ex.Message);

                    // 失败时清掉半截文件
                    try
                    {
                        if (!string.IsNullOrEmpty(target) && File.Exists(target))
                            File.Delete(target);
                    }
                    catch { }
                }
            });
        }

        static string UniqPath(string dir, string name)
        {
            string target = Path.Combine(dir, name);
            if (!File.Exists(target)) return target;

            string stem = Path.GetFileNameWithoutExtension(name);
            string ext = Path.GetExtension(name);
            int i = 1;
            while (File.Exists(target))
            {
                target = Path.Combine(dir, stem + " (" + i + ")" + ext);
                i++;
            }
            return target;
        }
    }
}
