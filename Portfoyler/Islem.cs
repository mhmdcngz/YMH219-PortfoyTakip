using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Portfoyler;

// Bir portföyde yapılan tek bir alış veya satış.
public class Islem
{
    // EF Core kayıtları veritabanından okurken bu kurucuyu kullanır.
    private Islem() { }

    // Bilgileri kontrol ederek yeni işlem oluşturur. Satış kontrolü için Portfoy.IslemEkle kullanılır.
    internal Islem(Portfoy portfoy, Varlik varlik, IslemTuru tur, decimal miktar, decimal birimFiyat, DateTime tarih, int sira)
    {
        ArgumentNullException.ThrowIfNull(portfoy);
        ArgumentNullException.ThrowIfNull(varlik);

        // Miktar kuralı varlığa göre değişir, kontrolü varlığın kendisi yapar.
        varlik.MiktarDogrula(miktar);

        if (birimFiyat <= 0)
            throw new ArgumentException("Birim fiyat sıfırdan büyük olmalı.");
        if (tarih > DateTime.Now)
            throw new ArgumentException("İşlem tarihi gelecekte olamaz.");

        Portfoy = portfoy;
        Varlik = varlik;
        Tur = tur;
        Miktar = miktar;
        BirimFiyat = birimFiyat;
        Tarih = tarih;
        Sira = sira;
    }

    // Veritabanındaki kayıt numarası.
    public int Id { get; private set; }

    // İşlemin ait olduğu portföyün numarası.
    public int PortfoyId { get; private set; }

    // İşlemin ait olduğu portföy.
    public Portfoy Portfoy { get; private set; } = null!;

    // Alınan veya satılan varlığın numarası.
    public int VarlikId { get; private set; }

    // Alınan veya satılan varlık.
    public Varlik Varlik { get; private set; } = null!;

    // Alış mı satış mı.
    public IslemTuru Tur { get; private set; }

    // Kaç birim alındığı veya satıldığı.
    public decimal Miktar { get; private set; }

    // Bir birimin TL fiyatı.
    public decimal BirimFiyat { get; private set; }

    // İşlemin yapıldığı zaman.
    public DateTime Tarih { get; private set; }

    // Aynı gün yapılan işlemlerin sırası, büyük olan sonra yapılmıştır.
    // Bu bilgi tutulmadan önce kaydedilen işlemlerde 0'dır.
    public int Sira { get; private set; }

    // Düzenlenen işlemin yeni bilgilerini alır. Bilgiler Portfoy.IslemGuncelle içinde kontrol edilmiştir.
    internal void BilgileriAl(Islem yeni)
    {
        Tur = yeni.Tur;
        Miktar = yeni.Miktar;
        BirimFiyat = yeni.BirimFiyat;
        Tarih = yeni.Tarih;
    }

    // İşlemin toplam TL tutarı. Hesaplandığı için veritabanında saklanmaz.
    public decimal Tutar => Miktar * BirimFiyat;
}
