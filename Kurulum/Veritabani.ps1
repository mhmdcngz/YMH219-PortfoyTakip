# Portföy Takip'in veritabanını hazırlar. Kurulum programı tarafından çalıştırılır.
# Çıkış kodları: 0 tamam, 1 Docker yok, 2 Docker kapalı, 3 eski veritabanı var, 4 veritabanı başlamadı.
param(
    # Kontrol: Docker hazır mı? Kur: .env dosyasını yazıp veritabanını başlatır. Kaldir: konteyneri siler.
    [ValidateSet("Kontrol", "Kur", "Kaldir")] [string]$Islem,

    # Programın kurulduğu klasör.
    [string]$Klasor,

    # Gemini anahtarının yazıldığı geçici dosya. Anahtar komut satırında görünmesin diye dosyayla verilir.
    [string]$AnahtarDosyasi
)

# Docker yeni kurulduysa yolu henüz tanınmayabilir, bilinen yerlere de bakılır.
$env:Path += ";$env:ProgramFiles\Docker\Docker\resources\bin;$env:LOCALAPPDATA\Programs\DockerDesktop\resources\bin"
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { exit 1 }

# Docker komutunu sessizce çalıştırır, başarılıysa doğru döndürür.
function Test-Docker([string]$Komut) {
    cmd /c "docker $Komut >nul 2>nul"
    return $LASTEXITCODE -eq 0
}

# SQL Server'ın kabul edeceği, büyük harf, küçük harf ve rakam içeren rastgele parola üretir.
function New-Parola {
    $harfler = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789"
    $uretici = [Security.Cryptography.RandomNumberGenerator]::Create()
    do {
        $baytlar = New-Object byte[] 24
        $uretici.GetBytes($baytlar)
        $parola = -join ($baytlar | ForEach-Object { $harfler[$_ % $harfler.Length] })
    } until ($parola -cmatch "[A-Z]" -and $parola -cmatch "[a-z]" -and $parola -match "[0-9]")
    return $parola
}

# Boş bir port bulur. 1433'ü bilgisayardaki başka bir SQL Server kullanıyor olabilir.
function Get-BosPort {
    $dolu = (Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue).LocalPort
    foreach ($port in @(1433) + (14330..14399)) {
        if ($dolu -notcontains $port) { return $port }
    }
    throw "Boş port bulunamadı."
}

# Konteyner silinir ama veriler Docker'da kalır, program yeniden kurulunca kullanılır.
if ($Islem -eq "Kaldir") {
    Set-Location $Klasor
    [void](Test-Docker "compose down")
    exit 0
}

if (-not (Test-Docker "ps")) { exit 2 }
if ($Islem -eq "Kontrol") { exit 0 }

$host.UI.RawUI.WindowTitle = "Portföy Takip: veritabanı hazırlanıyor"
Set-Location $Klasor
$ayarDosyasi = Join-Path $Klasor ".env"

# Var olan ayar dosyasına dokunulmaz, yoksa yeni parola eski veritabanını açmazdı.
if (-not (Test-Path $ayarDosyasi)) {
    # Verilerin saklandığı birimin adı compose dosyasından öğrenilir.
    $env:SA_PAROLA = "gecici"
    $birim = (docker compose config --format json | ConvertFrom-Json).volumes.sqlverisi.name
    Remove-Item Env:SA_PAROLA

    # Önceki kurulumdan veri kaldıysa parolası bilinmediği için devam edilmez, veriler de silinmez.
    if (Test-Docker "volume inspect $birim") { exit 3 }

    $anahtar = ""
    if ($AnahtarDosyasi -and (Test-Path $AnahtarDosyasi)) {
        $anahtar = [string](Get-Content $AnahtarDosyasi -TotalCount 1)
    }

    $satirlar = "SA_PAROLA=$(New-Parola)", "GEMINI_API_KEY=$($anahtar.Trim())", "VERITABANI_PORTU=$(Get-BosPort)"
    [IO.File]::WriteAllLines($ayarDosyasi, [string[]]$satirlar)
}

Write-Host "Veritabanı hazırlanıyor. İlk kurulumda SQL Server indirilir, bu birkaç dakika sürebilir."
Write-Host "Bu pencere kendiliğinden kapanacak.`n"
docker compose up -d
if ($LASTEXITCODE -ne 0) { exit 4 }

# SQL Server bağlantı kabul edene kadar en fazla iki dakika beklenir.
Write-Host "`nSQL Server'ın açılması bekleniyor..."
for ($i = 0; $i -lt 60; $i++) {
    $gunluk = cmd /c "docker compose logs veritabani 2>&1"
    if ($gunluk -match "SQL Server is now ready for client connections") { exit 0 }
    Start-Sleep -Seconds 2
}
exit 4
