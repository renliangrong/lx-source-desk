$ErrorActionPreference = 'Stop'

try {
    if ([string]::IsNullOrWhiteSpace($env:LX_MUSIC_INSTALLER_URL)) {
        $installerSourceFile = Join-Path $PSScriptRoot 'lx-music-installer-url.txt'
        if (Test-Path -LiteralPath $installerSourceFile) {
            foreach ($line in [System.IO.File]::ReadAllLines($installerSourceFile)) {
                $trimmed = $line.Trim()
                if ($trimmed.Length -gt 0 -and -not $trimmed.StartsWith('#')) {
                    $env:LX_MUSIC_INSTALLER_URL = $trimmed
                    break
                }
            }
        }
    }
    $assemblyPath = Join-Path $PSScriptRoot 'LXMusicSourceManager.dll'
    $assemblyBytes = [System.IO.File]::ReadAllBytes($assemblyPath)
    $assembly = [System.Reflection.Assembly]::Load($assemblyBytes)
    $type = $assembly.GetType('LxMusicSourceManager.Program', $true)
    $method = $type.GetMethod('Main', [System.Reflection.BindingFlags]'Static,NonPublic')
    $parameters = New-Object 'object[]' 1
    $parameters[0] = [string[]]$args
    [void]$method.Invoke($null, $parameters)
} catch {
    try {
        $logPath = Join-Path $PSScriptRoot 'launcher-error.log'
        ($_.Exception.ToString()) | Set-Content -LiteralPath $logPath -Encoding UTF8
    } catch { }
    Add-Type -AssemblyName System.Windows.Forms
    $message = "Failed to start LX Music Source Manager.`r`n`r`n" + $_.Exception.Message
    [void][System.Windows.Forms.MessageBox]::Show(
        $message,
        'LX Music Source Manager',
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Error
    )
    exit 1
}
