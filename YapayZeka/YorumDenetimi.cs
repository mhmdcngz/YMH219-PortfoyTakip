using System.Globalization;
using System.Text.RegularExpressions;

namespace PortfoyTakip.YapayZeka;

// Yapay zekanın yazdığı her sayının gönderdiğimiz sayılardan biri olduğunu, birimi ve kâr/zarar yönüyle birlikte denetler.
// Yalnızca rakamları denetler, cümlenin geri kalanının doğru olduğunu garanti etmez.
public static partial class YorumDenetimi
{
    // Sayının birimi. Tanınmayan birimler adet sayılır.
    private enum Birim { Adet, Tutar, Yuzde, Puan }

    // Yazıda bulunan sayı. Yon eksi işaretinde -1, artı işaretinde 1, işaretsizde 0 olur.
    // Konum ve Bitis, sayının işareti ve birimiyle birlikte yazıda kapladığı yerdir.
    private record Sayi(decimal Deger, int Basamak, Birim Birim, int Yon, int Konum, int Bitis);

    // Gönderdiğimiz sayı. KarZarar true ise yönü önemlidir.
    private record Bilinen(decimal Deger, Birim Birim, int Yon, bool KarZarar);

    // Yorumdaki bütün sayılar gönderilenlerle uyuşuyorsa true döner.
    // Yuvarlanmış sayılar da kabul edilir, örneğin 46,1 yerine 46.
    public static bool Uyuyor(string yorum, string gonderilen)
    {
        // Okunamayan tek bir sayı bile varsa yorumun tamamı reddedilir.
        List<Sayi>? yazilanlar = SayilariBul(yorum);
        if (yazilanlar is null || SayilariBul(gonderilen) is not List<Sayi> gonderilenler)
            return false;

        List<Bilinen> bilinenler = gonderilenler
            .Select(s => new Bilinen(s.Deger, s.Birim, s.Deger == 0 ? 0 : s.Yon < 0 ? -1 : 1, s.Yon < 0 || KarZararMi(gonderilen, s.Konum)))
            .ToList();
        return yazilanlar.All(sayi => SayiUyuyor(sayi, yorum, bilinenler));
    }

    // Tek bir sayının değeri, birimi ve yönü uyan bir karşılığı var mı?
    private static bool SayiUyuyor(Sayi sayi, string yorum, List<Bilinen> bilinenler)
    {
        List<Bilinen> adaylar = bilinenler
            .Where(b => b.Birim == sayi.Birim && decimal.Round(b.Deger, sayi.Basamak, MidpointRounding.AwayFromZero) == sayi.Deger)
            .ToList();
        if (adaylar.Count == 0 || sayi.Birim is Birim.Adet or Birim.Puan)
            return adaylar.Count > 0;

        // "-500 TL" veya "500 TL kâr" gibi yönü açıkça yazılan sayının karşılığı aynı yönde olmalıdır.
        int bitisik = BitisikYon(yorum, sayi);

        // "-500 TL kâr" gibi işareti ile sözü çelişen sayı kabul edilmez.
        if (sayi.Yon != 0 && bitisik != 0 && sayi.Yon != bitisik)
            return false;

        int yon = sayi.Yon != 0 ? sayi.Yon : bitisik;
        if (yon != 0)
            return adaylar.Any(b => b.KarZarar && (b.Yon == yon || b.Yon == 0));

        // Değer, maliyet, pay gibi sayıların yönü yoktur.
        if (adaylar.Any(b => !b.KarZarar))
            return true;

        // Kâr veya zarar olduğu cümleden anlaşılır. Hiç belirtilmediyse yalnızca zarar reddedilir, çünkü eksi işareti kaybolmuştur.
        int cumledeki = CumledekiYon(yorum, sayi);
        return adaylar.Any(b => b.Yon == 0 || b.Yon == (cumledeki == 0 ? 1 : cumledeki));
    }

    // Yazıdaki sayıları bulur. Okunamayacak kadar uzun bir sayı varsa null döner.
    private static List<Sayi>? SayilariBul(string metin)
    {
        var sayilar = new List<Sayi>();
        foreach (Match eslesme in SayiDeseni().Matches(metin))
        {
            string yazi = eslesme.Groups["sayi"].Value;
            int virgul = yazi.IndexOf(',');
            int basamak = virgul < 0 ? 0 : yazi.Length - virgul - 1;

            // decimal en fazla 28 basamak tutar, daha uzunu sessizce yuvarlanırdı.
            if (basamak > 28 || !decimal.TryParse(yazi, NumberStyles.Number, CultureInfo.GetCultureInfo("tr-TR"), out decimal deger))
                return null;

            string isaret = eslesme.Groups["isaret"].Value;
            int yon = isaret.Length == 0 ? 0 : isaret == "+" ? 1 : -1;
            Birim birim = eslesme.Groups["yuzde"].Success ? Birim.Yuzde
                : eslesme.Groups["tutar"].Success ? Birim.Tutar
                : eslesme.Groups["puan"].Success ? Birim.Puan
                : Birim.Adet;
            sayilar.Add(new Sayi(deger, basamak, birim, yon, eslesme.Index, eslesme.Index + eslesme.Length));
        }

        return sayilar;
    }

