# 翻墙123 桌面客户端

Windows 桌面版，把翻墙123.com 装进一个独立窗口。

---

## 一、这是什么

一个**极简网页容器**。它不提供任何代理服务，只是把网站放进独立窗口，去掉地址栏和浏览器菜单。

| 项 | 说明 |
|---|---|
| 技术栈 | .NET Framework 4.8 + WinForms + WebView2 |
| **体积** | **966 KB**（压缩包）／1,036 KB（解压后） |
| 安装 | **免安装**，解压后双击 `翻墙123.exe` |
| 系统要求 | Windows 10 / 11（自带 .NET Framework 4.8） |
| 依赖 | WebView2 Runtime（Win11 自带；Win10 一般已有） |

### 为什么能这么小

第一版用了 `.NET 8 + self-contained`，把整个运行时打进去，**63.8 MB**。

改成 **.NET Framework 4.8**（Win10/11 系统自带）后，只需带上几个 DLL：

| 文件 | 用途 | 大小 |
|---|---|---|
| `翻墙123.exe` | 主程序 | 118 KB |
| `Microsoft.Web.WebView2.Core.dll` | WebView2 托管接口 | 635 KB |
| `Microsoft.Web.WebView2.WinForms.dll` | WinForms 控件 | 38 KB |
| `Microsoft.Web.WebView2.Wpf.dll` | **不能删**（见第六节坑 2） | 80 KB |
| `WebView2Loader.dll` | 原生加载器（**必须 x64**） | 156 KB |

**体积从 63.8 MB → 966 KB，小了 66 倍。**

---

## 二、使用

1. 解压整个文件夹（**不要只拿 exe**）
2. 双击 `翻墙123.exe`
3. 首次运行会弹出使用条款，阅读后点「同意并继续」
4. 之后直接进主界面，不再弹

### 快捷键

| 键 | 作用 |
|---|---|
| `F11` | 全屏 |
| `Esc` | 退出全屏 |
| `Alt+F4` | 关闭 |

> 其他浏览器快捷键（`Ctrl+F`、`Ctrl+P`、`Ctrl+滚轮`）**已禁用**。

### 改站点地址

编辑同目录的 `config.ini`：

```ini
url=https://翻墙123.com/
```

或临时指定：

```powershell
翻墙123.exe --url http://127.0.0.1:8899/
```

---

## 三、安全策略（已内置）

| 策略 | 说明 |
|---|---|
| **域名白名单** | 只允许 `翻墙123.com`；站外链接自动用系统浏览器打开 |
| **禁止新窗口** | `target=_blank` 不会弹出新窗口 |
| **禁止开发者工具** | `F12`、右键「检查」全部无效 |
| **禁止右键菜单** | 右键无反应 |
| **拒绝敏感权限** | 摄像头、麦克风、定位、通知一律拒绝 |
| **不保存密码** | 关闭自动填充与密码保存 |
| **无后台常驻** | 关窗即退出，无托盘、无服务 |

---

## 四、法律声明

完整条款见 `LICENSE.txt`（首次运行也会展示摘要）。

**要点：**

1. 本软件是**网页浏览容器**，不提供代理/VPN 服务，不含任何节点与订阅
2. 「翻墙123」名称、Fa 图标、界面布局、原创文案、数据结构，著作权归本站所有
3. **禁止**：抄袭本站设计、仿冒品牌、再分发安装包、反编译、商业利用、批量抓取
4. 不收集个人数据，无统计与广告 SDK
5. 站内收录的第三方应用资料，权利归各自开发者所有

> 独立实现相同功能的开源项目**不受限制**；直接复制本站的具体表达（代码、样式、文案、结构）属于侵权。

---

## 五、从源码重新编译

需要 .NET SDK（8.x 即可，能编译 net48）。

```powershell
cd desktop/lite

dotnet build -c Release -p:Platform=x64

# 产物在 bin\x64\Release\
# 把 LICENSE.txt / config.ini / 使用说明.md 复制进去，再打包
```

### 源码文件

| 文件 | 作用 |
|---|---|
| `App.cs` | 主程序：窗口、WebView2 初始化、域名拦截、条款门槛 |
| `TermsForm.cs` | 首次运行的条款同意框 |
| `FanQiang123Lite.csproj` | 项目配置（net48 + x64） |
| `app.ico` | 应用图标 |

---

## 六、⚠️ 三个必须记住的坑

这三个都是**实际踩过并导致程序不能运行**的，改动前务必读一遍。

### 坑 1：必须是 x64，否则 `0x8007000B`

