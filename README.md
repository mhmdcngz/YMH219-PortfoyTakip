<img src="Kaynaklar/Portfoy-Takip.svg" alt="Portföy Takip logosu" width="96">

# YMH219-PortfoyTakip

Hisse, altın, döviz ve kripto yatırımlarını tek yerden izlemek için Windows Forms ve DevExpress ile geliştirilen **portföy takip uygulaması**. Alış ve satışlar girilir; ortalama maliyet, güncel değer ve kâr/zarar canlı fiyatlarla hesaplanır.

Fırat Üniversitesi, Nesne Tabanlı Programlama (YMH 219) dersi, dönem projesi.

## Özellikler

- **Portföyler:** Birden fazla portföy açılabilir, her birinin işlemleri ve özeti ayrıdır.
- **İşlemler:** Alış ve satış eklenir, düzenlenir, silinir. Elde olandan fazlası satılamaz.
- **Arama ve gruplama:** İşlemler aranır, sütunlara göre süzülür; türe, varlığa veya aya göre gruplanır. Alış ve satış toplamları altta görünür.
- **Kâr/zarar:** Ortalama maliyet yöntemi kullanılır. Eldekilerin kârı ile satışlardan gerçekleşen kâr ayrı gösterilir. İşlem ücretleri hesaba katılmaz.
- **Canlı fiyatlar:** Fiyatlar dakikada bir güncellenir. Altın dışındaki varlıklarda, seçilen günün fiyatı da önerilir.
- **Hedef dağılım:** Her tür için hedef pay konur, hedeften sapma puan olarak görünür.
- **Yapay zeka:** "Dün 10 gram altın aldım" gibi bir cümleden işlem çıkarır, portföyü sade Türkçeyle yorumlar.
- **Rapor:** Portföy raporu önizlenir, yazdırılır veya PDF olarak kaydedilir.
- **Excel:** Tabloda görünen işlemler `.xlsx` dosyasına aktarılır.
- **Tema:** Açık ve koyu tema vardır, seçim hatırlanır.

## Ekran görüntüleri

Görüntülerdeki portföy örnektir.

![Portföyüm sayfası: toplamlar, varlıklar ve hedefle karşılaştırılan dağılım](Kaynaklar/EkranGoruntuleri/portfoyum.png)

| İşlemler | Rapor |
| --- | --- |
| ![İşlemler sayfası: alış ve satışların listesi](Kaynaklar/EkranGoruntuleri/islemler.png) | ![Rapor sayfası: yazdırılabilir raporun önizlemesi](Kaynaklar/EkranGoruntuleri/rapor.png) |

![İşlemler sayfası: varlık türüne göre gruplanmış işlemler](Kaynaklar/EkranGoruntuleri/islemler-gruplu.png)

| Yapay zeka | Koyu tema |
| --- | --- |
| ![Yapay zeka sayfası: cümleyle işlem ekleme ve portföy yorumu](Kaynaklar/EkranGoruntuleri/yapay-zeka.png) | ![Portföyüm sayfasının koyu teması](Kaynaklar/EkranGoruntuleri/koyu-tema.png) |

| İşlem ekleme | Hedef dağılım |
| --- | --- |
| ![İşlem penceresi: varlık, miktar, fiyat ve tarih](Kaynaklar/EkranGoruntuleri/islem-penceresi.png) | ![Hedef penceresi: türlerin hedef yüzdeleri](Kaynaklar/EkranGoruntuleri/hedef-penceresi.png) |

## Kullanılan teknolojiler

| Alan | Teknoloji |
| --- | --- |
| Dil ve arayüz | C#, .NET 10, Windows Forms, DevExpress 26.1 |
| Veritabanı | SQL Server 2025 (Docker), Entity Framework Core 10 |
| Yapay zeka | Google Gemini |
| Test | xUnit |

Kullanılan DevExpress bileşenleri:

