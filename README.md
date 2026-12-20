# LxSourceDesk

**LX Music 音源桌面管理器（C# WinForms）**

![LxSourceDesk 图标](assets/icon.png)

一个可以直接用鼠标操作的 Windows 桌面程序：查看在线音源、勾选导入、查看已安装源、设为当前音源、检查并更新已安装源、启动 LX Music。

> 本项目是第三方开源工具，**不是 LX Music 官方项目**。

![在线音源界面](preview-online.png)

![已安装音源界面](preview-installed.png)

> 预览图来自本机真实数据；界面上的在线列表来自 [LX 在线音源](https://lxmusic.app/sources)。

## 运行要求

- Windows 10 / 11 x64；
- 系统自带的 .NET Framework 4.8（Windows 10 1903+ / Windows 11 默认已有，不需要安装 Node.js）；
- 本工具是外部音源配置管理器，不修改 LX Music 程序本体，也不是常驻服务。

## 启动

解压后，在 **Windows 文件资源管理器** 中双击 `打开LX音源管理器.cmd`。

为什么用这个 `.cmd`：`LXMusicSourceManager.dll` 是本地编译的 C# 程序集，没有购买商业代码签名；如果把它做成 `.exe` 直接双击，Windows 可能弹出“Windows 已保护你的电脑 / 未知发布者”。`.cmd` 会调用 Windows 自带的、带微软签名的 PowerShell，把 C# 程序集读入内存后显示同一个 WinForms 界面，因此不会触发未签名 EXE 的 SmartScreen 提示。

请不要直接把 `LXMusicSourceManager.dll` 当作 EXE 双击，也不要从受限终端/本会话的文件卡片里启动。如果界面提示“写入被拒绝”或网络错误里提到“安全包中没有可用的凭证”，请改为在真正的 Windows 文件资源管理器中双击 `.cmd`；仍然失败时右键 `打开LX音源管理器.cmd` → **以管理员身份运行**。

### 如果一定要直接使用 EXE

包中也保留了同一程序的 `LXMusicSourceManager.exe`，供需要 EXE 文件的场景使用。不过它是未签名的本地编译程序，**Windows 是否直接放行由 SmartScreen 决定，程序自身无法保证双击永不弹窗**。

先从压缩包解压后第一次运行时，可以双击 `解除锁定并运行EXE.cmd`：它只对 `LXMusicSourceManager.exe` 执行一次 `Unblock-File`，清理由浏览器下载/压缩包带来的“来自 Internet”标记（`Zone.Identifier`），然后启动 EXE。它没有关闭 SmartScreen，也没有修改系统安全设置。通常这一步之后，再直接双击 EXE 就不会再显示“来自 Internet”的 SmartScreen 提示。

可以用下面的命令确认文件是否带有 Internet 标记：

```powershell
Get-Item .\LXMusicSourceManager.exe -Stream Zone.Identifier -ErrorAction SilentlyContinue
```

如果没有 `Zone.Identifier` 或已清除标记后，直接双击仍提示“未知发布者”，那就是 SmartScreen 的发布者信誉判断。未签名 EXE 没有可靠办法绕过它：需要购买受信任的代码签名证书并签名（EV 证书通常能立即获得信任，OV 需要积累信誉），或改用上面的 PowerShell 启动入口。**不建议为了一个程序关闭 SmartScreen。**

如果 LX Music 使用便携版或数据目录不在默认位置，可以带参数启动：

```powershell
.\打开LX音源管理器.cmd --data-dir "D:\Apps\lx-music-desktop\portable\userData\LxDatas"
```

## 界面操作

### 在线音源页

- **刷新列表**：重新读取 `https://lxmusic.app/sources` 的 22 个音源。
- 勾选一个或多个音源；也可以“全选”或“清空选择”。
- **优先用加速链接**：勾选后先走 `ghproxy.net` 加速链接，失败再试原始 GitHub 链接。
- **导入/更新后，把最后一个变更的音源设为当前音源**：勾选后，导入完成时把本次最后新增/更新的源设为当前音源；不勾选就不改当前音源。
- **导入选中**：下载、校验、写入。处理状态列显示：已新增、已更新、已存在（内容相同）、已跳过（同名旧版本）、下载失败等。

遇到“同名但内容不同”的已安装音源时，会弹窗询问：

- **是**：用新下载的版本原位更新同名音源，保留原音源 ID；
- **否**：保留旧版本并跳过该同名项，只处理其他没有冲突的源。

下载失败或没有选中的源不会影响其他成功源；如果全部下载失败，则不会写任何文件。

### 已安装音源页

- 查看 LX Music 当前的 `user_api.json` 中所有自定义源，显示版本、当前使用（绿色行）和是否被自动更新追踪。
- **刷新已安装**：重新从磁盘读取。
- **设为当前音源**：先选择一行，再点按钮；需要 LX Music 已退出。重新打开 LX Music 后生效。
- **检查并更新已安装**：重新读取在线列表并下载检查；只更新已安装且能匹配到的源（优先按追踪清单，其次按脚本 `@name`），不新增音源，不改当前音源。
- **启动 LX Music**：自动找到并启动 `lx-music-desktop.exe`。如果未检测到安装，会询问是否自动下载并安装官方最新版；确认后自动下载约 120 MB 安装包、静默安装到当前用户目录，并启动 LX Music。也支持用环境变量 `LX_MUSIC_EXE` 指向自定义位置。
- **打开数据目录**：在文件资源管理器中打开 `LxDatas`。

### 未安装 LX Music 时自动安装

点击“启动 LX Music”时如果找不到 `lx-music-desktop.exe`，程序会显示确认框。选择“是”后：

1. 访问 LX Music 官方仓库的 `releases/latest`，解析最新版本和 Windows x64 安装包；
2. 如果 `%LOCALAPPDATA%\lx-music-desktop-updater\pending` 里已有同一版本的官方安装包缓存，会直接复用；
3. 否则用 HTTPS 从 GitHub 官方 Release 下载到 `%TEMP%\LxSourceDesk\`，并校验文件大小和 PE 头；
4. 调用官方 NSIS 安装包的 `/S` 静默安装，等待安装完成后自动启动 LX Music。

如果在线查询失败，会尝试使用本机已有的官方更新缓存。安装包和安装后的 LX Music 属于 `lyswhut/lx-music-desktop` 官方项目，本工具不会修改安装包，也不会将安装包上传到任何地方。

### 写入前必须退出 LX Music

程序在导入、设为当前音源、检查更新时会先检测 `lx-music-desktop.exe`。检测到它仍运行时只提示，不写入文件，不会自动关闭音乐软件。

- 开启托盘模式：右键托盘图标 → 退出；
- 未开启托盘模式（你的配置）：直接关闭 LX Music 主窗口。

如果下载期间你启动了 LX Music，程序会在写入前再次检测并放弃本次写入，下次再操作即可。

## 自动构建、发布与代码签名

- 推送 `v*` 标签（例如 `v1.0.0`）时，[`.github/workflows/build-release.yml`](.github/workflows/build-release.yml) 会在 GitHub 托管的 `windows-latest` 运行器上调用 [`build.ps1`](build.ps1)，从源码重新编译并创建 GitHub Release 压缩包。
- 每个 GitHub Release 会直接附带 `LXMusicSourceManager.exe`（单文件 EXE 下载），同时提供完整的 `LxSourceDesk-v*-windows-x64.zip` 压缩包。
- 当前发布包是未签名版本，因此 Windows 仍可能显示“未知发布者”。
- 正在申请 [SignPath Foundation](https://signpath.org/) 的免费开源代码签名。完整政策、团队角色和隐私说明见 [`CODE_SIGNING.md`](CODE_SIGNING.md)。

本项目的代码签名政策：

> Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## 数据文件与兼容性

默认操作目录：

```text
%APPDATA%\lx-music-desktop\LxDatas\
├─ user_api.json              # 已安装源（本程序读取并写入）
├─ config_v2.json             # 当前音源设置（设为当前音源时修改）
├─ lx_source_importer.json    # 自动更新追踪清单（与命令行版共用）
├─ user_api.json.bak-*        # 每次写入前的自动备份
└─ config_v2.json.bak-*       # 当前音源设置的备份
```

兼容性：

- 与 LX Music 2.12.7 的 `user_api.json` 结构、字段和压缩格式一致；
- 既有 `gz_` + Base64 + zlib 脚本能读取，新增/更新的脚本也会按同样格式写回；
- `lx_source_importer.json` 与之前的 Node 命令行版共用，可继续用于自动追踪；
- 写入前自动生成时间戳备份；重复导入相同内容不会产生重复源；
- 同名源更新保留 ID 和 `allowShowUpdateAlert` 等字段；新增源的 `allowShowUpdateAlert` 与 LX Music 默认导入一致设为 `true`。

请保留 `lx_source_importer.json`：删掉后自动更新就不知道哪些已安装源需要追踪。确认一切正常后，旧的 `.bak-*` 备份可按需清理。

## 源码与构建

`src/` 中包含：

- `LxMusicCore.cs`：在线列表解析、HttpClient 下载、脚本元数据解析、SHA-256、zlib 压缩/解压、JSON 读写、导入/更新/启用逻辑；
- `MainForm.cs`：WinForms 手动操作界面；
- `Program.cs`：程序入口和 `--data-dir` 参数；
- `AssemblyInfo.cs`：产品名 `LxSourceDesk` 和版本 `1.0.0` 等程序集元数据。

`assets/` 中是应用图标文件（`icon.png`、多尺寸 `app.ico`）和预览图；`tools/generate_icon.py` 是图标的生成脚本。编译时会把 `assets/app.ico` 写入 EXE 图标资源，并作为 WinForms 窗口/任务栏图标加载。

`LxMusicCore.cs` 还负责未安装时的 LX Music 检测：通过 GitHub 官方 Release 页面解析 Windows x64 安装包，校验并下载，再以 `/S` 静默安装。

本程序使用 Windows 自带的 .NET Framework 4.x `csc.exe` 编译，没有第三方依赖。在仓库根目录直接运行：

```powershell
.\build.ps1
```

等价的手动编译命令（与 [`build.ps1`](build.ps1) 相同）见该脚本；脚本会生成 DLL，再复制为同内容的 EXE。

编译完成后保留 `启动LX音源管理器.ps1` 与 `打开LX音源管理器.cmd`；`.cmd` 会使用 PowerShell 加载生成的 DLL。如果还需要可直接双击的 EXE，把同一份二进制另存一份为 `.exe` 即可（与包内的 `LXMusicSourceManager.exe` 相同）：

```powershell
Copy-Item .\LXMusicSourceManager.dll .\LXMusicSourceManager.exe -Force
```

这个 EXE 同样没有商业代码签名，直接双击的表现取决于 Windows SmartScreen（见上面“如果一定要直接使用 EXE”）。

## 注意事项

- 第三方自定义源不是 LX Music 官方内置服务。导入前请确认来源可信，并遵守当地法律和音乐平台条款。
- 桌面版是**手动操作**工具；之前命令行版的 `启动LX并更新.cmd` 和 `安装自动更新.cmd` 仍可用于定时自动更新。
- 自动更新意味着新版本第三方代码会自动进入应用；本桌面版只有点击按钮时才操作。

## License

[MIT License](LICENSE)
