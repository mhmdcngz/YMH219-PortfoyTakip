namespace PortfoyTakip.YapayZeka;

// Bir cümlenin çözülmüş hali. İşlem bulunamadıysa nedeni açıklamada yazar.
public record CumleSonucu(IReadOnlyList<CozulenIslem> Islemler, string Aciklama);
