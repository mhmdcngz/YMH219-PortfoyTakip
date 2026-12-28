using System.Text.RegularExpressions;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Mask;
using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;
using PortfoyTakip.Veri;
using PortfoyTakip.YapayZeka;

namespace PortfoyTakip.Arayuz;

// Yeni işlem eklemek ve kayıtlı işlemi düzenlemek için kullanılan pencere.
public class IslemPenceresi : XtraForm
{
    // Girişler.
    private readonly ComboBoxEdit _tur = new();
    private readonly ComboBoxEdit _varlik = new();
    private readonly RadioGroup _yon = new();
    private readonly SpinEdit _miktar = new();
    private readonly SpinEdit _fiyat = new();
    private readonly DateEdit _tarih = new();

    // Bilgi ve hata yazıları.
    private readonly Label _varlikBilgisi = Kontroller.Yazi("", 10, Tema.Secili.SolukYazi);
    private readonly Label _tutar = Kontroller.Yazi("0,00 TL", 15, Tema.Secili.Yazi, kalin: true);
    private readonly Label _not = Kontroller.Yazi("", 10.5f, Tema.Vurgu, kalin: true);
    private readonly Label _hata = Kontroller.Yazi("", 10, Tema.Secili.Zarar);

    // Düğmeler.
    private readonly SimpleButton _kaydet = Kontroller.Dugme("Kaydet", 130, onemli: true);
    private readonly SimpleButton _vazgec = Kontroller.Dugme("Vazgeç", 100);

    // Bütün kutuların ve düğmelerin durduğu alan. Kayıt sürerken kilitlenir.
    private readonly TableLayoutPanel _icerik;

    // İşlemin ekleneceği portföy ve varlık bilgilerini veren servis.
    private readonly Portfoy _portfoy;
    private readonly PortfoyServisi _servis;

    // Kaydetme işini ana pencere yapar. Sorun varsa hata mesajı, yoksa null döner.
    private readonly Func<Varlik, IslemBilgisi, Task<string?>> _kaydetmeIsi;

    // Düzenlenen işlem. Yeni işlemde null olur.
    private readonly Islem? _duzenlenen;

    // Seçilen ve fiyatı alınan varlık.
    private Varlik? _seciliVarlik;

    // Pencerenin fiyat kutusuna yazdığı son öneri. Kullanıcının yazdığı fiyat bununla ayırt edilir.
    private decimal _onerilenFiyat;

    // Eldekinin hepsini miktar kutusuna yazan düğme.
    private readonly EditorButton _tumu = new(ButtonPredefines.Glyph) { Caption = "Tümü", Visible = false };

    // Geçmiş bir tarih seçildiyse o günün fiyatı. Bugün seçiliyse veya fiyat bulunamadıysa null olur.
    private FiyatBilgisi? _gecmisFiyat;

    // Geçmiş fiyat neden yazılamadı? Sorun yoksa boş kalır.
    private string _gecmisFiyatNotu = "";

    // Fiyatı en son istenen varlık ve gün. Aynı fiyat ikinci kez istenmez.
    private (Varlik? Varlik, DateTime Gun) _fiyatIstegi;

    // Süren fiyat isteği. Kaydetmeden önce bitmesi beklenir.
    private Task _fiyatIsi = Task.CompletedTask;

    // "Tümü" düğmesinin en son yazdığı miktar. Düğmeye basılmadıysa null olur.
    private decimal? _tumuMiktari;

    // Kayıt sürerken pencerenin kapanmasını engeller.
    private bool _kaydediliyor;

    // Pencereyi oluşturur. Düzenlenecek işlem verilirse bilgileri doldurulur.
    public IslemPenceresi(Portfoy portfoy, PortfoyServisi servis,
        Func<Varlik, IslemBilgisi, Task<string?>> kaydetmeIsi, Islem? duzenlenen = null)
    {
        _portfoy = portfoy;
        _servis = servis;
        _kaydetmeIsi = kaydetmeIsi;
        _duzenlenen = duzenlenen;

        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = duzenlenen is null ? "İşlem Ekle" : "İşlemi Düzenle";
        ClientSize = new Size(500, 548);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        BackColor = Tema.Secili.Kart;
        Appearance.BackColor = Tema.Secili.Kart;
        Appearance.Options.UseBackColor = true;

        GirisleriHazirla();
        _icerik = IcerikOlustur();
        Controls.Add(_icerik);
        AcceptButton = _kaydet;
        CancelButton = _vazgec;
        BilgileriDoldur();
        OlaylariBagla();
    }

