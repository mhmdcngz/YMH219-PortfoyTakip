using PortfoyTakip.Arayuz;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Raporlar;

// Rapordaki varlık tablosunun bir satırı. Sayılar yazdırılacak biçimdedir.
public record VarlikSatiri(string Varlik, string Miktar, string Maliyet, string Fiyat, string Deger, string Kar, bool Zararda)
{
    // Pozisyonu rapor satırına çevirir. Fiyatı bilinmeyen değerler "-" olarak yazılır.
    public static VarlikSatiri Olustur(Pozisyon p) => new(
        VarlikAdi(p.Varlik),
        Bicim.Miktar(p.Miktar, p.Varlik.Birim),
        Bicim.Fiyat(p.OrtalamaMaliyet),
        p.Varlik.SonFiyat is decimal fiyat ? Bicim.Fiyat(fiyat) : "-",
        p.GuncelDeger is decimal deger ? $"{deger:N2}" : "-",
        p is { GuncelKar: decimal kar, GuncelKarYuzdesi: decimal yuzde } ? $"{Bicim.Isaretli(kar)} ({Bicim.Yuzde(yuzde)})" : "-",
        p.GuncelKar < 0);

    // Varlığın adını sembolüyle yazar, örneğin "Aselsan (ASELS)". Altında ad yeterlidir.
    public static string VarlikAdi(Varlik varlik) =>
        varlik is Altin || varlik.Ad == varlik.Sembol ? varlik.Ad : $"{varlik.Ad} ({varlik.Sembol})";
}

// Rapordaki işlem listesinin bir satırı.
public record IslemSatiri(string Tarih, string Varlik, string Tur, string Miktar, string Fiyat, string Tutar)
{
    // İşlemi rapor satırına çevirir.
    public static IslemSatiri Olustur(Islem i) => new(
        $"{i.Tarih:dd.MM.yyyy}",
        VarlikSatiri.VarlikAdi(i.Varlik),
        i.Tur == IslemTuru.Alis ? "Alış" : "Satış",
        Bicim.Miktar(i.Miktar, i.Varlik.Birim),
        Bicim.Fiyat(i.BirimFiyat),
        $"{i.Tutar:N2}");
}
