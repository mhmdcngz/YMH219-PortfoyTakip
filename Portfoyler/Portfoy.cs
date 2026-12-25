using PortfoyTakip.Varliklar;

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

    // Yeni alış veya satış ekler. Elde olandan fazlası satılamaz.
    public Islem IslemEkle(Varlik varlik, IslemTuru tur, decimal miktar, decimal birimFiyat, DateTime tarih)
    {
        var islem = new Islem(this, varlik, tur, miktar, birimFiyat, tarih);

        // Yeni işlemle birlikte hesaplanır, satış fazlaysa hata oluşur ve işlem eklenmez.
        _ = new Pozisyon(varlik, IslemleriBul(varlik).Append(islem));

        _islemler.Add(islem);
        return islem;
    }

    // Kayıtlı işlemi değiştirir. Varlık aynı kalır, değişiklik başka bir satışı bozuyorsa izin vermez.
    public void IslemGuncelle(Islem islem, IslemTuru tur, decimal miktar, decimal birimFiyat, DateTime tarih)
    {
        if (!_islemler.Contains(islem))
            throw new ArgumentException("İşlem bu portföyde bulunamadı.");

        // Yeni bilgiler önce ayrı bir işlemde denenir, hata varsa eski işlem bozulmaz.
        var yeni = new Islem(this, islem.Varlik, tur, miktar, birimFiyat, tarih);
        _ = new Pozisyon(islem.Varlik, IslemleriBul(islem.Varlik).Where(i => i != islem).Append(yeni));

        islem.BilgileriAl(yeni);
    }

    // İşlemi siler. Sonraki bir satış bu işleme dayanıyorsa silmeye izin vermez.
    public void IslemSil(Islem islem)
    {
        if (!_islemler.Contains(islem))
            throw new ArgumentException("İşlem bu portföyde bulunamadı.");

        try
        {
            // İşlem yokmuş gibi hesaplanır.
            _ = new Pozisyon(islem.Varlik, IslemleriBul(islem.Varlik).Where(i => i != islem));
        }
        catch (InvalidOperationException hata)
        {
            throw new InvalidOperationException("Bu işlem silinemez. Silinirse " + hata.Message, hata);
        }

        _islemler.Remove(islem);
    }

    // Verilen varlığın bu portföydeki durumunu hesaplar.
    public Pozisyon PozisyonHesapla(Varlik varlik) => new(varlik, IslemleriBul(varlik));

    // Portföyde işlemi olan bütün varlıkların durumunu hesaplar.
    public List<Pozisyon> PozisyonlariHesapla() =>
        _islemler.GroupBy(i => (i.Varlik.Tur, i.Varlik.Sembol))
            .Select(grup => new Pozisyon(grup.First().Varlik, grup))
            .ToList();

    // Bir varlığın işlemlerini bulur. Tür ve sembol birlikte varlığı tek başına belirler.
    private IEnumerable<Islem> IslemleriBul(Varlik varlik) =>
        _islemler.Where(i => i.Varlik.Tur == varlik.Tur && i.Varlik.Sembol == varlik.Sembol);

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