    // Pencereyi belli bir varlık ve işlem türüyle hazır açar. Kullanıcı yalnızca miktarı yazar.
    public void VarlikHazirla(Varlik varlik, IslemTuru tur)
    {
        _tur.EditValue = varlik.Tur;
        VarligiSabitle(varlik);
        _yon.EditValue = tur;
        _ = FiyatiHazirlaAsync();
        Shown += (_, _) => _miktar.Focus();
    }

    // Yapay zekanın cümleden çıkardığı bilgilerle kutuları doldurur. Kullanıcı hepsini değiştirebilir.
    public void CumledenDoldur(CozulenIslem cozulen)
    {
        string not = "Yapay zeka doldurdu, kaydetmeden önce kontrol et.";
        _tur.EditValue = cozulen.Tur;
        _yon.EditValue = cozulen.Yon;
        if (cozulen.Tarih > DateTime.Today)
            not += " Tarih gelecekte olduğu için bugün seçildi.";
        else
            _tarih.DateTime = cozulen.Tarih ?? DateTime.Today;

        // Listede olmayan sembol yalnızca hisse ve kriptoda yazılabilir, orada da fiyat kaynağından kontrol edilir.
        VarlikSecenegi? secenek = _varlik.Properties.Items.OfType<VarlikSecenegi>().FirstOrDefault(s => s.Sembol == cozulen.Sembol);
        if (secenek is not null)
            _varlik.EditValue = secenek;
        else if (VarlikKatalogu.SembolYazilabilir(cozulen.Tur))
            _varlik.EditValue = cozulen.Sembol;
        else
            not += $" {cozulen.Sembol} listede yok, varlığı sen seç.";

        _miktar.Value = cozulen.Miktar ?? 0;
        _fiyat.Value = cozulen.BirimFiyat ?? 0;

        // Toplam tutar ve miktar söylendiyse birim fiyatı biz hesaplarız.
        if (cozulen is { BirimFiyat: null, ToplamTutar: > 0, Miktar: > 0 })
            _fiyat.Value = decimal.Round(cozulen.ToplamTutar.Value / cozulen.Miktar.Value, 8);

        NotGoster(not);
        Shown += async (_, _) => await CumleyiTamamlaAsync(cozulen);
    }

    // Fiyat veya eldeki miktar bilinmeden doldurulamayan yerleri, varlık hazırlandıktan sonra doldurur.
    private async Task CumleyiTamamlaAsync(CozulenIslem cozulen)
    {
        if (!await VarligiGetirAsync() || IsDisposed || _seciliVarlik is not Varlik varlik || _miktar.Value != 0)
            return;

        if (cozulen.Tumu && cozulen.Yon == IslemTuru.Satis)
        {
            TumunuYaz();
        }
        else if (cozulen.ToplamTutar is > 0 && _fiyat.Value > 0)
        {
            _miktar.Value = varlik.TutardanMiktar(cozulen.ToplamTutar.Value, _fiyat.Value);
            NotGoster($"{Bicim.Tutar(cozulen.ToplamTutar.Value)} ile alınabilen miktar hesaplandı, kaydetmeden önce kontrol et.");
        }
    }

    // Pencerenin üstünde bilgi notu gösterir. Not için yer yoksa pencere biraz uzatılır.
    private void NotGoster(string not)
    {
        if (_not.Text.Length == 0)
        {
            int yukseklik = LogicalToDeviceUnits(46);
            ((TableLayoutPanel)_not.Parent!).RowStyles[0].Height = yukseklik;
            Height += yukseklik;
        }

        _not.Text = not;
    }

    // Varlığı seçer ve değiştirilmesini engeller.
    private void VarligiSabitle(Varlik varlik)
    {
        _seciliVarlik = varlik;
        _varlik.EditValue = new VarlikSecenegi(varlik.Tur, varlik.Sembol, varlik.Ad);
        _tur.Enabled = _varlik.Enabled = false;
    }

