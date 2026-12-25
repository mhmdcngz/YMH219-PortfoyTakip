using DevExpress.Export;
using DevExpress.Export.Xl;
using DevExpress.Utils;
using DevExpress.XtraPrinting;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Arayuz;

// Portföydeki bütün alış ve satışları gösteren tablo.
public class IslemTablosu : TemelTablo<Islem>
{
    // Varlık adının bağlandığı alan.
    private const string AdAlani = "Varlik.Ad";

    // Bir işleme çift tıklandığında haber verir.
    public event Action? IslemAcildi;

    // Seçili işlem değiştiğinde haber verir.
    public event Action? SecimDegisti;

    // Tabloyu sütunlarıyla oluşturur.
    public IslemTablosu() : base(satirSecilir: true)
    {
        SutunEkle(nameof(Islem.Tarih), "Tarih", 100);
        SutunEkle(AdAlani, "Varlık", 230);
        SutunEkle(nameof(Islem.Tur), "İşlem", 90);
        SutunEkle(nameof(Islem.Miktar), "Miktar", 120);
        SutunEkle(nameof(Islem.BirimFiyat), "Birim fiyat", 130);
        SutunEkle(nameof(Islem.Tutar), "Tutar", 130);

        // Hücreleri kendimiz çizdiğimiz için bu biçimler yalnızca Excel dosyasında kullanılır.
        BicimVer(nameof(Islem.Tarih), FormatType.DateTime, "dd.MM.yyyy");
        BicimVer(nameof(Islem.Miktar), FormatType.Numeric, "#,##0.########");
        BicimVer(nameof(Islem.BirimFiyat), FormatType.Numeric, "#,##0.00######");
        BicimVer(nameof(Islem.Tutar), FormatType.Numeric, "#,##0.00");

        Gorunum.FocusedRowChanged += (_, _) => SecimDegisti?.Invoke();
        Gorunum.RowCellClick += (_, e) =>
        {
            if (e.Clicks == 2)
                IslemAcildi?.Invoke();
        };
    }

    // Tabloda seçili olan işlem. Tablo boşsa null döner.
    public Islem? SeciliIslem() => Gorunum.GetFocusedRow() as Islem;

    // Tablodaki işlemleri Excel dosyası olarak kaydeder.
    public void ExceleAktar(string dosyaYolu)
    {
        var ayarlar = new XlsxExportOptionsEx
        {
            SheetName = "İşlemler",
            ExportType = ExportType.DataAware,

            // Seçim listeleri kapatılmazsa dosyaya ikinci bir sayfa eklenir.
            AllowLookupValues = DefaultBoolean.False
        };

        // Alış ve satış kodda Türkçe harfsiz yazılır, dosyada doğru yazılışıyla görünür.
        ayarlar.CustomizeCell += e =>
        {
            if (e.AreaType != SheetAreaType.DataArea || e.ColumnFieldName != nameof(Islem.Tur))
                return;

            e.Value = e.Value?.ToString() == nameof(IslemTuru.Alis) ? "Alış" : "Satış";
            e.Handled = true;
        };
        Gorunum.ExportToXlsx(dosyaYolu, ayarlar);
    }

    // Bir sütunun dosyadaki sayı veya tarih biçimini belirler.
    private void BicimVer(string alan, FormatType tur, string bicim)
    {
        Gorunum.Columns[alan].DisplayFormat.FormatType = tur;
        Gorunum.Columns[alan].DisplayFormat.FormatString = bicim;
    }

    // Tarih, varlık ve işlem türü sola yaslıdır.
    protected override bool SolaYasli(string alan) => alan is nameof(Islem.Tarih) or AdAlani or nameof(Islem.Tur);

    // Hücreyi sütununa göre çizer.
    protected override void HucreCiz(Graphics cizim, string alan, Rectangle hucre, Islem islem)
    {
        switch (alan)
        {
            case nameof(Islem.Tarih):
                TextRenderer.DrawText(cizim, $"{islem.Tarih:dd.MM.yyyy}", Normal, IcAlan(hucre), Tema.Secili.Yazi, Sola);
                break;
            case AdAlani:
                VarlikCiz(cizim, hucre, islem.Varlik);
                break;
            case nameof(Islem.Tur):
                TurCiz(cizim, hucre, islem.Tur);
                break;
            case nameof(Islem.Miktar):
                SayiCiz(cizim, hucre, Bicim.Miktar(islem.Miktar, islem.Varlik.Birim), Normal);
                break;
            case nameof(Islem.BirimFiyat):
                SayiCiz(cizim, hucre, Bicim.Fiyat(islem.BirimFiyat), Normal);
                break;
            case nameof(Islem.Tutar):
                SayiCiz(cizim, hucre, $"{islem.Tutar:N2}", Kalin);
                break;
        }
    }

    // Alışı mavi, satışı gri etiketle gösterir. Kâr ve zararla karışmasın diye yeşil ve kırmızı kullanılmaz.
    private void TurCiz(Graphics cizim, Rectangle hucre, IslemTuru tur)
    {
        string metin = tur == IslemTuru.Alis ? "Alış" : "Satış";
        int yukseklik = LogicalToDeviceUnits(24);
        var etiket = new Rectangle(IcAlan(hucre).X, hucre.Y + (hucre.Height - yukseklik) / 2,
            EtiketGenisligi(metin) + LogicalToDeviceUnits(8), yukseklik);

        EtiketCiz(cizim, etiket, metin, tur == IslemTuru.Alis ? Color.White : Tema.Secili.Yazi,
            tur == IslemTuru.Alis ? Tema.Vurgu : Tema.Secili.Cizgi);
    }
}
