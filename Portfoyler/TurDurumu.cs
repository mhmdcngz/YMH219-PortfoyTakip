namespace PortfoyTakip.Portfoyler;

// Bir varlık türünün portföydeki durumu. Hedef konmadıysa null olur.
public record TurDurumu(string Tur, decimal Deger, decimal Pay, decimal? Hedef)
{
    // Payın hedeften kaç puan uzak olduğu. Fazlaysa artı, eksikse eksi olur.
    public decimal? Fark => Pay - Hedef;
}
