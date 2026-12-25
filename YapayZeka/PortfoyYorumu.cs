namespace PortfoyTakip.YapayZeka;

// Yapay zekanın portföy için yazdığı yorum: kısa bir özet ve dikkat çeken noktalar.
public record PortfoyYorumu(string Ozet, IReadOnlyList<string> Maddeler);
