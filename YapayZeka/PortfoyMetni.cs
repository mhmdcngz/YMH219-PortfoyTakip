using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.YapayZeka;

// Portföyün hesaplanmış rakamlarını yapay zekaya gönderilecek yazıya çevirir.
// Bütün hesaplar burada ve PortfoyOzeti'nde yapılır, yapay zeka hesap yapmaz.
public static partial class PortfoyMetni
{
    // Sayılar her zaman Türkçe biçimde yazılır ve okunur.
    private static readonly CultureInfo Turkce = new("tr-TR");

    // Toplamları, dağılımı ve varlıkları satır satır yazar. Portföyün adı yazılmaz.
    public static string Olustur(PortfoyOzeti ozet)
    {
        var metin = new StringBuilder();
        metin.AppendLine($"Toplam değer: {Tutar(ozet.ToplamDeger)}");
        metin.AppendLine($"Toplam maliyet: {Tutar(ozet.ToplamMaliyet)}");
        metin.AppendLine($"Eldekilerin kârı veya zararı: {Tutar(ozet.EldekilerinKari)} ({Yuzde(ozet.KarYuzdesi ?? 0)})");
        metin.AppendLine($"Satışlardan kesinleşen kâr veya zarar: {Tutar(ozet.GerceklesenKar)}");

        metin.AppendLine("Türlere göre dağılım:");
        foreach (TurDurumu durum in ozet.Dagilim)
        {
            // Hedef varsa sapmayı da biz hesaplarız.
            string hedef = durum is { Hedef: decimal istenen, Fark: decimal fark }
                ? $", kullanıcının hedefi {Yuzde(istenen)}, hedeften {Math.Abs(fark).ToString("N1", Turkce)} puan {(fark < 0 ? "eksik" : "fazla")}"
                : "";
            metin.AppendLine($"- {durum.Tur}: {Tutar(durum.Deger)}, payı {Yuzde(durum.Pay)}{hedef}");
        }

        // Fiyatı bilinmeyen varlıklar toplamlara girmediği için ayrı yazılır.
        List<Pozisyon> fiyatlilar = ozet.Eldekiler.Where(p => p.GuncelDeger is not null).ToList();
        metin.AppendLine($"Varlık sayısı: {fiyatlilar.Count}");
        metin.AppendLine("Varlıklar:");
        foreach (Pozisyon p in fiyatlilar)
        {
            metin.AppendLine($"- {p.Varlik.Ad} ({p.Varlik.Tur}): değeri {Tutar(p.GuncelDeger!.Value)}, " +
                $"payı {Yuzde(p.GuncelDeger.Value / ozet.ToplamDeger * 100)}, " +
                $"kârı veya zararı {Tutar(p.GuncelKar!.Value)} ({Yuzde(p.GuncelKarYuzdesi ?? 0)})");
        }

        if (ozet.FiyatsizSayisi > 0)
            metin.AppendLine($"Fiyatı bilinmediği için toplamlara girmeyen varlık sayısı: {ozet.FiyatsizSayisi}");

        // En çok kazandıranı ve kaybettireni de biz buluruz.
        Pozisyon? enIyi = fiyatlilar.Where(p => p.GuncelKar > 0).MaxBy(p => p.GuncelKar);
        Pozisyon? enKotu = fiyatlilar.Where(p => p.GuncelKar < 0).MinBy(p => p.GuncelKar);
        metin.AppendLine($"Tutar olarak en çok kazandıran: {enIyi?.Varlik.Ad ?? "yok"}");
        metin.AppendLine($"Tutar olarak en çok kaybettiren: {enKotu?.Varlik.Ad ?? "yok"}");
        return metin.ToString();
    }

    // Yorumdaki her sayının bizim gönderdiğimiz sayılardan biri olup olmadığını kontrol eder.
    // Yuvarlanmış sayılar da kabul edilir, örneğin 46,1 yerine 46.
    public static bool RakamlarUyuyor(string yorum, string gonderilen)
    {
        List<decimal> bilinenler = SayilariBul(gonderilen).Select(s => s.Deger).ToList();
        return SayilariBul(yorum).All(sayi => bilinenler.Any(b => decimal.Round(b, sayi.Basamak, MidpointRounding.AwayFromZero) == sayi.Deger));
    }

    // Yazıdaki sayıları ve virgülden sonraki basamak sayılarını bulur.
    private static IEnumerable<(decimal Deger, int Basamak)> SayilariBul(string metin) =>
        SayiDeseni().Matches(metin).Select(eslesme =>
        {
            string sayi = eslesme.Value;
            int virgul = sayi.IndexOf(',');
            return (decimal.Parse(sayi, NumberStyles.Number, Turkce), virgul < 0 ? 0 : sayi.Length - virgul - 1);
        });

    // Türkçe sayı biçimi, örneğin 12, 46,1 veya 227.939,89.
    [GeneratedRegex(@"\d{1,3}(?:\.\d{3})+(?:,\d+)?|\d+(?:,\d+)?")]
    private static partial Regex SayiDeseni();

    // Tutarı yazar, örneğin 1.234,50 TL.
    private static string Tutar(decimal tutar) => $"{tutar.ToString("N2", Turkce)} TL";

    // Yüzdeyi yazar, örneğin %5,8.
    private static string Yuzde(decimal yuzde) => $"%{yuzde.ToString("N1", Turkce)}";
}
