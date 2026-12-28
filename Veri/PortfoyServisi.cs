using Microsoft.EntityFrameworkCore;
using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Veri;

// Ekranların veritabanı ve fiyat işlemlerini yaptığı sınıf.
public sealed class PortfoyServisi : IDisposable
{
    // Program açık olduğu sürece kullanılan veritabanı bağlantısı.
    private readonly PortfoyContext _context;

    // Fiyatları internetten alan sınıf.
    private readonly FiyatGuncelleyici _guncelleyici;

    // Programda kullanılan veritabanı ve fiyat kaynaklarıyla çalışır.
    public PortfoyServisi() : this(new PortfoyContext(), FiyatGuncelleyici.Varsayilan()) { }

    // Veritabanı ve fiyat kaynakları dışarıdan verilir, testlerde sahteleri kullanılır.
    public PortfoyServisi(PortfoyContext context, FiyatGuncelleyici guncelleyici)
    {
        _context = context;
        _guncelleyici = guncelleyici;
    }

    // Bellekteki veriler veritabanıyla aynı mı? Yüklenmediyse veya bir kayıt yarım kaldıysa false olur.
    public bool Yuklendi { get; private set; }

    // Yüklenmiş portföyler, ada göre sıralı.
    public List<Portfoy> Portfoyler { get; private set; } = [];

    // Tablolar yoksa oluşturur, sonra varlıkları ve portföyleri işlemleriyle birlikte yükler.
    public async Task YukleAsync()
    {
        BellektekileriUnut();
        await _context.Database.MigrateAsync();
        await _context.Varliklar.LoadAsync();
        Portfoyler = await _context.Portfoyler
            .Include(p => p.Islemler).ThenInclude(i => i.Varlik)
            .Include(p => p.Hedefler)
            .OrderBy(p => p.Ad)

            // İşlemler ve hedefler ayrı sorgularla gelir, yoksa her işlem her hedef için tekrarlanırdı.
            .AsSplitQuery()
            .ToListAsync();
        Yuklendi = true;
    }

    // Bellekteki kayıtları ve kaydedilmemiş değişiklikleri unutur. Sonraki işten önce YukleAsync çağrılmalıdır.
    public void BellektekileriUnut()
    {
        _context.ChangeTracker.Clear();
        Yuklendi = false;
    }

