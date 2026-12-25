using Microsoft.EntityFrameworkCore;
using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Veri;

// Ekranların veritabanı ve fiyat işlemlerini yaptığı sınıf.
public sealed class PortfoyServisi : IDisposable
{
    // Program açık olduğu sürece kullanılan veritabanı bağlantısı.
    private readonly PortfoyContext _context = new();

    // Fiyatları internetten alan sınıf.
    private readonly FiyatGuncelleyici _guncelleyici = FiyatGuncelleyici.Varsayilan();

    // Yüklenmiş portföyler, ada göre sıralı.
    public List<Portfoy> Portfoyler { get; private set; } = [];

    // Tablolar yoksa oluşturur, sonra varlıkları ve portföyleri işlemleriyle birlikte yükler.
    public async Task YukleAsync()
    {
        // Yarım kalmış bir kayıttan bellekte değişiklik kaldıysa unutulur.
        _context.ChangeTracker.Clear();
        await _context.Database.MigrateAsync();
        await _context.Varliklar.LoadAsync();
        Portfoyler = await _context.Portfoyler
            .Include(p => p.Islemler).ThenInclude(i => i.Varlik)
            .Include(p => p.Hedefler)
            .OrderBy(p => p.Ad)
            .ToListAsync();
    }

    // Yeni portföyü kaydeder. Aynı ad varsa kaydetmez.
    public async Task<Portfoy> PortfoyEkleAsync(string ad)
    {
        var portfoy = new Portfoy(ad);
        if (await _context.Portfoyler.AnyAsync(p => p.Ad == portfoy.Ad))
            throw new InvalidOperationException($"\"{portfoy.Ad}\" adında bir portföy zaten var.");

        _context.Portfoyler.Add(portfoy);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            // Kaydedilemeyen portföy sonraki kayıtlara karışmasın.
            _context.Entry(portfoy).State = EntityState.Detached;
            throw;
        }

        Portfoyler = Portfoyler.Append(portfoy).OrderBy(p => p.Ad).ToList();
        return portfoy;
    }

    // Portföyü ve içindeki bütün işlemleri siler.
    public async Task PortfoySilAsync(Portfoy portfoy)
    {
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
        await _context.SaveChangesAsync();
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
        await _context.SaveChangesAsync();
    }

    // Kayıtlı işlemi yeni bilgilerle değiştirir.
    public async Task IslemGuncelleAsync(Portfoy portfoy, int islemId, IslemBilgisi bilgi)
    {
        portfoy.IslemGuncelle(IslemBul(portfoy, islemId), bilgi.Tur, bilgi.Miktar, bilgi.BirimFiyat, bilgi.Tarih);
        await _context.SaveChangesAsync();
    }

    // İşlemi siler.
    public async Task IslemSilAsync(Portfoy portfoy, int islemId)
    {
        portfoy.IslemSil(IslemBul(portfoy, islemId));
        await _context.SaveChangesAsync();
    }

    // Numarası verilen işlemi portföyde bulur.
    private static Islem IslemBul(Portfoy portfoy, int islemId) =>
        portfoy.Islemler.FirstOrDefault(i => i.Id == islemId)
        ?? throw new InvalidOperationException("İşlem bulunamadı, silinmiş olabilir.");

    // Daha önce kaydedilmiş varlığı bulur, yoksa null döner.
    private Varlik? KayitliVarlik(string tur, string sembol) =>
        _context.Varliklar.Local.FirstOrDefault(v => v.Tur == tur && v.Sembol == sembol);

    // Portföydeki varlıkların fiyatlarını günceller, kaydeder ve hata mesajlarını döndürür.
    public async Task<List<string>> FiyatlariGuncelleAsync(Portfoy portfoy)
    {
        IEnumerable<Varlik> varliklar = portfoy.Islemler.Select(i => i.Varlik).Distinct();
        List<string> hatalar = await _guncelleyici.GuncelleAsync(varliklar);
        await _context.SaveChangesAsync();
        return hatalar;
    }

    // Veritabanı bağlantısını kapatır.
    public void Dispose() => _context.Dispose();
}