| Bileşen | Kullanıldığı yer |
| --- | --- |
| GridControl | Varlık ve işlem tabloları |
| AccordionControl | Sol menü |
| ChartControl | Dağılım grafiği |
| XtraReport, DocumentViewer | Portföy raporu ve önizlemesi |
| SearchControl | İşlemlerde arama |
| ComboBoxEdit, SpinEdit, DateEdit, RadioGroup, MemoEdit | Giriş kutuları |

Fiyat kaynakları:

| Varlık | Kaynak |
| --- | --- |
| Hisse (Borsa İstanbul) | Yahoo Finance (resmi olmayan servis) |
| Altın | Truncgil Finans |
| Döviz | Truncgil Finans, çalışmazsa TCMB |
| Kripto | Binance TL pariteleri |

## Kurulum dosyasıyla kurulum

Yalnızca programı kullanmak isteyenler içindir, kod veya DevExpress gerekmez.

1. [Docker Desktop](https://www.docker.com/products/docker-desktop/)'ı kurup aç.
2. [Releases](https://github.com/mhmdcngz/YMH219-PortfoyTakip/releases) sayfasından `PortfoyTakip-Kurulum-1.1.1.exe` dosyasını indirip çalıştır.
3. Adımları izle. Gemini anahtarı isteğe bağlıdır.

Kurulum programı veritabanı parolasını kendisi üretir ve SQL Server'ı Docker'da başlatır. İlk kurulumda SQL Server indirildiği için birkaç dakika sürebilir. Dosya dijital olarak imzalı değildir, Windows uyarı gösterirse "Ek bilgi" ve "Yine de çalıştır" seçilir.

Program kaldırılınca portföyler ve `.env` dosyası silinmez, yeniden kurulunca kullanılır.

## Kaynak koddan çalıştırma

### Gerekenler

- Windows
- [.NET 10 SDK](https://dotnet.microsoft.com/download) veya daha yenisi
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [DevExpress](https://www.devexpress.com/) WinForms 26.1 (lisanslı veya deneme sürümü)
- Yapay zeka özellikleri için [Gemini API anahtarı](https://aistudio.google.com). Anahtar olmadan diğer özellikler çalışır.

### Adımlar

Komutlar PowerShell içindir.

1. Projeyi indir:

   ```powershell
   git clone https://github.com/mhmdcngz/YMH219-PortfoyTakip.git
   cd YMH219-PortfoyTakip
   ```

2. Ayar dosyasını oluştur:

   ```powershell
   Copy-Item .env.example .env
   ```

   `.env` dosyasını açıp değerleri yaz:

   | Ad | Açıklama |
   | --- | --- |
   | `SA_PAROLA` | Veritabanı parolası. En az 8 karakter olmalı; büyük harf, küçük harf ve rakam içermeli. `$` işareti kullanma, Docker onu farklı yorumlar. |
   | `GEMINI_API_KEY` | Gemini anahtarı. Yapay zeka kullanılmayacaksa boş kalabilir. |
   | `VERITABANI_PORTU` | Veritabanının portu. 1433 doluysa başka bir port yazılır. |

   Bu dosya gizli bilgi içerir ve Git'e eklenmez.

3. Docker Desktop açıkken veritabanını başlat:

   ```powershell
   docker compose up -d
   ```

   İlk seferde SQL Server indirilir. Sonraki açılışlarda veritabanı Docker Desktop ile birlikte kendiliğinden başlar.

4. Uygulamayı çalıştır:

   ```powershell
   dotnet run --project PortfoyTakip.csproj
   ```

   Tablolar ilk açılışta kendiliğinden oluşur. Visual Studio kullanıyorsan `PortfoyTakip.slnx` dosyasını açıp projeyi başlatman yeterli.

### Sık karşılaşılan sorunlar

- **"Veritabanına bağlanılamadı" yazıyor:** Docker Desktop'ın açık olduğunu ve `docker compose ps` çıktısında `portfoytakip-sql` konteynerinin çalıştığını kontrol et. SQL Server yeni başladıysa biraz bekleyip "Fiyatları Güncelle" düğmesine bas.
- **`.env` değişti ama etkisi yok:** Dosya derleme sırasında programın yanına kopyalanır, projeyi yeniden derle.
- **`SA_PAROLA` değişince bağlanılamıyor:** Parola, veritabanı ilk oluşturulurken belirlenir. Dosyada sonradan değiştirmek veritabanındaki parolayı değiştirmez.
- **DevExpress paketleri bulunamıyor:** DevExpress 26.1'in kurulu ve paket kaynağının `dotnet nuget list source` çıktısında olduğunu kontrol et.

## Testler

```powershell
dotnet test Testler/PortfoyTakip.Testler.csproj
```

Testler ortalama maliyet ve kâr/zarar hesabını, satış kurallarını, miktar kurallarını, hedef dağılımı, raporu, fiyat güncelleme sırasını, işlem penceresini ve yapay zeka cevaplarının denetimini kapsar. İnternet gerektirmez.

Veritabanı testleri normalde atlanır. Çalıştırmak için `PORTFOY_TEST_SUNUCUSU` ortam değişkenine bir SQL Server bağlantı yazısı verilir. Her test kendi geçici veritabanını oluşturup siler, programın `PortfoyTakip` veritabanına dokunmaz.

## Kurulum dosyasını hazırlama

[Inno Setup 6](https://jrsoftware.org/isinfo.php) gerekir. Önce program paketlenir, sonra kurulum dosyası derlenir:

```powershell
dotnet publish PortfoyTakip.csproj -c Release -r win-x64 --self-contained true -p:SatelliteResourceLanguages=tr -o bin/Yayin
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" Kurulum\PortfoyTakip.iss
```

Sonuç `bin/Kurulum` klasöründe oluşur. `.env` dosyası pakete girmez.

## Proje yapısı

| Klasör | İçerik |
| --- | --- |
| `Arayuz` | Pencereler, sayfalar ve tema |
| `Varliklar` | Hisse, altın, döviz ve kripto sınıfları |
| `Portfoyler` | Portföy, işlem, ortalama maliyet ve kâr/zarar hesabı |
| `Fiyatlar` | İnternetten fiyat alan servisler |
| `YapayZeka` | Gemini bağlantısı ve portföy yorumu |
| `Raporlar` | Yazdırılabilir portföy raporu |
| `Veri` | Veritabanı bağlantısı, kayıt işlemleri ve migration dosyaları |
| `Testler` | Birim testler |
| `Kurulum` | Kurulum programı ve veritabanını hazırlayan betik |
| `Belgeler` | Proje raporu ve diyagramlar |

Derste işlenen konuların projedeki bazı karşılıkları:

- **Soyut sınıf ve kalıtım:** `Varlik` sınıfından `Hisse`, `Altin`, `Doviz` ve `Kripto` türer. Fiyat servislerinin ortak kısmı `WebFiyatServisi` sınıfındadır.
- **Arayüz (interface):** Fiyat kaynakları `IFiyatServisi`, yapay zeka `IYapayZekaServisi` arayüzüne uyar. Kaynak değişirse yeni bir sınıf yazmak yeterlidir.
- **Çok biçimlilik:** Her varlık türü kendi birimini ve ondalık basamak kuralını belirler.
- **Kapsülleme:** `Portfoy` içindeki işlemler dışarıdan yalnızca okunur, değişiklikler kuralları kontrol eden metotlarla yapılır.

## Gizlilik ve uyarı

- Portföyler bu bilgisayardaki veritabanında saklanır.
- Yapay zeka kullanıldığında yazılan cümle veya portföyün tutarları, dağılımı ve varlıkları Google Gemini'ye gönderilir. Portföyün adı gönderilmez.
- Yapay zeka kendi başına işlem kaydedemez, bulduğu her işlemi kullanıcı onaylar.
- Fiyatlar gecikmeli veya hatalı olabilir. Uygulamadaki hiçbir bilgi **yatırım tavsiyesi değildir**.
