using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Geçmiş bir günün fiyatını da verebilen kaynakların uyduğu yapı.
public interface IGecmisFiyatServisi : IFiyatServisi
{
    // O günün kapanış fiyatını alır. O gün piyasa kapalıysa önceki son iş gününün fiyatını döndürür.
    Task<FiyatBilgisi> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun);
}
