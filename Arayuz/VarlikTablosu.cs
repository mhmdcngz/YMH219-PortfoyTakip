using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Arayuz;

// Eldeki varlıkları miktar, maliyet ve kârlarıyla gösteren tablo.
// Her satırda o varlığı almak ve satmak için iki düğme bulunur.
public class VarlikTablosu : TemelTablo<Pozisyon>
{
    // Varlığın içindeki alanlara bağlanan sütunlar.
    private const string AdAlani = "Varlik.Ad", FiyatAlani = "Varlik.SonFiyat", DugmeAlani = "Dugmeler";

    // Farenin üstünde olduğu ve basılı tuttuğu düğme. Hiçbiri değilse null olur.
    private Dugme? _uzerindeki;
    private Dugme? _basili;

    // Bir satırdaki Al veya Sat düğmesine basıldığında haber verir.
    public event Action<Varlik, IslemTuru>? IslemIstendi;

    // Bir düğme, varlığı ve yaptığı işlemle tanınır.
    private record Dugme(Varlik Varlik, IslemTuru Tur);

    // Tabloyu sütunlarıyla oluşturur.
    public VarlikTablosu() : base(satirSecilir: false)
    {
        SutunEkle(AdAlani, "Varlık", 176);
        SutunEkle(nameof(Pozisyon.Miktar), "Miktar", 89);
        SutunEkle(nameof(Pozisyon.OrtalamaMaliyet), "Ort. maliyet", 101);
        SutunEkle(FiyatAlani, "Son fiyat", 101);
        SutunEkle(nameof(Pozisyon.GuncelDeger), "Değer", 82);
        SutunEkle(nameof(Pozisyon.GuncelKar), "Kâr/Zarar", 92);

        // Düğme sütunu bir alana bağlı değildir, sıralanamaz ve genişliği değişmez.
        GridColumn dugmeler = SutunEkle(DugmeAlani, "", 88);
        dugmeler.OptionsColumn.AllowSort = DefaultBoolean.False;
        dugmeler.OptionsColumn.FixedWidth = true;

        Gorunum.MouseMove += (_, e) => UzerindekiniDegistir(DugmeBul(e.Location));
        Gorunum.MouseDown += (_, e) => _basili = e.Button == MouseButtons.Left ? DugmeBul(e.Location) : null;
        Gorunum.MouseUp += (_, e) => DugmeBirakildi(e.Location);
        MouseLeave += (_, _) => UzerindekiniDegistir(null);
    }

    // Yalnızca varlık adı sola yaslıdır.
    protected override bool SolaYasli(string alan) => alan == AdAlani;

    // Hücreyi sütununa göre çizer.
    protected override void HucreCiz(Graphics cizim, string alan, Rectangle hucre, Pozisyon pozisyon)
    {
        switch (alan)
        {
            case AdAlani:
                VarlikCiz(cizim, hucre, pozisyon.Varlik);
                break;
            case nameof(Pozisyon.Miktar):
                SayiCiz(cizim, hucre, Bicim.Miktar(pozisyon.Miktar, pozisyon.Varlik.Birim), Normal);
                break;
            case nameof(Pozisyon.OrtalamaMaliyet):
                SayiCiz(cizim, hucre, Bicim.Fiyat(pozisyon.OrtalamaMaliyet), Normal);
                break;
            case FiyatAlani:
                SayiCiz(cizim, hucre, pozisyon.Varlik.SonFiyat is decimal fiyat ? Bicim.Fiyat(fiyat) : "-", Normal);
                break;
            case nameof(Pozisyon.GuncelDeger):
                SayiCiz(cizim, hucre, pozisyon.GuncelDeger is decimal deger ? $"{deger:N2}" : "-", Kalin);
                break;
            case nameof(Pozisyon.GuncelKar):
                KarCiz(cizim, hucre, pozisyon);
                break;
            case DugmeAlani:
                DugmeCiz(cizim, hucre, pozisyon.Varlik, IslemTuru.Alis, "Al");
                DugmeCiz(cizim, hucre, pozisyon.Varlik, IslemTuru.Satis, "Sat");
                break;
        }
    }

