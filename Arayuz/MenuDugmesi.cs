using System.Drawing.Drawing2D;

namespace PortfoyTakip.Arayuz;

// Sol menüdeki simgeli düğme.
public class MenuDugmesi : Button
{
    // Düğmenin yazısı.
    private readonly string _ad;

    // Düğmenin simgesi.
    private readonly string _simge;

    // Bu düğmenin sayfası mı açık?
    private readonly bool _secili;

    // Fare düğmenin üstünde mi?
    private bool _uzerinde;

    // Düğmeyi yazısı ve simgesiyle oluşturur.
    public MenuDugmesi(string ad, string simge, bool secili)
    {
        _ad = ad;
        _simge = simge;
        _secili = secili;
        AccessibleName = ad;
        Height = 48;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    // Fare gelince düğme vurgulanır.
    protected override void OnMouseEnter(EventArgs e)
    {
        _uzerinde = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    // Fare ayrılınca vurgu kalkar.
    protected override void OnMouseLeave(EventArgs e)
    {
        _uzerinde = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    // Düğmeyi çizer. Açık sayfa, fare veya klavyeyle seçilen düğme dolgulu görünür.
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics cizim = e.Graphics;
        cizim.Clear(Tema.Secili.Menu);
        cizim.SmoothingMode = SmoothingMode.AntiAlias;

        if (_secili || _uzerinde || Focused)
        {
            int bosluk = LogicalToDeviceUnits(3);
            var alan = new RectangleF(0, bosluk, Width - 1, Height - 2 * bosluk);
            using GraphicsPath yol = Kart.YuvarlakKutu(alan, LogicalToDeviceUnits(10));
            using var dolgu = new SolidBrush(_secili ? Color.FromArgb(48, 68, 120) : Color.FromArgb(30, 42, 70));
            cizim.FillPath(dolgu, yol);
        }

        Color renk = _secili ? Color.White : Color.FromArgb(200, 209, 226);
        using var simgeFontu = new Font("Segoe MDL2 Assets", 12);
        using var yaziFontu = new Font(_secili ? "Segoe UI Semibold" : "Segoe UI", 11);
        const TextFormatFlags hiza = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(cizim, _simge, simgeFontu, new Rectangle(LogicalToDeviceUnits(12), 0, LogicalToDeviceUnits(30), Height), renk, hiza);
        TextRenderer.DrawText(cizim, _ad, yaziFontu, new Rectangle(LogicalToDeviceUnits(44), 0, Width - LogicalToDeviceUnits(44), Height), renk, hiza);
    }
}
