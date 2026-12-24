using System.IO;

namespace PortfoyTakip.Veri;

// Parola gibi gizli bilgileri .env dosyasından okur.
public static class EnvDosyasi
{
    // Verilen addaki değeri döndürür, örneğin "SA_PAROLA".
    public static string Oku(string ad)
    {
        // Dosya, derleme sırasında programın yanına kopyalanır.
        string yol = Path.Combine(AppContext.BaseDirectory, ".env");
        if (!File.Exists(yol))
            throw new InvalidOperationException(".env dosyası bulunamadı. .env.example dosyasını .env adıyla kopyalayıp doldurun.");

        foreach (string satir in File.ReadAllLines(yol))
        {
            // Satır "AD=değer" biçimindedir, yalnızca ilk eşittir işaretinden bölünür.
            string[] parcalar = satir.Split('=', 2);
            if (parcalar.Length == 2 && parcalar[0].Trim() == ad && parcalar[1].Trim().Length > 0)
                return parcalar[1].Trim();
        }

        throw new InvalidOperationException($".env dosyasında {ad} değeri boş ya da yok.");
    }
}
