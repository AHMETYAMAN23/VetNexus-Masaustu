using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace VetNexus.UI.Common;

/// <summary>DevExpress editörlerinin ve mesaj kutularının sık görünen metinleri. Diğerleri özgün diliyle kalır.</summary>
public sealed class TurkishLocalizer : Localizer
{
    public static void Register()
    {
        Active = new TurkishLocalizer();
        GridLocalizer.Active = new TurkishGridLocalizer();
    }

    public override string Language => "Türkçe";

    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "Vazgeç",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.DateEditToday => "Bugün",
        StringId.DateEditClear => "Temizle",
        StringId.OK => "Tamam",
        StringId.Cancel => "Vazgeç",
        StringId.TextEditMenuUndo => "Geri al",
        StringId.TextEditMenuCut => "Kes",
        StringId.TextEditMenuCopy => "Kopyala",
        StringId.TextEditMenuPaste => "Yapıştır",
        StringId.TextEditMenuDelete => "Sil",
        StringId.TextEditMenuSelectAll => "Tümünü seç",
        StringId.InvalidValueText => "Geçersiz değer",
        _ => base.GetLocalizedString(id)
    };
}

/// <summary>Listelerin başlık menüsü ve boş durum metinleri.</summary>
public sealed class TurkishGridLocalizer : GridLocalizer
{
    public override string Language => "Türkçe";

    public override string GetLocalizedString(GridStringId id) => id switch
    {
        GridStringId.GridGroupPanelText => "Gruplamak için sütun başlığını buraya sürükleyin",
        GridStringId.MenuColumnSortAscending => "Artan sırala",
        GridStringId.MenuColumnSortDescending => "Azalan sırala",
        GridStringId.MenuColumnClearSorting => "Sıralamayı kaldır",
        GridStringId.MenuColumnGroup => "Bu sütuna göre grupla",
        GridStringId.MenuColumnUnGroup => "Gruplamayı kaldır",
        GridStringId.MenuColumnColumnCustomization => "Sütun seç",
        GridStringId.MenuColumnBestFit => "En uygun genişlik",
        GridStringId.MenuColumnBestFitAllColumns => "En uygun genişlik (tüm sütunlar)",
        GridStringId.MenuColumnFilterEditor => "Süzgeci düzenle",
        GridStringId.MenuColumnClearFilter => "Süzgeci kaldır",
        GridStringId.MenuColumnRemoveColumn => "Sütunu gizle",
        GridStringId.MenuGroupPanelShow => "Gruplama alanını göster",
        GridStringId.MenuGroupPanelHide => "Gruplama alanını gizle",
        GridStringId.MenuColumnFindFilterShow => "Arama alanını göster",
        GridStringId.MenuColumnAutoFilterRowShow => "Süzgeç satırını göster",
        GridStringId.MenuColumnAutoFilterRowHide => "Süzgeç satırını gizle",
        GridStringId.CheckboxSelectorColumnCaption => "Seçim",
        GridStringId.PopupFilterAll => "(Tümü)",
        GridStringId.PopupFilterBlanks => "(Boş)",
        GridStringId.PopupFilterNonBlanks => "(Dolu)",
        _ => base.GetLocalizedString(id)
    };
}
