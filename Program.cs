using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PortfoyTakip.Arayuz;
using PortfoyTakip.Veri;
using PortfoyTakip.YapayZeka;

namespace PortfoyTakip;

// Programın başladığı yer.
static class Program
{
    // Dil, yazı tipi ve temayı ayarlayıp ana pencereyi açar.
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Sayılar ve tarihler her bilgisayarda Türkçe biçimde görünür.
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = turkce;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = turkce;

        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 10.5f);
        Localizer.Active = new TurkceMetinler();
        Tema.Yukle();
        Application.Run(new AnaForm(new PortfoyServisi(), new GeminiServisi()));
    }
}
