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

        // Elde olan ve hedefi olan türler. Hedefi olup elde olmayan tür de %0 olarak görünür.
        HedefVar = portfoy.Hedefler.Count > 0;
        Dagilim = fiyatlilar.Select(p => p.Varlik.Tur)
            .Union(portfoy.Hedefler.Select(h => h.VarlikTuru))
            .Select(tur => DurumHesapla(tur, fiyatlilar, portfoy))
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

    // Portföyde hedef dağılım belirlenmiş mi?
    public bool HedefVar { get; }

    // Türlerin değeri, payı ve hedefi, büyükten küçüğe.
    public IReadOnlyList<TurDurumu> Dagilim { get; }

    // Bir türün değerini, payını ve hedefini hesaplar.
    private TurDurumu DurumHesapla(string tur, List<Pozisyon> fiyatlilar, Portfoy portfoy)
    {
        decimal deger = fiyatlilar.Where(p => p.Varlik.Tur == tur).Sum(p => p.GuncelDeger!.Value);
        decimal pay = ToplamDeger == 0 ? 0 : deger / ToplamDeger * 100;

        // Hedef kullanılıyorsa hedefi yazılmayan türün hedefi sıfırdır.
        decimal? hedef = HedefVar ? portfoy.Hedefler.FirstOrDefault(h => h.VarlikTuru == tur)?.Yuzde ?? 0 : null;
        return new TurDurumu(tur, deger, pay, hedef);
    }
}
