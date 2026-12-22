# LxSourceDesk

**LX Music 音源桌面管理器（C# WinForms）**

![LxSourceDesk 图标](assets/icon.png)

一个可以直接用鼠标操作的 Windows 桌面程序：一键导入在线音源、一键更新已安装音源、双击或右键设为当前音源、右键删除已安装音源、在线音源右键生成二维码分享原始链接、播放音乐。未安装 LX Music 时还能自动下载安装，并自动处理 LX Music 的关闭和重启。窗口配色跟随系统浅色 / 深色模式，并使用与推广站点相同的主题色。

> 本项目是第三方开源工具，**不是 LX Music 官方项目**。

窗口标题栏会显示当前版本号，例如 `LX Music 音源管理器 v1.4.0`。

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

- **刷新列表**：按钮位于列表下方、“一键导入”左侧；重新读取 `https://lxmusic.app/sources` 的 22 个音源。下载期间按钮不可点击，状态栏显示进度。
- **二维码安装**：在在线音源行上右键 → **二维码安装**。弹窗会显示该音源的原始在线脚本链接及二维码，可点“复制链接”。用手机扫码获取链接/文字后，可到 LX Music 的“自定义源管理 → 在线导入”中粘贴导入。
  - 二维码在本地生成，只包含原始链接，不包含脚本内容，也不会上传链接到第三方服务。
  - 在线列表里的每个音源都带有官方页面给出的原始链接，不需要先导入。

![二维码安装弹窗](preview-qr.png)
- 可以逐行勾选一个或多个音源；编号列下方有一个 **全选** 复选框，点一次选中全部，再点一次取消全部勾选。手动改动单行后，全选框也会同步状态；不再提供单独的“清空选择”按钮。
- **优先用加速链接**：默认勾选；先走 `ghproxy.net` 加速链接，失败再试原始 GitHub 链接。
- **一键导入**：有勾选时只导入勾选的音源，不再弹窗确认；没有勾选时会弹窗询问“是否导入全部”，点“是”后会把界面上的多选框全部选中，再导入在线列表的全部音源，点“否”取消。下载期间按钮不可点击，状态栏和处理状态列会显示进度。导入后不会自动修改当前音源；处理状态列会显示已新增、已更新、已存在（内容相同）、已跳过（同名旧版本）、下载失败等。
- 导入沿用一键自动流程：未安装会先安装，LX Music 正在运行时会自动关闭，已完成的操作按规则重新打开。同名冲突仍会弹出确认。
- **一键更新**：自动完成“安装检查 → 关闭 LX Music（如果正在运行）→ 下载 → 写入 → 按需重新打开”。只更新已经安装且能匹配到的音源，不新增，也不改当前音源；如果还没有已安装音源，会提示先使用“一键导入”。
- **播放音乐**：位于在线音源页底部；自动找到并启动 `lx-music-desktop.exe`。如果未检测到安装，会询问是否自动下载并安装官方最新版；确认后自动下载约 120 MB 安装包、静默安装到当前用户目录，并启动 LX Music。下载和安装期间按钮不可点击，状态栏显示进度。也支持用环境变量 `LX_MUSIC_EXE` 指向自定义位置。

遇到“同名但内容不同”的已安装音源时，会弹窗询问：

- **是**：用新下载的版本原位更新同名音源，保留原音源 ID；
- **否**：保留旧版本并跳过该同名项，只处理其他没有冲突的源。

下载失败或没有选中的源不会影响其他成功源；如果全部下载失败，则不会写任何文件。

### 已安装音源页

- 查看 LX Music 当前的 `user_api.json` 中所有自定义源，显示版本、当前使用（主题绿色行）和是否被自动更新追踪。
- **设为当前音源**：直接双击一行，或在行上右键 → **设为当前音源**；需要 LX Music 已退出。重新打开 LX Music 后生效。
- **删除音源**：在行上右键 → **删除音源**，确认后从 LX Music 的自定义源列表中移除。需要 LX Music 已退出。写入前会自动备份 `user_api.json`。如果删除的是当前音源，会同时清除当前音源设置；重新打开 LX Music 后生效。

已安装列表会在程序启动、导入、更新、删除和设置当前音源后自动刷新，不需要手动刷新。

### 未安装 LX Music 时自动安装

点击在线音源页的“播放音乐”时如果找不到 `lx-music-desktop.exe`，程序会显示确认框。选择“是”后：

