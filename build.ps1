# 编译 FoxColor.exe（.NET Framework 4.x，csc 单文件）
$ErrorActionPreference = "Stop"

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "找不到 csc.exe: $csc" }

$src = Join-Path $PSScriptRoot "FoxColor.cs"`r`n$asm = Join-Path $PSScriptRoot "AssemblyInfo.cs"
$manifest = Join-Path $PSScriptRoot "app.manifest"
$icon = Join-Path $PSScriptRoot "foxcolor.ico"`r`n`r`n$word = Join-Path $PSScriptRoot "assets\foxword.png"`r`n$support = Join-Path $PSScriptRoot "assets\support.png"
$out = Join-Path $PSScriptRoot "FoxColor.exe"

& $csc /nologo /target:winexe /platform:anycpu /optimize+ `
    "/win32manifest:$manifest" "/win32icon:$icon" "/resource:$icon,foxcolor.ico" "/resource:$word,foxword.png" "/resource:$support,support.png" `
    "/out:$out" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    $src $asm
if ($LASTEXITCODE -ne 0) { throw "编译失败，exit=$LASTEXITCODE" }

Write-Host ("OK: " + $out + "  " + (Get-Item $out).Length + " bytes")





