using DevExpress.XtraSplashScreen;

namespace VetNexus.UI.Common;

/// <summary>Uzun süren işi arka planda çalıştırır; bitene kadar kontrolün üstünü bekleme katmanıyla örter.</summary>
public static class Waiting
{
    /// <returns>İş tamamlandıysa ve kontrol hâlâ açıksa true ile sonucu.</returns>
    public static async Task<(bool Done, T? Value)> RunAsync<T>(Control owner, Func<Task<T>> work)
    {
        var overlay = SplashScreenManager.ShowOverlayForm(owner);
        try
        {
            var value = await Task.Run(work);
            return (!owner.IsDisposed, value);
        }
        catch (Exception ex)
        {
            GlobalExceptionHandler.Handle(ex);
            return (false, default);
        }
        finally
        {
            SplashScreenManager.CloseOverlayForm(overlay);
        }
    }
}
