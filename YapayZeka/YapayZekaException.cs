namespace PortfoyTakip.YapayZeka;

// Yapay zeka servisinden cevap alınamadığında oluşan hata.
public class YapayZekaException : Exception
{
    // Kullanıcıya gösterilecek mesajı ve asıl hatayı saklar.
    public YapayZekaException(string mesaj, Exception? asilHata = null) : base(mesaj, asilHata) { }
}