    // Değişiklikleri kaydeder. Kaydedilemeyen değişiklik unutulur ki sonraki kayıtlara karışmasın.
    private async Task KaydetAsync()
    {
        if (!Yuklendi)
            throw new InvalidOperationException("Veriler yeniden yüklenmeden kayıt yapılamaz.");

        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            BellektekileriUnut();
            throw;
        }
    }

    // Yeni portföyü kaydeder. Aynı ad varsa kaydetmez.
    public async Task<Portfoy> PortfoyEkleAsync(string ad)
    {
        var portfoy = new Portfoy(ad);
        if (await _context.Portfoyler.AnyAsync(p => p.Ad == portfoy.Ad))
            throw new InvalidOperationException($"\"{portfoy.Ad}\" adında bir portföy zaten var.");

        _context.Portfoyler.Add(portfoy);
        await KaydetAsync();

        Portfoyler = Portfoyler.Append(portfoy).OrderBy(p => p.Ad).ToList();
        return portfoy;
    }

    // Portföyü ve içindeki bütün işlemleri siler.
    public async Task PortfoySilAsync(Portfoy portfoy)
    {
        // Ekrandaki portföy yeniden yüklemeden önce alınmış olabilir, bellekteki güncel hali kullanılır.
        portfoy = Portfoyler.FirstOrDefault(p => p.Id == portfoy.Id) ?? portfoy;
        await _context.Portfoyler.Where(p => p.Id == portfoy.Id).ExecuteDeleteAsync();

        // Silinen kayıtlar bellekten de çıkarılır.
        foreach (Islem islem in portfoy.Islemler.ToList())
            _context.Entry(islem).State = EntityState.Detached;
        foreach (HedefDagilim hedef in portfoy.Hedefler.ToList())
            _context.Entry(hedef).State = EntityState.Detached;
        _context.Entry(portfoy).State = EntityState.Detached;
        Portfoyler.Remove(portfoy);
    }

    // Portföyün hedef dağılımını kaydeder.
    public async Task HedefleriKaydetAsync(Portfoy portfoy, IReadOnlyDictionary<string, decimal> yuzdeler)
    {
        portfoy.HedefleriBelirle(yuzdeler);
        await KaydetAsync();
    }

    // Bir türün seçilebilen varlıkları: hazır liste ve daha önce eklenmiş olanlar.
    public List<VarlikSecenegi> SecenekleriGetir(string tur) =>
        VarlikKatalogu.Hepsi
            .Concat(_context.Varliklar.Local.Select(v => new VarlikSecenegi(v.Tur, v.Sembol, v.Ad)))
            .Where(s => s.Tur == tur)
            .DistinctBy(s => s.Sembol)
            .ToList();

    // Seçilen varlığı güncel fiyatıyla hazırlar. Listede olmayan sembolün gerçekten var olduğunu kontrol eder.
    public async Task<Varlik> VarlikHazirlaAsync(VarlikSecenegi secenek)
    {
        Varlik varlik = KayitliVarlik(secenek.Tur, secenek.Sembol) ?? secenek.Olustur();
        List<string> hatalar = await _guncelleyici.GuncelleAsync([varlik]);

        // Hazır listedeki varlık internet yokken de eklenebilir, fiyatı elle girilir.
        bool biliniyor = SecenekleriGetir(secenek.Tur).Any(s => s.Sembol == secenek.Sembol);
        if (hatalar.Count > 0 && !biliniyor)
            throw new InvalidOperationException($"Sembolü kontrol et. {hatalar[0]}");

        return varlik;
    }

    // Varlığın geçmiş bir gündeki fiyatını alır. Altında geçmiş fiyat olmadığı için null döner.
    public Task<FiyatBilgisi?> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun) =>
        _guncelleyici.GecmisFiyatGetirAsync(varlik, gun);

    // Portföye yeni işlem ekler. Varlık ilk kez kullanılıyorsa o da kaydedilir.
    public async Task IslemEkleAsync(Portfoy portfoy, Varlik varlik, IslemBilgisi bilgi)
    {
        varlik = KayitliVarlik(varlik.Tur, varlik.Sembol) ?? varlik;
        portfoy.IslemEkle(varlik, bilgi.Tur, bilgi.Miktar, bilgi.BirimFiyat, bilgi.Tarih);
        await KaydetAsync();
    }

    // Kayıtlı işlemi yeni bilgilerle değiştirir.
    public async Task IslemGuncelleAsync(Portfoy portfoy, int islemId, IslemBilgisi bilgi)
    {
        portfoy.IslemGuncelle(IslemBul(portfoy, islemId), bilgi.Tur, bilgi.Miktar, bilgi.BirimFiyat, bilgi.Tarih);
        await KaydetAsync();
    }

    // İşlemi siler.
    public async Task IslemSilAsync(Portfoy portfoy, int islemId)
    {
        portfoy.IslemSil(IslemBul(portfoy, islemId));
        await KaydetAsync();
    }

    // Numarası verilen işlemi portföyde bulur.
    private static Islem IslemBul(Portfoy portfoy, int islemId) =>
        portfoy.Islemler.FirstOrDefault(i => i.Id == islemId)
        ?? throw new InvalidOperationException("İşlem bulunamadı, silinmiş olabilir.");

    // Daha önce kaydedilmiş varlığı bulur, yoksa null döner.
    private Varlik? KayitliVarlik(string tur, string sembol) =>
        _context.Varliklar.Local.FirstOrDefault(v => v.Tur == tur && v.Sembol == sembol);

    // Elde olan varlıkların fiyatlarını günceller, kaydeder ve hata mesajlarını döndürür.
    public async Task<List<string>> FiyatlariGuncelleAsync(Portfoy portfoy)
    {
        // Tamamı satılmış varlıkların fiyatı kullanılmadığı için sorulmaz.
        List<string> hatalar = await _guncelleyici.GuncelleAsync(portfoy.EldekiVarliklar());
        await KaydetAsync();
        return hatalar;
    }

    // Veritabanı bağlantısını kapatır.
    public void Dispose() => _context.Dispose();
}
