using System.Drawing.Drawing2D;

namespace PortfoyTakip.Arayuz;

// Köşeleri yuvarlak kutu. Ekrandaki bütün kartlar bundan türer.
public class Kart : Panel
{
    // Köşelerin yuvarlaklığı.
    private const int Yuvarlaklik = 14;

    // Kutunun içinin rengi. Köşelerin dışında BackColor görünür.
    private readonly Color _kartRengi;

    // Kutuyu verilen renkle oluşturur. Renk verilmezse temanın kart rengi kullanılır.
    public Kart(Color? renk = null)
    {
        // Titremeyi önlemek için çift tamponlu çizim kullanılır.
        DoubleBuffered = true;
        ResizeRedraw = true;
        Dock = DockStyle.Fill;
        BackColor = Tema.Secili.Zemin;
        _kartRengi = renk ?? Tema.Secili.Kart;
    }

    // Yuvarlak köşeli dikdörtgenin çizgisini hazırlar.
    public static GraphicsPath YuvarlakKutu(RectangleF alan, float yaricap)
    {
        float cap = Math.Min(yaricap * 2, Math.Min(alan.Width, alan.Height));
        var yol = new GraphicsPath();
        yol.AddArc(alan.X, alan.Y, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Y, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.X, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    // Kutuyu çizer.
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width > 1 && Height > 1)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using GraphicsPath yol = YuvarlakKutu(new RectangleF(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(Yuvarlaklik));
            using var firca = new SolidBrush(_kartRengi);
            e.Graphics.FillPath(firca, yol);
        }

        base.OnPaint(e);
    }
}
