# 截图存档冒烟测试（内容无关，锁屏也能跑）：
#   --screenshot --out <temp.png> → 退出码 0、文件存在、PNG 魔数、尺寸 = 虚拟桌面
param([string]$Exe)

$ErrorActionPreference = 'Stop'

if (-not $Exe) {
    $candidates = Get-ChildItem -Path (Join-Path $PSScriptRoot '..\src\SnapText\bin\Release') -Recurse -Filter SnapText.exe -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending
    if (-not $candidates) { throw '找不到 SnapText.exe，请先构建或发布' }
    $Exe = $candidates[0].FullName
}
Write-Host "Exe: $Exe"

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class SnapShotSmoke {
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int nIndex);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
'@
[SnapShotSmoke]::SetProcessDPIAware() | Out-Null
$vw = [SnapShotSmoke]::GetSystemMetrics(78)   # SM_CXVIRTUALSCREEN
$vh = [SnapShotSmoke]::GetSystemMetrics(79)   # SM_CYVIRTUALSCREEN

$out = Join-Path ([System.IO.Path]::GetTempPath()) ("snaptext-smoke-shot-" + [guid]::NewGuid().ToString('N') + ".png")
$results = [ordered]@{}

try {
    & $Exe --screenshot --out $out | Out-Null
    $code = $LASTEXITCODE
    $results['exit-code'] = if ($code -eq 0) { 'PASS' } else { "FAIL (exit=$code)" }

    $exists = Test-Path $out
    $results['file-exists'] = if ($exists) { 'PASS' } else { 'FAIL' }

    if ($exists) {
        $img = [System.Drawing.Image]::FromFile($out)
        try {
            $ok = ($img.Width -eq $vw -and $img.Height -eq $vh)
            $results['dimensions'] = if ($ok) { "PASS ($($img.Width)x$($img.Height))" } else { "FAIL (got $($img.Width)x$($img.Height), want ${vw}x${vh})" }
        } finally { $img.Dispose() }

        $bytes = [System.IO.File]::ReadAllBytes($out)
        $isPng = ($bytes.Length -ge 8 -and $bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50 -and $bytes[2] -eq 0x4E -and $bytes[3] -eq 0x47)
        $results['png-magic'] = if ($isPng) { 'PASS' } else { 'FAIL' }
    }
}
finally {
    if (Test-Path $out) { Remove-Item $out -Force -ErrorAction SilentlyContinue }
}

$fail = $false
foreach ($k in $results.Keys) {
    Write-Host ("- {0}: {1}" -f $k, $results[$k])
    if ($results[$k] -like 'FAIL*') { $fail = $true }
}
Write-Host ("SCREENSHOT_RESULT: " + $(if ($fail) { 'FAIL' } else { 'PASS' }))
if ($fail) { exit 1 }
