; Portföy Takip'in kurulum programı. Inno Setup 6 ile derlenir.
; Önce program paketlenir, sonra bu dosya derlenir. Komutlar README'dedir.

#define Ad "Portföy Takip"
#define Surum "1.1.1"

; Denemelerde başka bir compose dosyası kullanılabilsin diye dışarıdan değiştirilebilir.
#ifndef ComposeDosyasi
  #define ComposeDosyasi "..\docker-compose.yml"
#endif

[Setup]
AppId={{7D0B6C52-3B0E-4B52-9C61-5E1A2F6B8D43}
AppName={#Ad}
AppVersion={#Surum}
AppPublisher=Muhammed Cengiz
AppPublisherURL=https://github.com/mhmdcngz/YMH219-PortfoyTakip
; Program ayarlarını kendi klasöründe tuttuğu için kullanıcının klasörüne kurulur, yönetici izni gerekmez.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\Portfoy Takip
DefaultGroupName={#Ad}
DisableProgramGroupPage=yes
DisableWelcomePage=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\bin\Kurulum
OutputBaseFilename=PortfoyTakip-Kurulum-{#Surum}
SetupIconFile=..\Kaynaklar\uygulama.ico
UninstallDisplayIcon={app}\PortfoyTakip.exe
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol ekle"

[Files]
; Gizli ayarların bulunduğu .env dosyası pakete hiçbir zaman alınmaz.
Source: "..\bin\Yayin\*"; DestDir: "{app}"; Excludes: ".env,*.pdb"; Flags: recursesubdirs ignoreversion
Source: "{#ComposeDosyasi}"; DestDir: "{app}"; DestName: "docker-compose.yml"; Flags: ignoreversion
Source: "Veritabani.ps1"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#Ad}"; Filename: "{app}\PortfoyTakip.exe"
Name: "{userdesktop}\{#Ad}"; Filename: "{app}\PortfoyTakip.exe"; Tasks: masaustu

[Run]
Filename: "{app}\PortfoyTakip.exe"; Description: "{#Ad} uygulamasını aç"; Flags: nowait postinstall skipifsilent; Check: VeritabaniHazir

[UninstallRun]
; Konteyner silinir. Portföyler ve .env dosyası yeniden kurulum için kalır.
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\Veritabani.ps1"" -Islem Kaldir -Klasor ""{app}"""; Flags: runhidden; RunOnceId: "KonteynerSil"

[Code]
var
  AnahtarSayfasi: TInputQueryWizardPage;
  Hazir: Boolean;

// Veritabanı başarıyla açıldıysa kurulum sonunda program da açılabilir.
function VeritabaniHazir: Boolean;
begin
  Result := Hazir;
end;

// Yardımcı betiği çalıştırır ve çıkış kodunu döndürür.
function BetikCalistir(Betik, Parametreler: String; Pencere: Integer): Integer;
begin
  if not Exec('powershell.exe', '-NoProfile -ExecutionPolicy Bypass -File "' + Betik + '" ' + Parametreler,
    '', Pencere, ewWaitUntilTerminated, Result) then
    Result := -1;
end;

// Kurulumdan önce Docker'ın kurulu ve açık olduğuna bakar. Docker olmadan veritabanı çalışmaz.
function InitializeSetup: Boolean;
var
  Kod, Hata: Integer;
begin
  Result := False;
  ExtractTemporaryFile('Veritabani.ps1');
  repeat
    Kod := BetikCalistir(ExpandConstant('{tmp}\Veritabani.ps1'), '-Islem Kontrol', SW_HIDE);
    if Kod = 0 then
    begin
      Result := True;
      Exit;
    end;

    if Kod = 1 then
    begin
      if SuppressibleMsgBox('Portföy Takip için Docker Desktop gerekli, bu bilgisayarda bulunamadı.' + #13#10#13#10 +
        'İndirme sayfası açılsın mı? Docker Desktop''ı kurup açtıktan sonra bu kurulumu yeniden başlat.',
        mbError, MB_YESNO, IDNO) = IDYES then
        ShellExec('open', 'https://www.docker.com/products/docker-desktop/', '', '', SW_SHOWNORMAL, ewNoWait, Hata);
      Exit;
    end;
  until SuppressibleMsgBox('Docker Desktop kapalı ya da henüz hazır değil.' + #13#10#13#10 +
    'Docker Desktop''ı aç, hazır olunca Yeniden Dene''ye bas.', mbError, MB_RETRYCANCEL, IDCANCEL) <> IDRETRY;
end;

// Gemini anahtarının yazıldığı sayfayı ekler.
procedure InitializeWizard;
begin
  AnahtarSayfasi := CreateInputQueryPage(wpSelectDir, 'Yapay zeka anahtarı', 'Bu adım isteğe bağlıdır.',
    'Yazıyla işlem ekleme ve portföy yorumu için Google Gemini API anahtarı gerekir. ' +
    'Ücretsiz anahtar aistudio.google.com adresinden alınır. Boş bırakırsan diğer özellikler çalışır.' + #13#10#13#10 +
    'Anahtar yalnızca bu bilgisayarda, programın klasöründeki .env dosyasında saklanır.');
  AnahtarSayfasi.Add('Gemini API anahtarı:', True);
end;

// Program daha önce kurulduysa ayarlar korunur, anahtar yeniden sorulmaz.
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = AnahtarSayfasi.ID) and FileExists(ExpandConstant('{app}\.env'));
end;

// Dosyalar kopyalandıktan sonra ayarları yazar ve veritabanını başlatır.
procedure CurStepChanged(CurStep: TSetupStep);
var
  Anahtar: String;
  Kod: Integer;
begin
  if CurStep <> ssPostInstall then
    Exit;

  Anahtar := ExpandConstant('{tmp}\anahtar.txt');
  SaveStringToFile(Anahtar, AnsiString(AnahtarSayfasi.Values[0]), False);
  WizardForm.StatusLabel.Caption := 'Veritabanı hazırlanıyor...';
  Kod := BetikCalistir(ExpandConstant('{app}\Veritabani.ps1'),
    '-Islem Kur -Klasor "' + ExpandConstant('{app}') + '" -AnahtarDosyasi "' + Anahtar + '"', SW_SHOWNORMAL);
  DeleteFile(Anahtar);

  Hazir := Kod = 0;
  if Kod = 3 then
    SuppressibleMsgBox('Docker''da Portföy Takip''e ait eski bir veritabanı var ve parolası bilinmiyor. Verilerin silinmedi.' + #13#10#13#10 +
      'Eski .env dosyanı şu klasöre kopyalayıp kurulumu yeniden çalıştır:' + #13#10 + ExpandConstant('{app}'), mbError, MB_OK, IDOK)
  else if Kod <> 0 then
    SuppressibleMsgBox('Program kuruldu ama veritabanı başlatılamadı.' + #13#10#13#10 +
      'İnternet bağlantını ve Docker Desktop''ı kontrol edip kurulumu yeniden çalıştır.', mbError, MB_OK, IDOK);
end;
