namespace PortfoyTakip.Portfoyler;

// İşlem penceresinde girilen bilgiler.
public record IslemBilgisi(IslemTuru Tur, decimal Miktar, decimal BirimFiyat, DateTime Tarih);
