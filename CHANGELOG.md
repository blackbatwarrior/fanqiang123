# 版本记录

本项目遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

---

## v1.5.0 — 2026-11-29

首个公开发布版本。

### 新增

- 独立窗口容器，去掉地址栏与浏览器菜单
- 域名白名单：站外链接自动交给系统浏览器
- 下载进度条，保存到系统下载目录
- 首次运行条款同意框（同意后不再弹出）
- 全屏模式（`F11` / `Esc`）
- `config.ini` 可自定义站点地址
- 安装版 + 便携版两种分发形式

### 技术要点

- 从 `.NET 8 self-contained`（63.8 MB）改为 `.NET Framework 4.8`（约 1 MB）
- 强制 x64，避免 `WebView2Loader.dll` 架构不匹配导致的 `0x8007000B`
- 保留 `Microsoft.Web.WebView2.Wpf.dll`，否则程序静默闪退

### 安全

- 禁止开发者工具与右键菜单
- 拒绝摄像头、麦克风、定位、通知权限
- 关闭密码保存与自动填充
- 无后台常驻、无遥测、无统计 SDK

---

## 如何升级

从 [Releases](https://github.com/blackbatwarrior/fanqiang123/releases) 下载最新版，覆盖即可。
配置文件 `config.ini` 会保留。
