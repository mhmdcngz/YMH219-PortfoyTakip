using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Portfoyler;

// Portföydeki tek bir varlığın durumu: eldeki miktar, maliyet ve kâr/zarar.
// Veritabanında saklanmaz, her seferinde işlemlerden hesaplanır.
public class Pozisyon
{
    // Varlığın işlemlerini tarih sırasıyla işleyerek durumu hesaplar.
    public Pozisyon(Varlik varlik, IEnumerable<Islem> islemler)
    {
        Varlik = varlik;

        // Aynı gün yapılanlar girildikleri sırayla işlenir. Sırası bilinmeyen eski kayıtlarda önce alış işlenir.
        foreach (Islem islem in islemler.OrderBy(i => i.Tarih).ThenBy(i => i.Sira).ThenBy(i => i.Tur))
        {
            if (islem.Tur == IslemTuru.Alis)
                AlisIsle(islem);
            else
                SatisIsle(islem);
        }
    }

    // Durumu hesaplanan varlık.
    public Varlik Varlik { get; }

    // Eldeki miktar: alışlar eksi satışlar.
    public decimal Miktar { get; private set; }

    // Eldeki bir birimin ortalama alış fiyatı. İşlem ücretleri dahil değildir.
    public decimal OrtalamaMaliyet { get; private set; }

    // Satışlardan kesinleşen kâr. Zarar varsa eksi olur.
    public decimal GerceklesenKar { get; private set; }

    // Eldeki miktarın toplam maliyeti.
    public decimal ToplamMaliyet => Miktar * OrtalamaMaliyet;

    // Eldeki miktarın son fiyata göre değeri. Fiyat yoksa null olur.
    public decimal? GuncelDeger => Miktar == 0 ? 0 : Varlik.DegerHesapla(Miktar);

    // Eldekiler şimdi satılsa oluşacak kâr. Zarar varsa eksi olur.
    public decimal? GuncelKar => GuncelDeger - ToplamMaliyet;

    // Güncel kârın maliyete göre yüzdesi. Elde varlık yoksa null olur.
    public decimal? GuncelKarYuzdesi => ToplamMaliyet == 0 ? null : GuncelKar / ToplamMaliyet * 100;

    // Alış, eldeki miktarı artırır ve ortalama maliyeti değiştirir.
    private void AlisIsle(Islem alis)
    {
        decimal yeniMiktar = Miktar + alis.Miktar;
        OrtalamaMaliyet = (ToplamMaliyet + alis.Tutar) / yeniMiktar;
        Miktar = yeniMiktar;
    }

    // Satış, eldeki miktarı azaltır ve kârı kesinleştirir. Ortalama maliyet değişmez.
    private void SatisIsle(Islem satis)
    {
        if (satis.Miktar > Miktar)
            throw new InvalidOperationException(
                $"{satis.Tarih:dd.MM.yyyy} tarihinde elde {Miktar:0.########} {Varlik.Birim} {Varlik.Ad} var, " +
                $"{satis.Miktar:0.########} {Varlik.Birim} satılamaz.");

        GerceklesenKar += (satis.BirimFiyat - OrtalamaMaliyet) * satis.Miktar;
        Miktar -= satis.Miktar;

        // Hepsi satıldıysa ortalama maliyet sıfırlanır.
        if (Miktar == 0)
            OrtalamaMaliyet = 0;
    }
}
