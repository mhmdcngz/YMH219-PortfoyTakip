namespace PortfoyTakip.Arayuz;

// Fiyat güncellemelerini tek tek yürütür. Güncelleme sürerken başka portföy seçilirse, bitince son seçileni günceller.
public class GuncellemeSirasi
{
    // O an seçili portföyün numarasını verir.
    private readonly Func<int?> _seciliPortfoy;

    // Seçili portföyü günceller ve güncellediği portföyün numarasını döndürür. Kullanıcının isteyip istemediği verilir.
    private readonly Func<bool, Task<int?>> _guncelle;

    // Seçimi okuyan ve güncellemeyi yapan yöntemler dışarıdan verilir, sınıf pencere olmadan da çalışır.
    public GuncellemeSirasi(Func<int?> seciliPortfoy, Func<bool, Task<int?>> guncelle)
    {
        _seciliPortfoy = seciliPortfoy;
        _guncelle = guncelle;
    }

    // Şu anda bir güncelleme sürüyor mu?
    public bool Suruyor { get; private set; }

    // Güncelleme ister. Zaten sürüyorsa yenisi başlamaz, süren iş seçimin değiştiğini kendisi fark eder.
    public async Task IsteAsync(bool kullaniciIstedi)
    {
        if (Suruyor)
            return;

        Suruyor = true;
        try
        {
            // Aradaki seçimler atlanır, yalnızca son seçilen portföy güncellenir.
            int? guncellenen = await _guncelle(kullaniciIstedi);
            while (_seciliPortfoy() != guncellenen)
                guncellenen = await _guncelle(false);
        }
        finally
        {
            Suruyor = false;
        }
    }
}
