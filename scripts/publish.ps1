#requires -Version 7.0
param(
    [string]$Version = '2.0.0'
)

$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw '版本格式应为数字形式，例如 2.0.0。'
}

$repoDir = Split-Path $PSScriptRoot -Parent
$artifactsDir = Join-Path $repoDir 'artifacts'
$publishDir = Join-Path $artifactsDir "publish-$Version"
$packageName = "pvz-fusion-trainer-4.2-win-x64-v$Version"
$packageDir = Join-Path $artifactsDir $packageName
$archivePath = Join-Path $artifactsDir "$packageName.zip"

foreach ($outputPath in @($publishDir, $packageDir, $archivePath)) {
    if (Test-Path -LiteralPath $outputPath) {
        throw "输出已存在，请先移走旧产物：$outputPath"
    }
}

$projectPath = Join-Path $repoDir 'src/pvz_fusion_cheats_wpf.csproj'
& dotnet publish $projectPath -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o $publishDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish 失败，退出码：$LASTEXITCODE"
}

New-Item -ItemType Directory -Path $packageDir | Out-Null
Copy-Item -LiteralPath (Join-Path $publishDir 'pvz_fusion_cheats_wpf.exe') -Destination $packageDir
foreach ($name in @('LICENSE', 'NOTICE.md', 'README.md')) {
    Copy-Item -LiteralPath (Join-Path $repoDir $name) -Destination $packageDir
}
Compress-Archive -LiteralPath $packageDir -DestinationPath $archivePath
Write-Output "下载包：$archivePath"
