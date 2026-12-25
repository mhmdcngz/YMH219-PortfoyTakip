namespace PortfoyTakip.Varliklar;

// Listede hazır gelen yaygın varlıklar.
public static class VarlikKatalogu
{
    // Seçilebilen varlık türleri.
    public static IReadOnlyList<string> Turler { get; } = ["Hisse", "Altın", "Döviz", "Kripto"];

    // Listede olmayan bir sembol yalnızca hisse ve kriptoda yazılabilir.
    public static bool SembolYazilabilir(string tur) => tur is "Hisse" or "Kripto";

    // Hazır varlıklar.
    public static IReadOnlyList<VarlikSecenegi> Hepsi { get; } =
    [
        // Borsa İstanbul hisseleri.
        new("Hisse", "THYAO", "Türk Hava Yolları"),
        new("Hisse", "ASELS", "Aselsan"),
        new("Hisse", "GARAN", "Garanti BBVA"),
        new("Hisse", "AKBNK", "Akbank"),
        new("Hisse", "ISCTR", "İş Bankası (C)"),
        new("Hisse", "YKBNK", "Yapı Kredi"),
        new("Hisse", "HALKB", "Halkbank"),
        new("Hisse", "VAKBN", "VakıfBank"),
        new("Hisse", "KCHOL", "Koç Holding"),
        new("Hisse", "SAHOL", "Sabancı Holding"),
        new("Hisse", "SISE", "Şişecam"),
        new("Hisse", "EREGL", "Ereğli Demir Çelik"),
        new("Hisse", "KRDMD", "Kardemir (D)"),
        new("Hisse", "TUPRS", "Tüpraş"),
        new("Hisse", "PETKM", "Petkim"),
        new("Hisse", "SASA", "SASA Polyester"),
        new("Hisse", "BIMAS", "BİM Mağazalar"),
        new("Hisse", "MGROS", "Migros"),
        new("Hisse", "SOKM", "Şok Marketler"),
        new("Hisse", "TCELL", "Turkcell"),
        new("Hisse", "TTKOM", "Türk Telekom"),
        new("Hisse", "FROTO", "Ford Otosan"),
        new("Hisse", "TOASO", "Tofaş"),
        new("Hisse", "DOAS", "Doğuş Otomotiv"),
        new("Hisse", "ARCLK", "Arçelik"),
        new("Hisse", "VESTL", "Vestel"),
        new("Hisse", "PGSUS", "Pegasus"),
        new("Hisse", "TAVHL", "TAV Havalimanları"),
        new("Hisse", "EKGYO", "Emlak Konut GYO"),
        new("Hisse", "ENKAI", "Enka İnşaat"),
        new("Hisse", "HEKTS", "Hektaş"),
        new("Hisse", "GUBRF", "Gübre Fabrikaları"),
        new("Hisse", "ASTOR", "Astor Enerji"),
        new("Hisse", "ENJSA", "Enerjisa"),
        new("Hisse", "ULKER", "Ülker"),
        new("Hisse", "CCOLA", "Coca-Cola İçecek"),
        new("Hisse", "AEFES", "Anadolu Efes"),
        new("Hisse", "OYAKC", "Oyak Çimento"),
        new("Hisse", "KONTR", "Kontrolmatik"),
        new("Hisse", "MAVI", "Mavi Giyim"),

        // Altın türleri.
        new("Altın", "GRAM", "Gram Altın"),
        new("Altın", "CEYREK", "Çeyrek Altın"),

        // Kurları TCMB ile karşılaştırılmış dövizler.
        new("Döviz", "USD", "Amerikan Doları"),
        new("Döviz", "EUR", "Euro"),
        new("Döviz", "GBP", "İngiliz Sterlini"),
        new("Döviz", "CHF", "İsviçre Frangı"),
        new("Döviz", "SAR", "Suudi Arabistan Riyali"),
        new("Döviz", "AED", "BAE Dirhemi"),
        new("Döviz", "KWD", "Kuveyt Dinarı"),
        new("Döviz", "CAD", "Kanada Doları"),
        new("Döviz", "AUD", "Avustralya Doları"),
        new("Döviz", "JPY", "Japon Yeni"),
        new("Döviz", "CNY", "Çin Yuanı"),
        new("Döviz", "RUB", "Rus Rublesi"),
        new("Döviz", "SEK", "İsveç Kronu"),
        new("Döviz", "NOK", "Norveç Kronu"),
        new("Döviz", "DKK", "Danimarka Kronu"),
        new("Döviz", "AZN", "Azerbaycan Manatı"),
        new("Döviz", "RON", "Rumen Leyi"),

        // Binance'te TL karşılığı olan kriptolar.
        new("Kripto", "BTC", "Bitcoin"),
        new("Kripto", "ETH", "Ethereum"),
        new("Kripto", "BNB", "BNB"),
        new("Kripto", "SOL", "Solana"),
        new("Kripto", "XRP", "XRP"),
        new("Kripto", "ADA", "Cardano"),
        new("Kripto", "DOGE", "Dogecoin"),
        new("Kripto", "AVAX", "Avalanche"),
        new("Kripto", "DOT", "Polkadot"),
        new("Kripto", "LINK", "Chainlink"),
        new("Kripto", "LTC", "Litecoin"),
        new("Kripto", "TRX", "TRON"),
        new("Kripto", "SHIB", "Shiba Inu"),
        new("Kripto", "USDT", "Tether")
    ];
}
