namespace PortfoyTakip.Varliklar;

// Bitcoin gibi kripto paralar.
public class Kripto : Varlik
{
    // Sembol ve ad üst sınıfta kontrol edilir.
    public Kripto(string sembol, string ad) : base(sembol, ad) { }

    // Listede görünen tür adı.
    public override string Tur => "Kripto";

    // Birim olarak kripto kodu gösterilir, örneğin 0,005 BTC.
    public override string Birim => Sembol;

    // Kriptoda sekiz basamağa izin verilir, Bitcoin'in en küçük parçası 0,00000001'dir.
    protected override int OndalikBasamak => 8;
}
