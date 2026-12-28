using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Testler;

// İnternete bağlanmayan fiyat kaynağı. Ne döndüreceği testte belirlenir.
public class SahteFiyatServisi : IGecmisFiyatServisi
{
    // Güncel ve geçmiş fiyat istendiğinde çalışacak yöntemler.
    public Func<Varlik, Task<FiyatBilgisi>> Guncel { get; set; } = _ => Task.FromResult(new FiyatBilgisi(100, 105, DateTime.Now));
    public Func<Varlik, DateTime, Task<FiyatBilgisi>> Gecmis { get; set; } = (_, gun) => Task.FromResult(new FiyatBilgisi(90, 95, gun));

    // Güncel fiyatı sorulan sembollerin listesi.
    public List<string> Sorulanlar { get; } = [];

    // Kaynağın adı.
    public string Ad => "Sahte";

    // Bütün varlıkları destekler.
    public bool Destekler(Varlik varlik) => true;

    // Sembolü not eder ve testin belirlediği fiyatı döndürür.
    public Task<FiyatBilgisi> FiyatGetirAsync(Varlik varlik)
    {
        Sorulanlar.Add(varlik.Sembol);
        return Guncel(varlik);
    }

    // Testin belirlediği geçmiş fiyatı döndürür.
    public Task<FiyatBilgisi> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun) => Gecmis(varlik, gun);
}

// Pencereleri gerçek programdaki gibi kendi iş parçacığında çalıştırır.
public static class PencereOrtami
{
    // Verilen işi pencere iş parçacığında yapar, hata olursa teste iletir.
    public static void Calistir(Func<Task> yapilacak)
    {
        Exception? hata = null;
        var parcacik = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            try
            {
                Task gorev = yapilacak();
                DateTime sonZaman = DateTime.Now.AddSeconds(60);
                while (!gorev.IsCompleted)
                {
                    if (DateTime.Now > sonZaman)
                        throw new TimeoutException("Pencere testi zamanında bitmedi.");
                    Application.DoEvents();
                    Thread.Sleep(5);
                }

                gorev.GetAwaiter().GetResult();
            }
            catch (Exception yakalanan)
            {
                hata = yakalanan;
            }
        });
        parcacik.SetApartmentState(ApartmentState.STA);
        parcacik.Start();
        parcacik.Join();
        if (hata is not null)
            throw new InvalidOperationException("Pencere testi başarısız: " + hata.Message, hata);
    }

    // Koşul sağlanana kadar bekler, 20 saniyede sağlanmazsa hata verir.
    public static async Task Bekle(Func<bool> kosul)
    {
        for (int i = 0; i < 1000 && !kosul(); i++)
            await Task.Delay(20);
        Assert.True(kosul(), "Beklenen durum oluşmadı.");
    }

    // Pencerenin içindeki belli türdeki bütün kontrolleri bulur.
    public static IEnumerable<T> Bul<T>(Control ust) where T : Control =>
        ust.Controls.Cast<Control>().SelectMany(c => (c is T bulunan ? new[] { bulunan } : []).Concat(Bul<T>(c)));
}
