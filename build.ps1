[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "C# compiler not found: $csc"
}

Push-Location $root
try {
    & $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
        /win32icon:assets\app.ico `
        '/resource:assets\app.ico,LxSourceDesk.app.ico' `
        /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll `
        /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll `
        /reference:System.IO.Compression.dll /reference:System.Net.Http.dll `
        /out:LXMusicSourceManager.dll `
        src\Program.cs src\MainForm.cs src\LxMusicCore.cs src\QrCodeForm.cs src\AppTheme.cs `
        src\QrCode\QRCodeGenerator.cs src\QrCode\QRCodeData.cs src\QrCode\DataTooLongException.cs `
        src\AssemblyInfo.cs
    if ($LASTEXITCODE -ne 0) {
        throw "csc.exe failed with exit code $LASTEXITCODE"
    }

    Copy-Item -LiteralPath 'LXMusicSourceManager.dll' -Destination 'LXMusicSourceManager.exe' -Force
    $info = (Get-Item -LiteralPath 'LXMusicSourceManager.dll').VersionInfo
    $hash = (Get-FileHash -LiteralPath 'LXMusicSourceManager.dll' -Algorithm SHA256).Hash
    Write-Host "Built LxSourceDesk $($info.ProductVersion) ($($info.FileDescription))"
    Write-Host "SHA256 $hash"
}
finally {
    Pop-Location
}
