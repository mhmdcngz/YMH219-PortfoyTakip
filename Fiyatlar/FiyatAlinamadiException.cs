namespace PortfoyTakip.Fiyatlar;

// Bir kaynaktan fiyat alınamadığında oluşan hata.
public class FiyatAlinamadiException : Exception
{
    // Kullanıcıya gösterilecek mesajı ve asıl hatayı saklar.
    public FiyatAlinamadiException(string mesaj, Exception? asilHata = null, bool bulunamadi = false) : base(mesaj, asilHata)
    {
        Bulunamadi = bulunamadi;
    }

    // Kaynağa ulaşıldı ama istenen adreste fiyat yok muydu?
    public bool Bulunamadi { get; }
}
