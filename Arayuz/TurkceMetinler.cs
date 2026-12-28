using DevExpress.XtraEditors.Controls;

namespace PortfoyTakip.Arayuz;

// DevExpress pencerelerindeki İngilizce yazıları Türkçeye çevirir.
public class TurkceMetinler : Localizer
{
    // Bilinen yazıların Türkçesini, diğerlerinin kendisini döndürür.
    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "Vazgeç",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.OK => "Tamam",
        StringId.Cancel => "Vazgeç",
        StringId.FilterShowAll => "(Tümü)",
        StringId.DateEditToday => "Bugün",
        StringId.DateEditClear => "Temizle",
        _ => base.GetLocalizedString(id)
    };
}
