namespace PortfoyTakip.Varliklar;

// İşlem penceresindeki listede seçilebilen varlık.
public record VarlikSecenegi(string Tur, string Sembol, string Ad)
{
    // Seçeneğe uygun türde yeni varlık oluşturur.
    public Varlik Olustur() => Tur switch
    {
        "Hisse" => new Hisse(Sembol, Ad),
        "Altın" => new Altin(Sembol, Ad, Sembol == "GRAM" ? AltinBirimi.Gram : AltinBirimi.Ceyrek),
        "Döviz" => new Doviz(Sembol, Ad),
        "Kripto" => new Kripto(Sembol, Ad),
        _ => throw new ArgumentException($"Bilinmeyen varlık türü: {Tur}")
    };

    // Listede görünen yazı, örneğin "Aselsan (ASELS)".
    public override string ToString() => Tur == "Altın" || Ad == Sembol ? Ad : $"{Ad} ({Sembol})";
}
