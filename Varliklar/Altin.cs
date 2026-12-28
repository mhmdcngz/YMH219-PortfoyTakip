namespace PortfoyTakip.Varliklar;

// Gram veya çeyrek altın.
public class Altin : Varlik
{
    // Sembol ve ad üst sınıfta kontrol edilir, birim burada saklanır.
    public Altin(string sembol, string ad, AltinBirimi altinBirimi) : base(sembol, ad)
    {
        AltinBirimi = altinBirimi;
    }

    // Altının gram mı çeyrek mi olduğu.
    public AltinBirimi AltinBirimi { get; private set; }

    // Satıcının altını bize sattığı fiyat. Portföy değeri bununla değil, SonFiyat ile hesaplanır.
    // Bu bilgi tutulmadan önce kaydedilen altınlarda, fiyat yenilenene kadar null olur.
    public decimal? SatisFiyati { get; private set; }

    // Altın alırken satıcının satış fiyatı ödenir.
    public override decimal? AlirkenFiyat => SatisFiyati ?? SonFiyat;

    // Listede görünen tür adı.
    public override string Tur => "Altın";

    // Gram altın gramla, çeyrek altın adetle ölçülür.
    public override string Birim => AltinBirimi == AltinBirimi.Gram ? "gram" : "adet";

    // Gram altında iki basamağa izin verilir, çeyrek altın tam sayı olmalıdır.
    protected override int OndalikBasamak => AltinBirimi == AltinBirimi.Gram ? 2 : 0;

    // Alış ve satış fiyatını birlikte günceller.
    public void FiyatlariGuncelle(decimal alis, decimal satis, DateTime tarih)
    {
        if (satis < alis)
            throw new ArgumentException("Satış fiyatı alış fiyatından düşük olamaz.");

        // Alış fiyatını üst sınıf kontrol edip kaydeder.
        base.FiyatGuncelle(alis, tarih);
        SatisFiyati = satis;
    }

    // Tek fiyat verilirse iki fiyat da bu olur.
    public override void FiyatGuncelle(decimal fiyat, DateTime tarih) => FiyatlariGuncelle(fiyat, fiyat, tarih);
}
