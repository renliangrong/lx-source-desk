@echo off
chcp 65001>nul
setlocal
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -STA -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0启动LX音源管理器.ps1" %*
exit /b %ERRORLEVEL%
