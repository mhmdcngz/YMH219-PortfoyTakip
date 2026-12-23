namespace PortfoyTakip.Varliklar;

// Hisse senedi.
public class Hisse : Varlik
{
    // Sembol ve ad üst sınıfta kontrol edilir.
    public Hisse(string sembol, string ad) : base(sembol, ad) { }

    // Listede görünen tür adı.
    public override string Tur => "Hisse";

    // Hisse adetle sayılır.
    public override string Birim => "adet";

    // Hisse bölünemez, miktar tam sayı olmalıdır.
    protected override int OndalikBasamak => 0;
}
