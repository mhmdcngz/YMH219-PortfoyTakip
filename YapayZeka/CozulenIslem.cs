using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.YapayZeka;

// Yapay zekanın cümleden çıkardığı tek bir işlem. Cümlede söylenmeyen bilgiler null olur.
public record CozulenIslem(
    string Tur,
    string Sembol,
    IslemTuru Yon,
    decimal? Miktar,
    bool Tumu,
    decimal? BirimFiyat,
    decimal? ToplamTutar,
    DateTime? Tarih);
