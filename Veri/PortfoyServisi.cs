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

    // Tablolar yoksa oluşturur, sonra portföyleri işlemleriyle birlikte yükler.
    public async Task YukleAsync()
    {
        await _context.Database.MigrateAsync();
        Portfoyler = await _context.Portfoyler
            .Include(p => p.Islemler).ThenInclude(i => i.Varlik)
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
        _context.Entry(portfoy).State = EntityState.Detached;
        Portfoyler.Remove(portfoy);
    }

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
