param(
    [switch]$FrameworkDependent,
    [switch]$SkipTests,
    [switch]$CreateZip
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repoRoot

Write-Host '=== 1. Kozmik Atlas Test Dogrulamasi ===' -ForegroundColor Cyan
if (-not $SkipTests) {
    dotnet test tests/KozmikAtlas.Tests/KozmikAtlas.Tests.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Testler basarisiz oldugu icin yayinlama durduruldu.' }
}

$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }
$modeTag = if ($FrameworkDependent) { 'win-x64-fd' } else { 'win-x64-sc' }
$outDir = Join-Path $repoRoot "publish\KozmikAtlas-$modeTag"

if (Test-Path $outDir) {
    Remove-Item $outDir -Recurse -Force
}

Write-Host "=== 2. Release Publish ($modeTag, SelfContained=$selfContained) ===" -ForegroundColor Cyan
dotnet publish src/KozmikAtlas.WinForms/KozmikAtlas.WinForms.csproj `
    -c Release `
    -r win-x64 `
    --self-contained $selfContained `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $outDir

if ($LASTEXITCODE -ne 0) { throw 'dotnet publish basarisiz oldu.' }

# Security sanity check (NFR-06): ensure no user DB or API key config leaked into publish output
$forbidden = Get-ChildItem $outDir -Recurse -Include '*.db', 'settings.json', '*.secret', '.env' -ErrorAction SilentlyContinue
if ($forbidden) {
    $forbidden | Remove-Item -Force
    Write-Warning 'Yayin klasorundeki hassas/yerel dosyalar temizlendi.'
}

# Copy user guide into publish package
Copy-Item (Join-Path $repoRoot 'docs\08-kurulum-ve-kullanim-kilavuzu.md') (Join-Path $outDir 'KURULUM_VE_KULLANIM.md') -Force
Copy-Item (Join-Path $repoRoot 'README.md') (Join-Path $outDir 'README.md') -Force

Write-Host "Yayin klasoru hazir: $outDir" -ForegroundColor Green

if ($CreateZip) {
    $zipPath = Join-Path $repoRoot "publish\KozmikAtlas-$modeTag.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path "$outDir\*" -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host "ZIP paketi olusturuldu: $zipPath" -ForegroundColor Green
}
