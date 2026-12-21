namespace VetNexus.UI.Common;

/// <summary>Bir sayfadan başka bir modülü açmak için; ana form isteği menüden yerine getirir.</summary>
public sealed class Navigator
{
    public event Action<Type>? Requested;

    public void Open<TPage>() where TPage : ModulePage => Open(typeof(TPage));
    public void Open(Type page) => Requested?.Invoke(page);
}
