namespace PortfoyTakip.Varliklar;

// Dolar ve euro gibi yabancı paralar.
public class Doviz : Varlik
{
    // Sembol ve ad üst sınıfta kontrol edilir.
    public Doviz(string sembol, string ad) : base(sembol, ad) { }

    // Bankanın dövizi bizden aldığı kur. Portföy değeri bu kurla hesaplanır.
    public decimal? AlisKuru => SonFiyat;

    // Bankanın dövizi bize sattığı kur.
    public decimal? SatisKuru { get; private set; }

    // Döviz alırken bankanın satış kuru ödenir.
    public override decimal? AlirkenFiyat => SatisKuru ?? SonFiyat;

    // Listede görünen tür adı.
    public override string Tur => "Döviz";

    // Birim olarak para kodu gösterilir, örneğin 100 USD.
    public override string Birim => Sembol;

    // Dövizde iki basamağa izin verilir, örneğin 10,50.
    protected override int OndalikBasamak => 2;

    // Alış ve satış kurunu birlikte günceller.
    public void KurGuncelle(decimal alis, decimal satis, DateTime tarih)
    {
        if (satis < alis)
            throw new ArgumentException("Satış kuru alış kurundan düşük olamaz.");

        // Alış kurunu üst sınıf kontrol edip kaydeder.
        base.FiyatGuncelle(alis, tarih);
        SatisKuru = satis;
    }

    // Tek fiyat verilirse iki kur da bu fiyat olur.
    public override void FiyatGuncelle(decimal fiyat, DateTime tarih) => KurGuncelle(fiyat, fiyat, tarih);
}
