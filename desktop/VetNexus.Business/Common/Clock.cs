namespace VetNexus.Business.Common;

/// <summary>Şimdiki zaman; testler sabit bir zaman verebilsin diye soyutlanır.</summary>
public interface IClock
{
    DateTime Now { get; }
    DateOnly Today => DateOnly.FromDateTime(Now);
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
