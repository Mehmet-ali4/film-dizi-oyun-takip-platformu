# publish\ içindeki CinePlay Track.exe için Masaüstü kısayolu oluşturur.
# Kullanım:
#   .\kisayol-olustur.ps1
$ErrorActionPreference = "Stop"
$repoKoku = $PSScriptRoot
$publishKlasoru = Join-Path $repoKoku "publish"
$exeYolu = Join-Path $publishKlasoru "CinePlay Track.exe"
$ikonYolu = Join-Path $publishKlasoru "Resources\logo.ico"

if (-not (Test-Path $exeYolu)) {
    Write-Host "Hata: '$exeYolu' bulunamadı. Önce .\yayinla.ps1 betiğini çalıştırın." -ForegroundColor Red
    exit 1
}

$masaustu = [Environment]::GetFolderPath("Desktop")
$kisayolYolu = Join-Path $masaustu "CinePlay Track.lnk"

$shell = New-Object -ComObject WScript.Shell
$kisayol = $shell.CreateShortcut($kisayolYolu)
$kisayol.TargetPath = $exeYolu
$kisayol.WorkingDirectory = $publishKlasoru
$kisayol.Description = "CinePlay Track - Film, Dizi ve Oyun Takip ve Keşif Platformu"
if (Test-Path $ikonYolu) {
    $kisayol.IconLocation = "$ikonYolu,0"
}
$kisayol.Save()

Write-Host "Masaüstü kısayolu oluşturuldu: $kisayolYolu" -ForegroundColor Green
