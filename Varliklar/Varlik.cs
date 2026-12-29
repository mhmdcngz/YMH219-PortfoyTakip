namespace PortfoyTakip.Varliklar;

// Hisse, altın, döviz ve kriptonun ortak üst sınıfı.
public abstract class Varlik
{
    // Sembolü ve adı kontrol ederek varlığı oluşturur.
    protected Varlik(string sembol, string ad)
    {
        if (string.IsNullOrWhiteSpace(sembol))
            throw new ArgumentException("Sembol boş olamaz.");
        if (string.IsNullOrWhiteSpace(ad))
            throw new ArgumentException("Varlık adı boş olamaz.");

        // Semboller hep aynı biçimde saklanır: " thyao " yerine "THYAO".
        Sembol = sembol.Trim().ToUpperInvariant();
        Ad = ad.Trim();
    }

    // Veritabanındaki kayıt numarası.
    public int Id { get; private set; }

    // Varlığın kısa kodu, örneğin THYAO veya USD.
    public string Sembol { get; private set; }

    // Ekranda görünen adı.
    public string Ad { get; private set; }

    // Bilinen son fiyat. Henüz fiyat alınmadıysa null olur.
    public decimal? SonFiyat { get; private set; }

    // Kullanıcının alırken ödeyeceği birim fiyat. Alış ve satış fiyatı ayrı olan türler bunu değiştirir.
    public virtual decimal? AlirkenFiyat => SonFiyat;

    // Son fiyatın alındığı zaman.
    public DateTime? FiyatTarihi { get; private set; }

    // Varlığın türü, örneğin "Hisse".
    public abstract string Tur { get; }

    // Miktarın birimi, örneğin "adet" veya "gram".
    public abstract string Birim { get; }

    // Miktarda virgülden sonra izin verilen en fazla basamak sayısı.
    protected abstract int OndalikBasamak { get; }

    // Yeni fiyatı ve tarihini kaydeder.
    public virtual void FiyatGuncelle(decimal fiyat, DateTime tarih)
    {
        if (fiyat <= 0)
            throw new ArgumentException("Fiyat sıfırdan büyük olmalı.");

        SonFiyat = fiyat;
        FiyatTarihi = tarih;
    }

    // Girilen miktarın bu varlık için geçerli olup olmadığını kontrol eder.
    public void MiktarDogrula(decimal miktar)
    {
        if (miktar <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalı.");

        // Yuvarlanınca değişiyorsa izin verilenden fazla basamak girilmiştir.
        if (decimal.Round(miktar, OndalikBasamak) != miktar)
            throw new ArgumentException(OndalikBasamak == 0
                ? $"{Ad} için miktar tam sayı olmalı."
                : $"{Ad} için virgülden sonra en fazla {OndalikBasamak} basamak girilebilir.");
    }

    // Bir tutarla verilen fiyattan en fazla kaç birim alınabileceğini hesaplar.
    // Sonuç varlığın kuralına göre aşağı yuvarlanır, örneğin hissede tam sayıya.
    public decimal TutardanMiktar(decimal tutar, decimal birimFiyat)
    {
        if (birimFiyat <= 0)
            throw new ArgumentException("Birim fiyat sıfırdan büyük olmalı.");

        decimal kat = (decimal)Math.Pow(10, OndalikBasamak);
        return Math.Floor(tutar / birimFiyat * kat) / kat;
    }

    // Verilen miktarın son fiyata göre TL değerini hesaplar. Fiyat yoksa null döner.
    public decimal? DegerHesapla(decimal miktar) => miktar * SonFiyat;
}
