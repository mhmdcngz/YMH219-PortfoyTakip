using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Bütün fiyat kaynaklarının uyduğu ortak yapı.
public interface IFiyatServisi
{
    // Kaynağın adı, hata mesajlarında gösterilir.
    string Ad { get; }

    // Bu kaynak verilen varlığın fiyatını biliyor mu?
    bool Destekler(Varlik varlik);

    // Varlığın güncel fiyatını internetten alır.
    Task<FiyatBilgisi> FiyatGetirAsync(Varlik varlik);
}