1. 如果配置了 Gitee 安装包源，就从该 Gitee Release 解析 Windows x64 安装包；没有配置时访问 GitHub 官方仓库的 `releases/latest`；
2. 如果 `%LOCALAPPDATA%\lx-music-desktop-updater\pending` 里已有同一版本的官方安装包缓存，会直接复用；
3. 否则用 HTTPS 从配置的 Gitee 源或 GitHub 官方 Release 下载到 `%TEMP%\LxSourceDesk\`，并校验文件大小和 PE 头；
4. 调用官方 NSIS 安装包的 `/S` 静默安装，等待安装完成后自动启动 LX Music。

如果在线查询失败，会尝试使用本机已有的官方更新缓存。安装包和安装后的 LX Music 属于 `lyswhut/lx-music-desktop` 官方项目，本工具不会修改安装包，也不会将安装包上传到任何地方。

“一键导入”和“一键更新”也执行同样的安装检查：未安装时直接自动安装（“一键导入”仅在未勾选任何音源、询问是否导入全部时才会先显示导入范围确认框）；首次安装后会先启动 LX Music 一次，等 `LxDatas` 数据目录生成后自动关闭它，再继续导入或更新。首次安装后的这个初始化流程不会重新打开 LX Music。

#### 配置 Gitee 安装包来源

截至当前，LX Music 官方只把安装包发布在 GitHub；Gitee 的 `mirrors/lx-music-desktop` 只有源码，没有 `Setup.exe`，因此不能直接当成安装包源。若你已有存放官方 Windows x64 `lx-music-desktop-v*-x64-Setup.exe` 的 Gitee Release，可在下面任选一种方式配置：

- 在程序目录的 [`lx-music-installer-url.txt`](lx-music-installer-url.txt) 第一条非注释行写入一个 `gitee.com` 地址；
- 或设置环境变量 `LX_MUSIC_INSTALLER_URL`（会覆盖配置文件）。

支持 Gitee Release 页面、仓库地址或单个 `Setup.exe` 的 Gitee 直链。程序会调用 Gitee API 从 Release 中挑选文件名以 `-x64-Setup.exe` 结尾的附件，并拒绝非 `gitee.com` 地址。没有配置可用地址时，继续使用 GitHub 官方 Release。请不要把来源不明的第三方重打包 EXE 填到这里。

### 一键操作的自动关闭与重启规则

- 操作前 LX Music **正在运行**：先请求正常关闭；超时仍未退出时强制结束，然后写入配置。处理结束后会自动重新启动 LX Music。
- 操作前 LX Music **没有运行**：操作期间不会主动打开它，完成后也保持关闭。
- 操作前 **没有安装**：自动安装，然后启动一次生成数据目录并自动关闭，再执行导入或更新；完成后保持关闭。
- 如果下载期间你手动打开了 LX Music，“一键导入/一键更新”会在写入前自动关闭它，并在完成后重新打开。
- 强制结束 LX Music 可能丢失尚未保存的播放状态；当前音源改动仍需 LX Music 下次启动后生效。

### 写入前必须退出 LX Music

双击已安装行设为当前音源时，仍要求你先退出 LX Music；检测到它运行时只提示，不自动关闭。“一键导入”和“一键更新”则会按照上一节规则自动关闭和重启 LX Music。

- 开启托盘模式：右键托盘图标 → 退出；
- 未开启托盘模式（你的配置）：直接关闭 LX Music 主窗口。

手动操作时，如果下载期间你启动了 LX Music，程序会在写入前再次检测并放弃本次写入，下次再操作即可。

## 自动构建、发布与代码签名

- 推送 `v*` 标签（例如 `v1.0.0`）时，[`.github/workflows/build-release.yml`](.github/workflows/build-release.yml) 会在 GitHub 托管的 `windows-latest` 运行器上调用 [`build.ps1`](build.ps1)，从源码重新编译并创建 GitHub Release 压缩包。
- 每个 GitHub Release 会直接附带带版本号的单文件 EXE，例如 `LxSourceDesk-v1.4.0-windows-x64.exe`，同时提供完整的 `LxSourceDesk-v1.4.0-windows-x64.zip` 压缩包。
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

- `LxMusicCore.cs`：在线列表解析、HttpClient 下载、脚本元数据解析、SHA-256、zlib 压缩/解压、JSON 读写、导入/更新/启用逻辑，以及 LX Music 检测、自动安装、关闭、首次初始化和 Gitee 安装包源解析；
- `MainForm.cs`：WinForms 界面和右键菜单；
- `AppTheme.cs`：跟随系统浅色 / 深色模式，并使用与推广站点相同的主题色；
- `QrCodeForm.cs`：本地生成并显示原始音源链接二维码、复制链接的弹窗；
- `QrCode/`：裁剪并适配到 C# 5 编译器的 QRCoder 1.4.3 二维码编码代码（MIT，见 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)）；
- `Program.cs`：程序入口和 `--data-dir` 参数；
- `AssemblyInfo.cs`：产品名 `LxSourceDesk` 和版本 `1.4.0` 等程序集元数据。

`assets/` 中是应用图标文件（`icon.png`、多尺寸 `app.ico`）和预览图；`tools/generate_icon.py` 是图标的生成脚本。编译时会把 `assets/app.ico` 写入 EXE 图标资源，并作为 WinForms 窗口/任务栏图标加载。

`LxMusicCore.cs` 还负责未安装时的 LX Music 检测：可从配置的 Gitee Release 或 GitHub 官方 Release 解析 Windows x64 安装包，校验并下载，再以 `/S` 静默安装。

本程序使用 Windows 自带的 .NET Framework 4.x `csc.exe` 编译；QR 生成代码来自随源码提供的 QRCoder 1.4.3（MIT），不引用外部运行时 DLL。在仓库根目录直接运行：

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
- 桌面版所有联网、关闭、安装和写入操作都只在点击按钮后发生；之前命令行版的 `启动LX并更新.cmd` 和 `安装自动更新.cmd` 仍可用于定时自动更新。
- 一键操作会自动关闭并按需重启 LX Music；自动更新意味着新版本第三方代码会在点击后进入应用。

## License

[MIT License](LICENSE)
