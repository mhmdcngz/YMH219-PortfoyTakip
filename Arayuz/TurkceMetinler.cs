using DevExpress.XtraEditors.Controls;

namespace PortfoyTakip.Arayuz;

// DevExpress pencerelerindeki İngilizce düğme yazılarını Türkçeye çevirir.
public class TurkceMetinler : Localizer
{
    // Bilinen yazıların Türkçesini, diğerlerinin kendisini döndürür.
    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "Vazgeç",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        _ => base.GetLocalizedString(id)
    };
}