.NET Framework 项目默认 AnyCPU，在 64 位系统上跑成 64 位进程，
但 NuGet 包复制到根目录的 `WebView2Loader.dll` 是 **x86 版**，
加载时报「试图加载格式不正确的程序（0x8007000B）」。

**修法**：csproj 里必须写

```xml
<PlatformTarget>x64</PlatformTarget>
<Platforms>x64</Platforms>
```

并且构建命令带 `-p:Platform=x64`。

### 坑 2：`Microsoft.Web.WebView2.Wpf.dll` 不能删

看着像没用（我们只用 WinForms），删掉后程序**静默闪退**——
没有异常框、没有日志，进程直接消失。

**必须保留这 80 KB。**

### 坑 3：不能用 `PublishSingleFile`

WebView2 依赖 `WebView2Loader.dll`，单文件打包后这个原生 DLL 无法被正确加载，
程序启动后无窗口。

**必须发布成多文件夹形式。**

### 坑 4：安装程序在中文路径下静默失败

在 `...\huarun-clone\desktop\lite\output\翻墙123-安装程序-v1.1.0.exe`
直接执行时，`cmd /c start /wait` 立刻返回 0，但**什么都没装**，也没有任何报错。

复制到 `C:\temp-hr-install\setup.exe`（纯 ASCII 路径）后立即正常。

**这不是我们自己代码的问题**，是 Inno Setup 对中文路径的处理限制。
最终用户从浏览器下载到「下载」文件夹再双击，一般不受影响；
但**打包/测试时一定要从 ASCII 路径执行**。

### 坑 5：`InitializeSetup` 里的 `MsgBox` 会让静默安装卡死

最初把「检测 WebView2」的确认框写在 `InitializeSetup` 里，
`/VERYSILENT` 静默安装时它照样弹出，安装进程永久挂起（`WaitForExit` 一直不返回）。

**改法**：移到 `CurPageChanged` 的 `wpFinished` 分支，只在交互式安装结束页提示，
且用 `MB_OK` 不用 `MB_YESNO`（不再影响安装是否继续）。

---

## 七、发布与站点集成

### 7.1 站点下载入口

`/download` 页面顶部有一个独立区块「本站出品 · 翻墙123 Windows 客户端」，
提供**安装版**（exe）与**便携版**（zip）两种下载，由 `_probe/mkdlpage.mjs` 插入。

**为什么单独做一个脚本**：
`/download` 原本是原站的客户端落地页，列的 10 个安装包全部指向
`github.com/huarunwin/huarunwin/releases`（**别人的仓库、别人的程序**）。

**关键：`buildall.mjs` 会覆盖整个页面**，所以必须在其后跑：

```powershell
node _probe/buildall.mjs
node _probe/mkdlpage.mjs      # ← 必须在这之后
```

`_probe/update-all.ps1` 第 4 步已包含这一步。

### 7.2 发布新版本

1. 改 `FanQiang123Lite.csproj` 的 `<Version>`
2. `dotnet build -c Release -p:Platform=x64`
3. 把 `LICENSE.txt` / `config.ini` / 使用说明 复制到 `bin\x64\Release\`
4. 打包成 `翻墙123-桌面客户端-v<版本>.zip`，放到 `assets/download/`
5. 改 `_probe/mkdlpage.mjs` 的 `ZIP_NAME` 常量
6. `node _probe/mkdlpage.mjs`

### 7.3 一个教训

插入区块时链接用了根路径 `/assets/download/xxx.zip`，
而页面在 `/download/` 下，`integrity.mjs` 立刻报断链。

**所有站内链接必须用相对路径**（`../assets/...`），因为站点要支持部署到任意子目录。

---

## 八、验证方法

程序内的实际渲染**无法用 `PrintWindow` 截图**（抓不到 WebView2 合成层，会得到全黑）。

**可靠的验证方式**：临时在 `NavigationCompleted` 里执行脚本打印页面信息：

```csharp
webView.CoreWebView2.NavigationCompleted += async (a, b) =>
{
    string t = await webView.CoreWebView2.ExecuteScriptAsync("document.title");
    string n = await webView.CoreWebView2.ExecuteScriptAsync("document.body.innerText.length");
    // 写入 boot.log
};
```

实测输出（本地 8899）：

```
页面标题="翻墙123 · 翻墙应用商店与代理客户端大全"
正文字数=43716
链接数=561
```

---

## 九、后续

- 等域名上线后，把 `config.ini` 的 `url` 改成正式地址
- 如需代码签名，需购买代码签名证书（约 $100~300/年），消除 SmartScreen 警告
- GitHub 仓库就绪后，把 `desktop/lite` 目录上传

---

**© 2026 翻墙123. All rights reserved.**
