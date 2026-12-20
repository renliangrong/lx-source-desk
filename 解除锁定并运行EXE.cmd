@echo off
chcp 65001>nul
setlocal
set "APP=%~dp0LXMusicSourceManager.exe"

if not exist "%APP%" (
  echo 找不到 LXMusicSourceManager.exe。
  pause
  exit /b 1
)

rem 清理由浏览器下载/压缩包解压带来的“来自 Internet”标记（Zone.Identifier）。
rem 这不会关闭 SmartScreen，也不会修改系统安全设置。
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -Command "try { Unblock-File -LiteralPath $env:APP -ErrorAction Stop } catch { }"

start "" "%APP%" %*
exit /b %ERRORLEVEL%
