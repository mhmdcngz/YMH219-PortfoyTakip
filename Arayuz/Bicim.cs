namespace PortfoyTakip.Arayuz;

// Sayıların ekranda hep aynı biçimde görünmesini sağlar.
public static class Bicim
{
    // Tutar, örneğin 1.234,50 TL.
    public static string Tutar(decimal tutar) => $"{tutar:N2} TL";

    // Birim fiyat. Çok küçük fiyatlarda sıfırdan sonraki basamaklar da görünür, örneğin 0,0001675.
    public static string Fiyat(decimal fiyat) => fiyat < 1 ? $"{fiyat:0.00######}" : $"{fiyat:N2}";

    // İşaretli tutar, örneğin +1.234,50.
    public static string Isaretli(decimal tutar) => $"{tutar:+#,0.00;-#,0.00;0.00}";

    // İşaretli yüzde, örneğin +%5,77.
    public static string Yuzde(decimal yuzde) =>
        $"{(yuzde > 0 ? "+" : yuzde < 0 ? "-" : "")}%{Math.Abs(yuzde):N2}";

    // Miktar ve birim, örneğin 0,005 BTC. Gereksiz sıfırlar gösterilmez.
    public static string Miktar(decimal miktar, string birim) => $"{miktar:#,0.########} {birim}";
}
