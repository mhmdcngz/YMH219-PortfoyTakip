using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Arayuz;

// Türlerin hedef paylarının girildiği pencere.
public class HedefPenceresi : XtraForm
{
    // Her türün yüzde kutusu.
    private readonly Dictionary<string, SpinEdit> _kutular = [];

    // Toplam ve hata yazıları.
    private readonly Label _toplam = Kontroller.Yazi("", 13, Tema.Secili.Yazi, kalin: true);
    private readonly Label _hata = Kontroller.Yazi("", 10, Tema.Secili.Zarar);

    // Düğmeler.
    private readonly SimpleButton _kaydet = Kontroller.Dugme("Kaydet", 120, onemli: true);
    private readonly SimpleButton _kaldir = Kontroller.Dugme("Hedefi Kaldır", 120);
    private readonly SimpleButton _vazgec = Kontroller.Dugme("Vazgeç", 90);

    // Kaydetme işini ana pencere yapar. Sorun varsa hata mesajı, yoksa null döner.
    private readonly Func<IReadOnlyDictionary<string, decimal>, Task<string?>> _kaydetmeIsi;

    // Kayıt sürerken pencerenin kapanmasını engeller.
    private bool _kaydediliyor;

    // Pencereyi portföyün şu anki payları ve varsa hedefleriyle oluşturur.
    public HedefPenceresi(Portfoy portfoy, Func<IReadOnlyDictionary<string, decimal>, Task<string?>> kaydetmeIsi)
    {
        _kaydetmeIsi = kaydetmeIsi;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Hedef Dağılım";
        ClientSize = new Size(440, 424);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        Appearance.BackColor = Tema.Secili.Kart;
        Appearance.Options.UseBackColor = true;

        Controls.Add(IcerikOlustur(portfoy));
        AcceptButton = _kaydet;
        CancelButton = _vazgec;
        _kaldir.Enabled = portfoy.Hedefler.Count > 0;
        ToplamiYaz();

        _kaydet.Click += async (_, _) => await KaydetAsync(_kutular.ToDictionary(k => k.Key, k => k.Value.Value));
        _kaldir.Click += async (_, _) => await KaydetAsync(_kutular.ToDictionary(k => k.Key, _ => 0m));
        _vazgec.Click += (_, _) => Close();
    }

    // Kayıt bitmeden pencere kapanmaz.
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        e.Cancel = _kaydediliyor;
        base.OnFormClosing(e);
    }

    // Kutulardaki yüzdelerin toplamını yazar. Toplam 100 değilse kırmızı görünür.
    private void ToplamiYaz()
    {
        decimal toplam = _kutular.Values.Sum(k => k.Value);
        _toplam.Text = $"%{toplam:0.##}";
        _toplam.ForeColor = toplam == 100 ? Tema.Secili.Kar : Tema.Secili.Zarar;
    }

    // Hedefleri kaydeder. Hata varsa pencere açık kalır.
    private async Task KaydetAsync(IReadOnlyDictionary<string, decimal> yuzdeler)
    {
        bool kaldiriliyor = yuzdeler.Values.All(y => y == 0);
        if (kaldiriliyor && !_kaldir.Enabled)
        {
            _hata.Text = "Önce hedef yüzdelerini yaz.";
            return;
        }

        _kaydediliyor = true;
        _kaydet.Enabled = _vazgec.Enabled = false;
        string? hata = await _kaydetmeIsi(yuzdeler);
        _kaydediliyor = false;
        _kaydet.Enabled = _vazgec.Enabled = true;

        if (hata is null)
            DialogResult = DialogResult.OK;
        else
            _hata.Text = hata;
    }

    // Her tür için adını, şu anki payını ve hedef kutusunu alt alta yerleştirir.
    private TableLayoutPanel IcerikOlustur(Portfoy portfoy)
    {
        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(24, 16, 24, 16) };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        // Başlık satırı.
        SatirEkle(icerik, 34, Kontroller.Yazi("Tür", 10, Tema.Secili.SolukYazi),
            Kontroller.Yazi("Şu an", 10, Tema.Secili.SolukYazi), Kontroller.Yazi("Hedef (%)", 10, Tema.Secili.SolukYazi));

        IReadOnlyList<TurDurumu> dagilim = new PortfoyOzeti(portfoy).Dagilim;
        foreach (string tur in VarlikKatalogu.Turler)
        {
            var kutu = new SpinEdit();
            kutu.Properties.MinValue = 0;
            kutu.Properties.MaxValue = 100;
            kutu.Properties.EditValueChangedFiringMode = EditValueChangedFiringMode.Default;
            kutu.Value = portfoy.Hedefler.FirstOrDefault(h => h.VarlikTuru == tur)?.Yuzde ?? 0;
            kutu.EditValueChanged += (_, _) => ToplamiYaz();
            _kutular[tur] = kutu;

            decimal pay = dagilim.FirstOrDefault(d => d.Tur == tur)?.Pay ?? 0;
            SatirEkle(icerik, 46, Kontroller.Yazi(tur, 11.5f, Tema.Secili.Yazi, kalin: true),
                Kontroller.Yazi($"%{pay:N1}", 11, Tema.Secili.Yazi), kutu);
        }

        SatirEkle(icerik, 42, Kontroller.Yazi("Toplam", 11.5f, Tema.Secili.Yazi, kalin: true), new Label(), _toplam);

        // Hata yazısı ve düğmeler bütün sütunları kaplar.
        _hata.Dock = DockStyle.Fill;
        _hata.AutoEllipsis = false;
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.Controls.Add(_hata, 0, icerik.RowStyles.Count - 1);
        icerik.SetColumnSpan(_hata, 3);

        // Pencerenin zemini kart renginde olduğu için bu düğmeler biraz koyu durur.
        _kaldir.Appearance.BackColor = _vazgec.Appearance.BackColor = Tema.Secili.Zemin;
        _kaydet.Margin = Padding.Empty;
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        dugmeler.Controls.Add(_kaydet);
        dugmeler.Controls.Add(_vazgec);
        dugmeler.Controls.Add(_kaldir);
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        icerik.Controls.Add(dugmeler, 0, icerik.RowStyles.Count - 1);
        icerik.SetColumnSpan(dugmeler, 3);
        icerik.RowCount = icerik.RowStyles.Count;
        return icerik;
    }

    // Yerleşime üç hücreli bir satır ekler.
    private static void SatirEkle(TableLayoutPanel icerik, int yukseklik, params Control[] hucreler)
    {
        int satir = icerik.RowStyles.Count;
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik));
        for (int sutun = 0; sutun < hucreler.Length; sutun++)
        {
            Control hucre = hucreler[sutun];
            hucre.Margin = Padding.Empty;
            if (hucre is BaseEdit)
                hucre.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            else
                hucre.Dock = DockStyle.Fill;
            icerik.Controls.Add(hucre, sutun, satir);
        }
    }
}
