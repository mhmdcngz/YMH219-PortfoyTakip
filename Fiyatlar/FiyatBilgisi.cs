namespace PortfoyTakip.Fiyatlar;

// Bir kaynaktan gelen TL fiyatı. Satış fiyatı yalnızca kaynak veriyorsa doludur.
public record FiyatBilgisi(decimal Alis, decimal? Satis, DateTime Tarih);
