namespace VetNexus.UI.Modules.Field;

/// <summary>Bölgesel risk sayfasında seçilip saha planına eklenecek işletmeler; iki sayfa bunu paylaşır.</summary>
public sealed class FieldSelection
{
    public HashSet<Guid> Farms { get; } = [];
}
