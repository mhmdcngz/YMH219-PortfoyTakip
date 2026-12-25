namespace PortfoyTakip.Portfoyler;

// Kullanıcının bir varlık türü için koyduğu hedef pay, örneğin altın %40.
public class HedefDagilim
{
    // EF Core kayıtları veritabanından okurken bu kurucuyu kullanır.
    private HedefDagilim() { }

    // Hedefler tek tek değil, toplamı kontrol edilerek Portfoy.HedefleriBelirle ile oluşturulur.
    internal HedefDagilim(Portfoy portfoy, string varlikTuru, decimal yuzde)
    {
        Portfoy = portfoy;
        VarlikTuru = varlikTuru;
        Yuzde = yuzde;
    }

    // Veritabanındaki kayıt numarası.
    public int Id { get; private set; }

    // Hedefin ait olduğu portföyün numarası.
    public int PortfoyId { get; private set; }

    // Hedefin ait olduğu portföy.
    public Portfoy Portfoy { get; private set; } = null!;

    // Hedefin konduğu varlık türü, örneğin "Altın".
    public string VarlikTuru { get; private set; } = "";

    // Bu türün portföyde olması istenen payı, 0 ile 100 arası.
    public decimal Yuzde { get; private set; }

    // Hedefi değiştirir. Değer Portfoy.HedefleriBelirle içinde kontrol edilmiştir.
    internal void YuzdeDegistir(decimal yuzde) => Yuzde = yuzde;
}
