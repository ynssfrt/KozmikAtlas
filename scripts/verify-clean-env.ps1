param(
    [string]$PublishDir = ''
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($PublishDir)) {
    $PublishDir = Join-Path $repoRoot 'publish\KozmikAtlas-win-x64-sc'
}

if (-not (Test-Path (Join-Path $PublishDir 'KozmikAtlas.WinForms.exe'))) {
    throw "Yayin paketi bulunamadi: $PublishDir. Once scripts/publish-release.ps1 calistirin."
}

$sandbox = Join-Path $env:TEMP ("KozmikAtlas_CleanEnv_" + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$appCopy = Join-Path $sandbox 'App'
$cleanLocalAppData = Join-Path $sandbox 'CleanLocalAppData'
New-Item -ItemType Directory -Path $appCopy -Force | Out-Null
New-Item -ItemType Directory -Path $cleanLocalAppData -Force | Out-Null

Write-Host '=== 1. Yayin Paketi Gizlilik Taramasi (NFR-06) ===' -ForegroundColor Cyan
$leakedFiles = Get-ChildItem $PublishDir -Recurse -Include '*.db', 'settings.json', '*.secret', '.env' -ErrorAction SilentlyContinue
if ($leakedFiles) {
    throw "Yayin paketinde olmamasi gereken yerel dosya bulundu: $($leakedFiles.FullName -join ', ')"
}
$keyHitsInPublish = Select-String -Path (Get-ChildItem $PublishDir -Recurse -Include '*.json', '*.config', '*.txt', '*.md' -ErrorAction SilentlyContinue) `
    -Pattern 'AIza[0-9A-Za-z\-_]{20,}' -ErrorAction SilentlyContinue
if ($keyHitsInPublish) {
    throw 'Yayin paketinde olasi Gemini API anahtari tespit edildi!'
}
Write-Host '  [OK] Yayin paketinde .db, settings.json veya API anahtari yok.' -ForegroundColor Green

Write-Host '=== 2. Git Gecmisi Gizli Anahtar Taramasi (NFR-06) ===' -ForegroundColor Cyan
Push-Location $repoRoot
$gitDiffText = git log -p --all
$trackedSecrets = git ls-files '*.db' '*settings.json' '*.secret' '.env'
Pop-Location
if ($trackedSecrets) {
    throw "Git reposunda izlenen yasak dosya var: $($trackedSecrets -join ', ')"
}
$gitKeyHits = $gitDiffText | Select-String -Pattern 'AIza[0-9A-Za-z\-_]{20,}' | Where-Object { $_.Line -notmatch 'AIzaSyFakeTestKey' }
if ($gitKeyHits) {
    throw 'Git gecmisinde gercek/olasi API anahtari tespit edildi!'
}
Write-Host '  [OK] Git gecmisinde gercek API anahtari veya .db dosyasi yok.' -ForegroundColor Green

Write-Host '=== 3. Izole Temiz Ortam Kurulum ve Ilk Acilis Testi (NFR-07) ===' -ForegroundColor Cyan
Copy-Item -Path "$PublishDir\*" -Destination $appCopy -Recurse -Force

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = Join-Path $appCopy 'KozmikAtlas.WinForms.exe'
$psi.WorkingDirectory = $appCopy
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['KOZMIK_ATLAS_DATA_DIR'] = Join-Path $cleanLocalAppData 'KozmikAtlas'

$proc = [System.Diagnostics.Process]::Start($psi)
$dbPath = Join-Path $cleanLocalAppData 'KozmikAtlas\atlas.db'
$logsDir = Join-Path $cleanLocalAppData 'KozmikAtlas\Logs'

$deadline = (Get-Date).AddSeconds(25)
$initialized = $false
while ((Get-Date) -lt $deadline) {
    if ($proc.HasExited) {
        throw "Uygulama beklenmedik sekilde kapandi! ExitCode=$($proc.ExitCode)"
    }
    if ((Test-Path $dbPath) -and (Test-Path $logsDir)) {
        $logs = Get-ChildItem $logsDir -Filter 'app-*.log' -ErrorAction SilentlyContinue
        if ($logs) {
            $logContent = Get-Content $logs[0].FullName -Raw -ErrorAction SilentlyContinue
            if ($logContent -match 'Veritaban') {
                $initialized = $true
                break
            }
        }
    }
    Start-Sleep -Milliseconds 500
}

Start-Sleep -Seconds 2
$stillRunning = -not $proc.HasExited
if ($stillRunning) {
    $proc.Kill()
    $proc.WaitForExit(5000) | Out-Null
}

if (-not $initialized) {
    throw "Temiz ortamda ilk acilis veritabani/gunluk baslatmasi dogrulanamadi ($dbPath)."
}

$dbSize = (Get-Item $dbPath).Length
$walPath = "$dbPath-wal"
$walSize = if (Test-Path $walPath) { (Get-Item $walPath).Length } else { 0 }
$logText = (Get-Content (Get-ChildItem $logsDir -Filter 'app-*.log')[0].FullName -Raw).Trim()

Write-Host "  [OK] Uygulama Visual Studio olmadan temiz ortamda baslatildi (StillRunning=$stillRunning)." -ForegroundColor Green
Write-Host "  [OK] Yerel SQLite DB olustu: atlas.db ($dbSize B) + WAL ($walSize B)." -ForegroundColor Green
Write-Host "  [OK] Ilk acilis gunlugu: $logText" -ForegroundColor Green

# Cleanup sandbox
try {
    Remove-Item $sandbox -Recurse -Force -ErrorAction SilentlyContinue
} catch {
}

Write-Host '=== TUM TEMIZ ORTAM VE GUVENLIK TESTLERI BASARILI ===' -ForegroundColor Green
