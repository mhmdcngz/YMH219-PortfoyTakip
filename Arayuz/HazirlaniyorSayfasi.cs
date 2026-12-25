namespace PortfoyTakip.Arayuz;

// Henüz yapılmamış sayfaların yerinde görünür.
public class HazirlaniyorSayfasi : UserControl
{
    // Sayfanın adını ortaya yazar.
    public HazirlaniyorSayfasi(string sayfaAdi)
    {
        BackColor = Tema.Secili.Zemin;
        Label yazi = Kontroller.Yazi($"{sayfaAdi} sayfası hazırlanıyor.", 14, Tema.Secili.SolukYazi);
        yazi.Dock = DockStyle.Fill;
        yazi.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(yazi);
    }
}