    // Kayıt bitmeden pencere kapanmaz.
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        e.Cancel = _kaydediliyor;
        base.OnFormClosing(e);
    }

    // Kutuların kurallarını belirler.
    private void GirisleriHazirla()
    {
        _tur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _tur.Properties.Items.AddRange(VarlikKatalogu.Turler.ToArray());
        _varlik.Properties.DropDownRows = 12;

        _yon.Properties.Items.Add(new RadioGroupItem(IslemTuru.Alis, "Alış"));
        _yon.Properties.Items.Add(new RadioGroupItem(IslemTuru.Satis, "Satış"));
        _yon.Properties.BorderStyle = BorderStyles.NoBorder;
        _yon.Properties.Appearance.BackColor = Color.Transparent;

        // Miktar ve fiyatta virgülden sonra en fazla 8 basamak yazılabilir, eksi sayı yazılamaz.
        foreach (SpinEdit kutu in new[] { _miktar, _fiyat })
        {
            kutu.Properties.Mask.MaskType = MaskType.Numeric;
            kutu.Properties.Mask.EditMask = "#,###,###,##0.########";
            kutu.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            kutu.Properties.DisplayFormat.FormatString = "#,##0.########";
            kutu.Properties.MinValue = 0;
            kutu.Properties.MaxValue = 9_999_999_999;
            kutu.Properties.Buttons[0].Visible = false;

            // Toplam tutar beklemeden, yazarken değişsin.
            kutu.Properties.EditValueChangedFiringMode = EditValueChangedFiringMode.Default;
        }

        // "Tümü" sayıyla karışmasın diye kutunun solunda ve mavi durur.
        _tumu.IsLeft = true;
        _tumu.Appearance.ForeColor = Tema.Vurgu;
        _tumu.Appearance.Options.UseForeColor = true;
        _miktar.Properties.Buttons.Add(_tumu);

        // Pencerenin zemini beyaz olduğu için bu düğme biraz koyu durur.
        _vazgec.Appearance.BackColor = Tema.Secili.Zemin;

        // Gelecek tarih seçilemez.
        _tarih.Properties.MaxValue = DateTime.Today;
        _tarih.Properties.AllowNullInput = DefaultBoolean.False;
    }

    // Yeni işlemde boş, düzenlemede kayıtlı bilgilerle açılır.
    private void BilgileriDoldur()
    {
        _tur.EditValue = _duzenlenen?.Varlik.Tur ?? VarlikKatalogu.Turler[0];
        VarlikListesiniDoldur();
        _yon.EditValue = _duzenlenen?.Tur ?? IslemTuru.Alis;
        _tarih.DateTime = _duzenlenen?.Tarih ?? DateTime.Today;
        if (_duzenlenen is null)
            return;

        // Düzenlemede varlık değişmez.
        VarligiSabitle(_duzenlenen.Varlik);
        _miktar.Value = _duzenlenen.Miktar;
        _fiyat.Value = _duzenlenen.BirimFiyat;
        VarlikBilgisiniYaz();
        TutariYaz();
    }

    // Kutular değiştikçe yapılacak işleri bağlar.
    private void OlaylariBagla()
    {
        _tur.SelectedIndexChanged += (_, _) =>
        {
            VarlikSeciminiKaldir();
            VarlikListesiniDoldur();
            VarlikBilgisiniYaz();
        };

        // Varlık listeden seçilince veya yazılıp kutudan çıkılınca fiyatı alınır.
        _varlik.Closed += async (_, _) => await VarligiGetirAsync();
        _varlik.Leave += async (_, _) => await VarligiGetirAsync();
        _yon.SelectedIndexChanged += (_, _) =>
        {
            // Satış için yazılan "Tümü" miktarı alışta yanlışlıkla kalmasın.
            if (_miktar.Value == _tumuMiktari)
                _miktar.Value = 0;
            FiyatOner();
            VarlikBilgisiniYaz();
        };
        // Tarih değişince o günün fiyatı önerilir.
        _tarih.EditValueChanged += async (_, _) => await FiyatiHazirlaAsync();
        _miktar.EditValueChanged += (_, _) => TutariYaz();
        _miktar.ButtonClick += (_, e) =>
        {
            if (e.Button == _tumu)
                TumunuYaz();
        };
        _fiyat.EditValueChanged += (_, _) => TutariYaz();
        _kaydet.Click += async (_, _) => await KaydetAsync();
        _vazgec.Click += (_, _) => Close();
    }

    // Eldekinin hepsini miktar kutusuna yazar.
    private void TumunuYaz()
    {
        if (_seciliVarlik is null)
            return;

        _tumuMiktari = EldekiMiktar(_seciliVarlik);
        _miktar.Value = _tumuMiktari.Value;
    }

    // Seçilen türün varlıklarını listeler. Hisse ve kriptoda sembol yazmaya da izin verir.
    private void VarlikListesiniDoldur()
    {
        string tur = (string)_tur.EditValue;
        bool yazilabilir = VarlikKatalogu.SembolYazilabilir(tur);
        _varlik.EditValue = null;
        _varlik.Properties.Items.Clear();
        _varlik.Properties.Items.AddRange(_servis.SecenekleriGetir(tur).ToArray());
        _varlik.Properties.TextEditStyle = yazilabilir ? TextEditStyles.Standard : TextEditStyles.DisableTextEditor;
        _varlik.Properties.NullValuePrompt = yazilabilir ? "Listeden seç ya da sembolünü yaz" : "Listeden seç";
    }

    // Kutudaki seçimi veya yazıyı varlık seçeneğine çevirir. Geçersizse null döner.
    private VarlikSecenegi? SecenegiOku()
    {
        if (_varlik.EditValue is VarlikSecenegi secenek)
            return secenek;

        // Türkçe klavyeyle yazılan ı ve İ harfleri sembolde I olur.
        string yazi = _varlik.Text.Trim();
        string sembol = yazi.Replace('ı', 'I').Replace('İ', 'I').ToUpperInvariant();
        VarlikSecenegi? listedeki = _varlik.Properties.Items.OfType<VarlikSecenegi>()
            .FirstOrDefault(s => s.Sembol == sembol || s.ToString() == yazi);
        if (listedeki is not null)
            return listedeki;

        string tur = (string)_tur.EditValue;
        return VarlikKatalogu.SembolYazilabilir(tur) && Regex.IsMatch(sembol, "^[A-Z0-9]{2,12}$")
            ? new VarlikSecenegi(tur, sembol, sembol)
            : null;
    }

    // Seçilen varlığı güncel fiyatıyla hazırlar. Başarılıysa true döner.
    private async Task<bool> VarligiGetirAsync()
    {
        if (_duzenlenen is not null)
            return true;

        VarlikSecenegi? secenek = SecenegiOku();
        if (secenek is null)
        {
            VarlikSeciminiKaldir();
            VarlikBilgisiniYaz();
            return false;
        }

        // Aynı varlık yeniden istenmez.
        if (_seciliVarlik?.Tur == secenek.Tur && _seciliVarlik.Sembol == secenek.Sembol)
            return true;

        VarlikSeciminiKaldir();
        _hata.Text = "";
        _varlikBilgisi.Text = "Güncel fiyat alınıyor...";
        try
        {
            Varlik varlik = await _servis.VarlikHazirlaAsync(secenek);

            // Beklerken pencere kapandıysa veya başka varlık seçildiyse sonuç kullanılmaz.
            if (IsDisposed || SecenegiOku() != secenek)
                return false;

            _seciliVarlik = varlik;
            await FiyatiHazirlaAsync();
            return true;
        }
        catch (InvalidOperationException hata)
        {
            if (!IsDisposed && SecenegiOku() == secenek)
            {
                _varlikBilgisi.Text = "";
                _hata.Text = hata.Message;
            }

            return false;
        }
    }

    // Varlık seçimini ve ona ait fiyat isteğini unutur.
    private void VarlikSeciminiKaldir()
    {
        _seciliVarlik = null;
        _fiyatIstegi = default;
    }

    // Seçili varlık ve tarih için fiyatı hazırlar. Düzenlenen işlemin kendi fiyatı değiştirilmez.
    private Task FiyatiHazirlaAsync()
    {
        if (_seciliVarlik is null || _duzenlenen is not null)
            return Task.CompletedTask;

        (Varlik Varlik, DateTime Gun) istek = (_seciliVarlik, _tarih.DateTime.Date);
        if (istek != _fiyatIstegi)
        {
            _fiyatIstegi = istek;
            _fiyatIsi = FiyatiGetirAsync(istek.Varlik, istek.Gun);
        }

        return _fiyatIsi;
    }

    // Bugün için canlı fiyatı, geçmiş gün için o günün fiyatını önerir.
    private async Task FiyatiGetirAsync(Varlik varlik, DateTime gun)
    {
        FiyatBilgisi? gecmis = null;
        string not = "";
        if (gun < DateTime.Today)
        {
            _varlikBilgisi.Text = $"{gun:dd.MM.yyyy} fiyatı alınıyor...";
            try
            {
                gecmis = await _servis.GecmisFiyatGetirAsync(varlik, gun);
                if (gecmis is null)
                    not = "Altının geçmiş fiyatı alınamıyor, o günkü fiyatı elle yaz";
            }
            catch (FiyatAlinamadiException hata)
            {
                // Hisse o gün borsada yoksa kaynak "bulunamadı" der, kullanıcıya tarih söylenir.
                not = hata.Bulunamadi ? $"{gun:dd.MM.yyyy} için fiyat bulunamadı, elle yaz" : $"{hata.Message} Elle yaz.";
            }
        }

        // Beklerken pencere kapandıysa veya başka varlık ya da tarih seçildiyse sonuç kullanılmaz.
        if (IsDisposed || _fiyatIstegi != (varlik, gun))
            return;

        _gecmisFiyat = gecmis;
        _gecmisFiyatNotu = not;
        FiyatOner();
        VarlikBilgisiniYaz();
    }

    // Seçili güne göre fiyatı fiyat kutusuna yazar. Kullanıcı kendi fiyatını yazdıysa dokunmaz.
    private void FiyatOner()
    {
        if (_duzenlenen is not null || (_fiyat.Value != 0 && _fiyat.Value != _onerilenFiyat))
            return;

        _onerilenFiyat = GecerliFiyat() ?? 0;
        _fiyat.Value = _onerilenFiyat;
    }

    // Seçili gün bugünden önce mi?
    private bool GecmisGun => _duzenlenen is null && _tarih.DateTime.Date < DateTime.Today;

    // Seçili işlem ve gün için geçerli fiyat. Döviz ve altın alırken satıcının satış fiyatı, satarken alış fiyatı geçerlidir.
    private decimal? GecerliFiyat()
    {
        bool alis = SeciliYon == IslemTuru.Alis;
        if (GecmisGun)
            return alis ? _gecmisFiyat?.Satis ?? _gecmisFiyat?.Alis : _gecmisFiyat?.Alis;

        return alis ? _seciliVarlik?.AlirkenFiyat : _seciliVarlik?.SonFiyat;
    }

    // Portföyde varlıktan kaç birim olduğu.
    private decimal EldekiMiktar(Varlik varlik) => _portfoy.PozisyonHesapla(varlik).Miktar;

    // Seçili işlem yönü.
    private IslemTuru SeciliYon => (IslemTuru)_yon.EditValue;

    // Varlığın altına eldeki miktarı ve güncel fiyatı yazar.
    private void VarlikBilgisiniYaz()
    {
        // "Tümü" yalnızca yeni satışta ve elde varlık varken görünür.
        decimal eldeki = _seciliVarlik is null ? 0 : EldekiMiktar(_seciliVarlik);
        _tumu.Visible = _duzenlenen is null && SeciliYon == IslemTuru.Satis && eldeki > 0;
        if (_seciliVarlik is not Varlik varlik)
        {
            _varlikBilgisi.Text = "";
            return;
        }

        string elde = Bicim.Miktar(eldeki, varlik.Birim);
        string fiyat = GecerliFiyat() switch
        {
            // Tatilde önceki iş gününün fiyatı geldiği için fiyatın ait olduğu gün de yazılır.
            decimal gunluk when GecmisGun => $"{_gecmisFiyat!.Tarih:dd.MM.yyyy} fiyatı: {Bicim.Fiyat(gunluk)} TL",
            decimal son => $"Son fiyat: {Bicim.Fiyat(son)} TL",
            _ when GecmisGun => _gecmisFiyatNotu,
            _ => "Fiyat alınamadı, elle yaz"
        };
        _varlikBilgisi.Text = $"Elinde {elde} var{Environment.NewLine}{fiyat}";
    }

    // Miktar ile fiyatın çarpımını yazar.
    private void TutariYaz() => _tutar.Text = Bicim.Tutar(_miktar.Value * _fiyat.Value);

    // Girişleri kontrol edip kaydeder. Hata varsa pencere açık kalır.
    private async Task KaydetAsync()
    {
        if (_kaydediliyor)
            return;

        // Kutular birlikte kilitlenir. Kilit açılınca her kutu önceki haline döner, sabitlenmiş varlık kapalı kalır.
        Control? odak = ActiveControl;
        _kaydediliyor = true;
        _icerik.Enabled = false;
        _hata.Text = "";
        try
        {
            string? hata = await DenetleVeKaydetAsync();
            _kaydediliyor = false;
            if (hata is null)
                DialogResult = DialogResult.OK;
            else
                _hata.Text = hata;
        }
        finally
        {
            _kaydediliyor = false;
            _icerik.Enabled = true;

            // Pencere açık kaldıysa kullanıcı kaldığı kutudan devam eder.
            if (DialogResult == DialogResult.None)
                odak?.Select();
        }
    }

    // Kaydetmeyi dener. Sorun varsa hata mesajı, yoksa null döner.
    private async Task<string?> DenetleVeKaydetAsync()
    {
        // Kaydedilecek bilgiler, kullanıcının Kaydet'e bastığı anda gördükleridir.
        IslemBilgisi gorulen = GirilenBilgi();
        if (!await VarligiGetirAsync() || _seciliVarlik is not Varlik varlik)
            return _hata.Text.Length > 0 ? _hata.Text : "Bir varlık seç.";

        try
        {
            // Miktar kuralı varlığa göre değişir, 1,5 adet hisse kabul edilmez.
            varlik.MiktarDogrula(gorulen.Miktar);
        }
        catch (ArgumentException hata)
        {
            return hata.Message;
        }

        // Varlık veya tarih yeni değiştiyse fiyatı beklenir. Bu sırada değişen bilgi kullanıcı görmeden kaydedilmez.
        await FiyatiHazirlaAsync();
        if (GirilenBilgi() != gorulen)
            return "Fiyat veya miktar yeni dolduruldu. Kontrol edip yeniden kaydet.";

        return await _kaydetmeIsi(varlik, gorulen);
    }

    // Kutularda o an yazan işlem bilgileri.
    private IslemBilgisi GirilenBilgi() => new(SeciliYon, _miktar.Value, _fiyat.Value, _tarih.DateTime.Date);

    // Kutuları etiketleriyle alt alta yerleştirir.
    private TableLayoutPanel IcerikOlustur()
    {
        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(24, 20, 24, 16) };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Not satırı kapalı başlar, yalnızca gerektiğinde açılır.
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _not.Dock = DockStyle.Fill;
        _not.Margin = Padding.Empty;
        _not.AutoEllipsis = false;
        icerik.Controls.Add(_not, 0, 0);
        icerik.SetColumnSpan(_not, 2);

        SatirEkle(icerik, "Tür", _tur, 48);
        SatirEkle(icerik, "Varlık", _varlik, 48);
        SatirEkle(icerik, "", _varlikBilgisi, 48);
        SatirEkle(icerik, "İşlem", _yon, 48);
        SatirEkle(icerik, "Miktar", _miktar, 48);
        SatirEkle(icerik, "Birim fiyat (TL)", _fiyat, 48);
        SatirEkle(icerik, "Tarih", _tarih, 48);
        SatirEkle(icerik, "Toplam", _tutar, 48);

        // Hata yazısı uzun olabileceği için iki sütunu da kaplar.
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _hata.Dock = DockStyle.Fill;
        _hata.AutoEllipsis = false;
        icerik.Controls.Add(_hata, 0, icerik.RowStyles.Count - 1);
        icerik.SetColumnSpan(_hata, 2);

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        _kaydet.Margin = Padding.Empty;
        dugmeler.Controls.Add(_kaydet);
        dugmeler.Controls.Add(_vazgec);
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        icerik.Controls.Add(dugmeler, 0, icerik.RowStyles.Count - 1);
        icerik.SetColumnSpan(dugmeler, 2);
        icerik.RowCount = icerik.RowStyles.Count;
        return icerik;
    }

    // Yerleşime etiketi ve kutusuyla bir satır ekler.
    private static void SatirEkle(TableLayoutPanel icerik, string etiket, Control kutu, int yukseklik)
    {
        int satir = icerik.RowStyles.Count;
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik));

        Label yazi = Kontroller.Yazi(etiket, 10.5f, Tema.Secili.SolukYazi);
        yazi.Dock = DockStyle.Fill;
        yazi.Margin = Padding.Empty;
        icerik.Controls.Add(yazi, 0, satir);

        // DevExpress kutuları satırın ortasında sabit yükseklikte durur, yazılar satırı doldurur.
        kutu.Margin = Padding.Empty;
        if (kutu is BaseEdit)
            kutu.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        else
            kutu.Dock = DockStyle.Fill;
        icerik.Controls.Add(kutu, 1, satir);
    }
}
