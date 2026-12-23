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

    // Listede görünen tür adı.
    public override string Tur => "Altın";

    // Gram altın gramla, çeyrek altın adetle ölçülür.
    public override string Birim => AltinBirimi == AltinBirimi.Gram ? "gram" : "adet";

    // Gram altında iki basamağa izin verilir, çeyrek altın tam sayı olmalıdır.
    protected override int OndalikBasamak => AltinBirimi == AltinBirimi.Gram ? 2 : 0;
}
