# 翻墙123 桌面客户端

把 [翻墙123.com](https://xn--123-rw7eh25o.com/) 装进一个独立的 Windows 窗口 —— 去掉地址栏、浏览器菜单和多余的按钮，只留下内容本身。

<p>
  <img alt="平台" src="https://img.shields.io/badge/平台-Windows%2010%20%2F%2011-0078D4?style=flat-square">
  <img alt="体积" src="https://img.shields.io/badge/体积-1.1%20MB-4ade80?style=flat-square">
  <img alt="运行时" src="https://img.shields.io/badge/运行时-.NET%20Framework%204.8-512BD4?style=flat-square">
  <img alt="许可" src="https://img.shields.io/badge/许可-专有-orange?style=flat-square">
</p>

---

## ⬇️ 下载

| 版本 | 说明 | 大小 |
|---|---|---|
| **[安装版](https://github.com/blackbatwarrior/fanqiang123/releases/latest/download/FanQiang123-Setup-v1.5.0.exe)** | 带安装向导，会创建开始菜单快捷方式 | 1.1 MB |
| **[便携版](https://github.com/blackbatwarrior/fanqiang123/releases/latest/download/FanQiang123-Portable-v1.5.zip)** | 解压即用，不写注册表 | 0.4 MB |

> 也可以在 [Releases 页面](https://github.com/blackbatwarrior/fanqiang123/releases) 查看所有历史版本。

**首次打开如果 Windows 提示「已保护你的电脑」**：点「更多信息」→「仍要运行」。
这是因为没有购买代码签名证书（一年约 $100~300），与程序本身无关。

---

## 这是什么

一个**极简网页容器**。

它**不提供任何代理服务**，不含节点、不含订阅、不做任何网络中转 —— 只是把网站放进一个独立的浏览器窗口里。

| 项 | 说明 |
|---|---|
| 技术栈 | .NET Framework 4.8 + WinForms + WebView2 |
| 体积 | 安装包 1.1 MB / 便携包 0.4 MB |
| 解压后 | 约 1.0 MB（主程序 + 4 个 DLL） |
| 系统要求 | Windows 10 / 11 |
| 依赖 | WebView2 Runtime（Win11 自带；Win10 通常已有） |
| 安装 | 免安装可选，绿色无残留 |

### 为什么这么小

第一版用 `.NET 8 + self-contained`，把整个运行时打包进去，**63.8 MB**。

换成 **.NET Framework 4.8**（Win10/11 系统自带）之后，只需要带几个 DLL：

| 文件 | 用途 | 大小 |
|---|---|---|
| `翻墙123.exe` | 主程序 | 118 KB |
| `Microsoft.Web.WebView2.Core.dll` | WebView2 托管接口 | 635 KB |
| `Microsoft.Web.WebView2.WinForms.dll` | WinForms 控件 | 38 KB |
| `Microsoft.Web.WebView2.Wpf.dll` | 不能删（见踩坑记录） | 80 KB |
| `WebView2Loader.dll` | 原生加载器，必须 x64 | 156 KB |

**63.8 MB → 约 1 MB，小了 60 多倍。**

---

## 功能

- **独立窗口** —— 没有地址栏，没有标签页，没有浏览器菜单
- **域名白名单** —— 只允许站内域名；站外链接自动交给系统浏览器
- **全屏模式** —— `F11` 进入，`Esc` 退出
- **下载支持** —— 站内下载会显示进度条，保存到系统下载目录
- **首次运行条款** —— 阅读并同意后才进入主界面，之后不再弹出
- **可改站点** —— 编辑 `config.ini` 即可指向别的地址

### 快捷键

| 键 | 作用 |
|---|---|
| `F11` | 全屏 |
| `Esc` | 退出全屏 |
| `Alt+F4` | 关闭 |

其他浏览器快捷键（`Ctrl+F`、`Ctrl+P`、`Ctrl+滚轮`）已禁用。

---

## 安全设计

| 策略 | 行为 |
|---|---|
| 域名白名单 | 只允许站内域名，外链交给系统浏览器 |
| 禁止新窗口 | `target=_blank` 不会弹窗 |
| 禁止开发者工具 | `F12`、右键「检查」无效 |
| 禁止右键菜单 | 右键无反应 |
| 拒绝敏感权限 | 摄像头、麦克风、定位、通知一律拒绝 |
| 不保存密码 | 关闭自动填充与密码保存 |
| 无后台常驻 | 关窗即退出，无托盘、无服务、无定时任务 |

**不收集任何个人数据**，无统计 SDK，无广告 SDK，无遥测。

---

## 自定义站点

编辑同目录的 `config.ini`：

```ini
url=https://xn--123-rw7eh25o.com/
```

或临时指定：

```powershell
翻墙123.exe --url http://127.0.0.1:8899/
```

---

## 从源码构建

需要 .NET SDK 8.x（能编译 `net48` 目标）。

```powershell
git clone https://github.com/blackbatwarrior/fanqiang123.git
cd 翻墙123/src/FanQiang123

# 必须带 -p:Platform=x64
dotnet build -c Release -p:Platform=x64

# 产物在 bin\x64\Release\
# 把 config.ini、LICENSE.txt 复制进去即可运行
```

### 源码结构

```
src/
├── FanQiang123/            主程序
│   ├── App.cs              窗口、WebView2 初始化、域名拦截、条款门槛
│   ├── TermsForm.cs        首次运行的条款同意框
│   ├── Downloader.cs       下载与进度追踪
│   ├── DownloadBar.cs      下载进度条 UI
│   ├── FanQiang123Lite.csproj
│   ├── config.ini          站点地址
│   └── app.ico
└── Setup/                  安装程序
    ├── Program.cs          安装流程与文件解压
    ├── SetupForm.cs        安装界面
    └── FanQiangSetup.csproj
```

---

## ⚠️ 编译时的三个坑

这三个都是**实际踩过并导致程序无法运行**的：

### 1. 必须是 x64，否则报 `0x8007000B`

.NET Framework 项目默认 AnyCPU，在 64 位系统上以 64 位进程运行，
但 NuGet 复制的 `WebView2Loader.dll` 是 **x86 版**，加载时报「试图加载格式不正确的程序」。

**修法**：csproj 里必须写

```xml
<PlatformTarget>x64</PlatformTarget>
<Platforms>x64</Platforms>
```

且构建命令带 `-p:Platform=x64`。

### 2. `Microsoft.Web.WebView2.Wpf.dll` 不能删

看起来没用（只用 WinForms），删掉后程序**静默闪退** —— 无异常框、无日志，进程直接消失。

**必须保留这 80 KB。**

### 3. 不能用 `PublishSingleFile`

WebView2 依赖 `WebView2Loader.dll`，单文件打包后原生 DLL 无法正确加载，程序启动后无窗口。

**必须发布成多文件形式。**

更多踩坑记录见 [docs/CLIENT.md](docs/CLIENT.md)。

---

## 法律声明

完整条款见 [LICENSE](LICENSE)。

1. 本软件是**网页浏览容器**，不提供代理 / VPN 服务，不含任何节点与订阅
2. 「翻墙123」名称、图标、界面布局、原创文案、数据结构，著作权归本站所有
3. **禁止**：抄袭本站设计、仿冒品牌、再分发安装包、反编译、商业利用、批量抓取
4. 不收集个人数据，无统计与广告 SDK
5. 站内收录的第三方应用资料，权利归各自开发者所有

> 独立实现相同功能的开源项目**不受限制**；直接复制本站的具体表达（代码、样式、文案、结构）属于侵权。

---

## 相关链接

- **网站**：[翻墙123.com](https://xn--123-rw7eh25o.com/)
- **问题反馈**：[Issues](https://github.com/blackbatwarrior/fanqiang123/issues)
- **版本记录**：[Releases](https://github.com/blackbatwarrior/fanqiang123/releases)
- **构建文档**：[docs/CLIENT.md](docs/CLIENT.md)

---

<p align=“center”><sub>© 2026 翻墙123 · All rights reserved.</sub></p>
