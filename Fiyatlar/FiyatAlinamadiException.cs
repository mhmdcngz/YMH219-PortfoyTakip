namespace PortfoyTakip.Fiyatlar;

// Bir kaynaktan fiyat alınamadığında oluşan hata.
public class FiyatAlinamadiException : Exception
{
    // Kullanıcıya gösterilecek mesajı ve asıl hatayı saklar.
    public FiyatAlinamadiException(string mesaj, Exception? asilHata = null) : base(mesaj, asilHata) { }
}
