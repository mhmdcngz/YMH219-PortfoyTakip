namespace PortfoyTakip.Portfoyler;

// Bir portföyün ana ekranda gösterilen toplamları.
public class PortfoyOzeti
{
    // Toplamları portföydeki pozisyonlardan hesaplar.
    public PortfoyOzeti(Portfoy portfoy)
    {
        List<Pozisyon> hepsi = portfoy.PozisyonlariHesapla();

        // Tamamı satılmış varlıklar listede gösterilmez ama kârları toplama girer.
        GerceklesenKar = hepsi.Sum(p => p.GerceklesenKar);
        Eldekiler = hepsi.Where(p => p.Miktar > 0)
            .OrderByDescending(p => p.GuncelDeger ?? 0)
            .ToList();

        // Fiyatı bilinmeyen varlıklar toplamı yanıltmasın diye hesaba katılmaz.
        List<Pozisyon> fiyatlilar = Eldekiler.Where(p => p.GuncelDeger is not null).ToList();
        ToplamDeger = fiyatlilar.Sum(p => p.GuncelDeger!.Value);
        ToplamMaliyet = fiyatlilar.Sum(p => p.ToplamMaliyet);
        FiyatsizSayisi = Eldekiler.Count - fiyatlilar.Count;

        // Her türün toplam değeri, büyükten küçüğe.
        Dagilim = fiyatlilar.GroupBy(p => p.Varlik.Tur)
            .Select(grup => (Tur: grup.Key, Deger: grup.Sum(p => p.GuncelDeger!.Value)))
            .OrderByDescending(d => d.Deger)
            .ToList();
    }

    // Elde bulunan varlıklar, değeri en yüksek olan en üstte.
    public IReadOnlyList<Pozisyon> Eldekiler { get; }

    // Eldekilerin güncel TL değeri.
    public decimal ToplamDeger { get; }

    // Eldekilerin toplam maliyeti.
    public decimal ToplamMaliyet { get; }

    // Eldekiler şimdi satılsa oluşacak kâr veya zarar.
    public decimal EldekilerinKari => ToplamDeger - ToplamMaliyet;

    // Eldekilerin kârının maliyete göre yüzdesi. Maliyet yoksa null olur.
    public decimal? KarYuzdesi => ToplamMaliyet == 0 ? null : EldekilerinKari / ToplamMaliyet * 100;

    // Yapılan satışlardan kesinleşen kâr veya zarar.
    public decimal GerceklesenKar { get; }

    // Fiyatı henüz bilinmeyen varlık sayısı.
    public int FiyatsizSayisi { get; }

    // Türlerin toplam değerleri, grafik için kullanılır.
    public IReadOnlyList<(string Tur, decimal Deger)> Dagilim { get; }
}
