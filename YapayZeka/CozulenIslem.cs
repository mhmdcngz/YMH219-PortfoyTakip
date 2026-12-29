using System.Text.Json.Serialization;
using PortfoyTakip.Portfoyler;

using PortfoyTakip.Varliklar;

namespace PortfoyTakip.YapayZeka;

// Yapay zekanın cümleden çıkardığı tek bir işlem. Cümlede söylenmeyen bilgiler null olur.
public record CozulenIslem(
    string Tur,
    string Sembol,
    // Yön yazılmadıysa cevap okunmaz. Bu zorunluluk olmasa eksik yön alış sayılırdı.
    [property: JsonRequired] IslemTuru Yon,
    decimal? Miktar,
    bool Tumu,
    decimal? BirimFiyat,
    decimal? ToplamTutar,
    DateTime? Tarih)
{
    // Pencerenin kabul ettiği en büyük sayı.
    private const decimal EnBuyuk = 9_999_999_999;

    // Modelin yazdığı bilgiler işlem penceresinde kullanılabilir mi? Söylenmeyen bilgi hata sayılmaz.
    public bool Gecerli =>
        VarlikKatalogu.Turler.Contains(Tur)
        && !string.IsNullOrWhiteSpace(Sembol)
        && Enum.IsDefined(Yon)
        && SayiGecerli(Miktar) && SayiGecerli(BirimFiyat) && SayiGecerli(ToplamTutar);

    // Sayı söylendiyse sıfırdan büyük olmalı, sınırı ve 8 ondalık basamağı aşmamalıdır.
    private static bool SayiGecerli(decimal? sayi) =>
        sayi is not decimal deger || (deger > 0 && deger <= EnBuyuk && decimal.Round(deger, 8) == deger);
}
