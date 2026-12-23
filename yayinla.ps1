# CinePlay Track yayınlama betiği (.NET 10, win-x64, self-contained, klasör çıktısı)
# Kullanım:
#   .\yayinla.ps1
#   .\yayinla.ps1 -AnahtarlariKopyala
param(
    [switch]$AnahtarlariKopyala
)

$ErrorActionPreference = "Stop"
$repoKoku = $PSScriptRoot
$projeYolu = Join-Path $repoKoku "FilmDiziOyunTakip.UI\FilmDiziOyunTakip.UI.csproj"
$ciktiKlasoru = Join-Path $repoKoku "publish"

if (Test-Path $ciktiKlasoru) {
    Write-Host "Eski publish klasörü temizleniyor..."
    Remove-Item -Recurse -Force $ciktiKlasoru
}

Write-Host "CinePlay Track yayınlanıyor (Release, win-x64, self-contained)..."
dotnet publish $projeYolu `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:PublishTrimmed=false `
    -p:PublishReadyToRun=false `
    -o $ciktiKlasoru

if ($LASTEXITCODE -ne 0) {
    Write-Host "Yayınlama başarısız oldu (kod: $LASTEXITCODE)." -ForegroundColor Red
    exit $LASTEXITCODE
}

# Her ihtimale karşı otomatik kopyalanmış gerçek appsettings.json varsa temizle.
$publishAyar = Join-Path $ciktiKlasoru "appsettings.json"
if (Test-Path $publishAyar) {
    Remove-Item -Force $publishAyar
}

if ($AnahtarlariKopyala) {
    $kaynakAyar = Join-Path $repoKoku "appsettings.json"
    if (Test-Path $kaynakAyar) {
        Copy-Item -Path $kaynakAyar -Destination $publishAyar -Force
        Write-Host ""
        Write-Host "UYARI: Bu klasörü paylaşmayın, anahtarlar içeriyor!" -ForegroundColor Yellow
    } else {
        Write-Host "Uyarı: Repo kökünde appsettings.json bulunamadı; kopyalanmadı." -ForegroundColor Yellow
    }
}

Write-Host ""
Write-Host "Yayınlama tamamlandı: $ciktiKlasoru" -ForegroundColor Green