    // Düğmenin hücre içindeki yeri. Hem çizerken hem fareyi kontrol ederken kullanılır.
    private Rectangle DugmeYeri(Rectangle hucre, IslemTuru tur)
    {
        int genislik = LogicalToDeviceUnits(38);
        int yukseklik = LogicalToDeviceUnits(30);
        int bosluk = LogicalToDeviceUnits(5);
        int sol = hucre.Right - LogicalToDeviceUnits(4) - 2 * genislik - bosluk;
        if (tur == IslemTuru.Satis)
            sol += genislik + bosluk;

        return new Rectangle(sol, hucre.Y + (hucre.Height - yukseklik) / 2, genislik, yukseklik);
    }

    // Düğmeyi çizer. Kâr ve zarar renkleriyle karışmasın diye yeşil ve kırmızı kullanılmaz, fare gelince mavi olur.
    private void DugmeCiz(Graphics cizim, Rectangle hucre, Varlik varlik, IslemTuru tur, string metin)
    {
        bool uzerinde = _uzerindeki == new Dugme(varlik, tur);
        Rectangle yer = DugmeYeri(hucre, tur);
        using GraphicsPath yol = Kart.YuvarlakKutu(yer, LogicalToDeviceUnits(7));
        using var zemin = new SolidBrush(uzerinde ? Tema.Vurgu : Tema.Secili.Zemin);
        using var kenar = new Pen(uzerinde ? Tema.Vurgu : Tema.Secili.Cizgi);
        cizim.FillPath(zemin, yol);
        cizim.DrawPath(kenar, yol);
        TextRenderer.DrawText(cizim, metin, EtiketFontu, yer, uzerinde ? Color.White : Tema.Secili.Yazi, Ortaya);
    }

    // Verilen noktadaki düğmeyi bulur. Orada düğme yoksa null döner.
    private Dugme? DugmeBul(Point nokta)
    {
        GridHitInfo yer = Gorunum.CalcHitInfo(nokta);
        if (!yer.InRowCell || yer.Column.FieldName != DugmeAlani
            || Gorunum.GetRow(yer.RowHandle) is not Pozisyon pozisyon
            || (Gorunum.GetViewInfo() as GridViewInfo)?.GetGridCellInfo(yer.RowHandle, yer.Column) is not GridCellInfo hucre)
            return null;

        foreach (IslemTuru tur in new[] { IslemTuru.Alis, IslemTuru.Satis })
        {
            if (DugmeYeri(hucre.Bounds, tur).Contains(nokta))
                return new Dugme(pozisyon.Varlik, tur);
        }

        return null;
    }

    // Fare başka bir düğmeye geçtiyse renkleri ve imleci yeniler.
    private void UzerindekiniDegistir(Dugme? yeni)
    {
        if (_uzerindeki == yeni)
            return;

        _uzerindeki = yeni;
        Cursor = yeni is null ? Cursors.Default : Cursors.Hand;
        Gorunum.Invalidate();
    }

    // Fare basıldığı düğmenin üstünde bırakıldıysa işlem istenir. Başka yere kaydırmak vazgeçmektir.
    private void DugmeBirakildi(Point nokta)
    {
        Dugme? basili = _basili;
        _basili = null;
        if (basili is null || basili != DugmeBul(nokta))
            return;

        // Tablo kendi fare olayını bitirsin diye pencere hemen sonra açılır.
        UzerindekiniDegistir(null);
        BeginInvoke(() => IslemIstendi?.Invoke(basili.Varlik, basili.Tur));
    }

    // Kâr veya zararı, altında yüzdesinin yazdığı renkli etiketle çizer.
    private void KarCiz(Graphics cizim, Rectangle hucre, Pozisyon pozisyon)
    {
        if (pozisyon.GuncelKar is not decimal kar || pozisyon.GuncelKarYuzdesi is not decimal yuzde)
        {
            SayiCiz(cizim, hucre, "-", Normal);
            return;
        }

        Rectangle alan = IcAlan(hucre);
        int orta = alan.Y + alan.Height / 2;
        int satir = LogicalToDeviceUnits(22);
        Color renk = Tema.Secili.KarRengi(kar);
        TextRenderer.DrawText(cizim, Bicim.Isaretli(kar), Kalin,
            new Rectangle(alan.X, orta - satir - 1, alan.Width, satir), renk, Saga);

        string metin = Bicim.Yuzde(yuzde);
        int genislik = EtiketGenisligi(metin);
        EtiketCiz(cizim, new Rectangle(alan.Right - genislik, orta + 1, genislik, satir), metin, renk,
            kar < 0 ? Tema.Secili.ZararZemini : Tema.Secili.KarZemini);
    }
}