    // Gönderdiğimiz yazıda sayının önündeki açıklama kâr veya zarardan mı söz ediyor?
    // Açıklamalar satır başında veya virgülden sonra başlar.
    private static bool KarZararMi(string metin, int konum)
    {
        string once = metin[..konum];
        int bas = Math.Max(once.LastIndexOf('\n'), once.LastIndexOf(", ", StringComparison.Ordinal));
        return once[(bas + 1)..].Contains("zarar");
    }

    // Sayıya bitişik yazılan kâr veya zarar sözünün yönü, örneğin "500 TL'lik kâr" veya "zararın 500 TL". Yoksa 0 döner.
    private static int BitisikYon(string metin, Sayi sayi)
    {
        Match sonra = SonraDeseni().Match(metin[sayi.Bitis..]);
        Match eslesme = sonra.Success ? sonra : OnceDeseni().Match(metin[..sayi.Konum]);
        return eslesme.Success ? YonuBul(eslesme) : 0;
    }

    // Sayının geçtiği cümlecikte, orada yoksa cümlede, sayıya en yakın kâr veya zarar sözünün yönü. Yoksa 0 döner.
    private static int CumledekiYon(string metin, Sayi sayi)
    {
        foreach (Regex ayrac in new[] { CumlecikAyraci(), CumleAyraci() })
        {
            // Sayıdan önceki son ayraç ile sonraki ilk ayraç arasına bakılır.
            int bas = ayrac.Matches(metin).Where(a => a.Index < sayi.Konum).Select(a => a.Index + a.Length).DefaultIfEmpty(0).Max();
            Match bitisAyraci = ayrac.Match(metin, sayi.Bitis);
            int bitis = bitisAyraci.Success ? bitisAyraci.Index : metin.Length;

            Match? enYakin = YonDeseni().Matches(metin)
                .Where(y => y.Index >= bas && y.Index + y.Length <= bitis)
                .MinBy(y => y.Index < sayi.Konum ? sayi.Konum - (y.Index + y.Length) : y.Index - sayi.Bitis);
            if (enYakin is not null)
                return YonuBul(enYakin);
        }

        return 0;
    }

    // Bulunan söz kârsa 1, zararsa -1 döner.
    private static int YonuBul(Match eslesme) => eslesme.Groups["kar"].Success ? 1 : -1;

    // Kâr ve zarar anlatan sözler. "Karşı", "eksik" ve "düşük" gibi benzerleri dışarıda kalır.
    private const string Yonler = @"\b(?:(?<kar>kâr\w*|kar(?:da|dan|la|lı|ı|ın|ını|ınız)?\b|kazan\w*)"
        + @"|(?<zarar>zarar\w*|kayb\w*|kayıp\w*|eksi(?!k)\w*|gerile\w*|düş(?!ük|ün)\w*|azal\w*))";

    // Türkçe sayı biçimi, örneğin 12, 46,1 veya 227.939,89. İşareti ve birimi de alınır.
    [GeneratedRegex(@"(?:(?<!\d)(?<isaret>[-−–+]))?(?:(?<yuzde>%\s?|\byüzde\s+)|(?<tutar>₺\s?))?(?:(?<!\d)(?<isaret>[-−–+]))?"
        + @"(?<sayi>\d{1,3}(?:\.\d{3})+(?:,\d+)?|\d+(?:,\d+)?)"
        + @"(?:\s*(?:(?<tutar>TL\b|₺|lira)|(?<yuzde>%(?!\d))|(?<puan>puan)))?", RegexOptions.IgnoreCase)]
    private static partial Regex SayiDeseni();

    // Sayıdan hemen sonra gelen yön. Araya yalnızca ek ve "net", "tutarında" gibi sözler girebilir.
    [GeneratedRegex(@"^\w*(?:['’]\w+)?\s*(?:\([^)]*\)\s*)?(?:(?:net|toplam|tutarında|civarında|kadar|oranında|bir)\s+)*" + Yonler, RegexOptions.IgnoreCase)]
    private static partial Regex SonraDeseni();

    // Sayıdan hemen önce gelen yön, örneğin "kârın yaklaşık".
    [GeneratedRegex(@"\b(?:(?<kar>k[âa]r|kazanc|kazanç)|(?<zarar>zarar|kayb|kayıp))(?:ı|ın|ınız)?:?\s+(?:(?:ise|toplam|yaklaşık|net)\s+)*\(?$", RegexOptions.IgnoreCase)]
    private static partial Regex OnceDeseni();

    // Yazının herhangi bir yerindeki yön.
    [GeneratedRegex(Yonler, RegexOptions.IgnoreCase)]
    private static partial Regex YonDeseni();

    // Cümlecikleri ayıran yerler. Sayının içindeki virgül ve nokta ayraç sayılmaz.
    [GeneratedRegex(@"[,;.!?]\s|\n|\s(?:ve|ise|ama|ancak|iken)\s", RegexOptions.IgnoreCase)]
    private static partial Regex CumlecikAyraci();

    // Cümleleri ayıran yerler.
    [GeneratedRegex(@"[;.!?]\s|\n")]
    private static partial Regex CumleAyraci();
}
