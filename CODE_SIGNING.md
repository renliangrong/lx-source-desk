# Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

This policy applies to the **LxSourceDesk** Windows desktop application in this repository. SignPath Foundation application is in preparation/pending; until it is approved and signing is configured, published binaries are unsigned.

## Project

- Project: LxSourceDesk — a Windows desktop manager for LX Music custom sources
- Repository: https://github.com/renliangrong/lx-source-desk
- License: [MIT](LICENSE)
- Releases and downloads: https://github.com/renliangrong/lx-source-desk/releases

## Signed artifacts

Each versioned release is built on a GitHub-hosted runner (`windows-latest`) from the source at the release tag by [`.github/workflows/build-release.yml`](.github/workflows/build-release.yml), using [`build.ps1`](build.ps1) and the .NET Framework C# compiler included with Windows.

The intended signed artifacts are the Windows x64 build outputs in the release archive:

- `LXMusicSourceManager.exe` — the optional directly runnable application
- `LXMusicSourceManager.dll` — the same managed assembly loaded by the PowerShell launcher

Only artifacts built from this repository by the GitHub Actions workflow should be submitted for signing.

## Team roles

- **Author / committer / reviewer:** [renliangrong](https://github.com/renliangrong), repository owner
- **Approver:** [renliangrong](https://github.com/renliangrong), repository owner

Changes from people outside the project are submitted as pull requests and reviewed by the owner before merge. Every signing request is reviewed and manually approved by the approver. Multi-factor authentication is required on GitHub and on the SignPath account for all team members.

## Privacy policy

**This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.**

LxSourceDesk has no telemetry, analytics, advertising, accounts, or automatic background service. It reads and writes only local LX Music data files in the current user's `LxDatas` folder:

```text
%APPDATA%\lx-music-desktop\LxDatas\
```

When the user clicks **刷新列表** / **一键导入** / **一键更新**, the program sends normal HTTP(S) requests to:

- `https://lxmusic.app/sources` — the public list page shown in the application UI;
- the original GitHub raw links and optional accelerator links displayed in that list — to download the selected or tracked custom-source scripts.

When **播放音乐** is clicked and LX Music is not installed, after an explicit confirmation dialog the program obtains the official Windows x64 installer. The same installer step runs directly from the explicit **一键导入** / **一键更新** actions when LX Music is missing. If the user has configured a Gitee installer source through the local `lx-music-installer-url.txt` file or `LX_MUSIC_INSTALLER_URL` environment variable, the program contacts that `gitee.com` URL or the Gitee API endpoint for that repository to locate the Windows x64 `Setup.exe`. Otherwise it contacts `https://github.com/lyswhut/lx-music-desktop/releases/latest` and the official `github.com/lyswhut/lx-music-desktop` release asset URL. It also checks `%LOCALAPPDATA%\lx-music-desktop-updater\pending` for an existing official installer cache. It downloads the installer to the local temp folder, validates its size and PE header, and runs it with the NSIS `/S` silent-install option so the official installer installs LX Music for the current user.

No filename, account information, telemetry, or other personal information is uploaded by LxSourceDesk. Catalog metadata and downloaded third-party scripts are stored locally. The program does not execute downloaded source scripts itself; LX Music may load a script when the user selects or restarts with that source. Third-party LX Music sources are separate software and may contact their own endpoints when used by LX Music. The LX Music installer is software from the separate official `lyswhut/lx-music-desktop` project (or a Gitee-hosted mirror explicitly configured by the user) and performs its own installation normally when the user chooses to install it. A Gitee-hosted mirror is operated by whoever publishes that Gitee repository, not by this project. The **二维码安装** dialog renders the selected source's stored original URL as a QR code locally; it sends no network request and uploads nothing.

## Local changes and removal

LxSourceDesk is a portable application with no installer. It does not create services, scheduled tasks, registry auto-start entries, or browser extensions. It changes LX Music's `user_api.json` and optionally `config_v2.json` only after an explicit user action and creates timestamped backups before writing. Manual buttons require the user to exit LX Music first. The explicit one-click actions may ask a running LX Music process to close, terminate it if it does not exit, launch it once after a fresh installation to create the local `LxDatas` directory, and then close it again; if LX Music was already running when the action began, the program restarts it after the write attempt. These lifecycle actions are local process operations only and send no data. The optional auto-install runs the separate LX Music installer through the user's explicit click or confirmation; that installer creates LX Music's normal shortcuts/uninstall registration.

To remove the application, delete its program folder. Its effects inside LX Music can be reverted by restoring the generated `user_api.json.bak-*` / `config_v2.json.bak-*` backups while LX Music is closed. Any third-party custom source content is outside this project's control and is provided by the source list the user chooses to use.

## Security

The project does not contain malware, potentially unwanted programs, or tools for finding or exploiting vulnerabilities. Reports about the project or a release can be sent to the repository owner through GitHub.
