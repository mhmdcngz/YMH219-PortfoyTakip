namespace PortfoyTakip.Portfoyler;

// Kullanıcının işlemlerini topladığı portföy, örneğin "Uzun vade".
public class Portfoy
{
    // Portföy adında izin verilen en fazla karakter sayısı.
    public const int EnFazlaAdUzunlugu = 100;

    // İşlemler dışarıdan değiştirilemesin diye liste gizli tutulur.
    private readonly List<Islem> _islemler = [];

    // Adı kontrol ederek yeni portföy oluşturur.
    public Portfoy(string ad)
    {
        Ad = AdDogrula(ad);
    }

    // Veritabanındaki kayıt numarası.
    public int Id { get; private set; }

    // Portföyün adı.
    public string Ad { get; private set; }

    // Portföydeki işlemler. Dışarıdan yalnızca okunabilir.
    public IReadOnlyCollection<Islem> Islemler => _islemler;

    // Portföyün adını değiştirir.
    public void AdDegistir(string yeniAd) => Ad = AdDogrula(yeniAd);

    // Adın boş veya çok uzun olmadığını kontrol eder, baştaki ve sondaki boşlukları siler.
    private static string AdDogrula(string ad)
    {
        if (string.IsNullOrWhiteSpace(ad))
            throw new ArgumentException("Portföy adı boş olamaz.");

        string temizAd = ad.Trim();
        if (temizAd.Length > EnFazlaAdUzunlugu)
            throw new ArgumentException($"Portföy adı en fazla {EnFazlaAdUzunlugu} karakter olabilir.");

        return temizAd;
    }
}
