namespace VetNexus.Business.Producer;

/// <summary>
/// Üretici hesabı klinik servislerini doğrudan okuyamaz (<see cref="ServiceBase"/>). Üretici servisi sonuçları kendi
/// müşterisine süzeceği çağrıları bu kapsamın içinde yapar; kapsam yalnız o çağrı süresince açıktır.
/// </summary>
internal static class ProducerScope
{
    private static readonly AsyncLocal<int> Depth = new();

    public static bool IsOpen => Depth.Value > 0;

    public static T Run<T>(Func<T> query)
    {
        Depth.Value++;
        try
        {
            return query();
        }
        finally
        {
            Depth.Value--;
        }
    }
}
