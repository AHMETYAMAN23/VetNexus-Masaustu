using System.Buffers.Binary;
using System.Security.Cryptography;

namespace VetNexus.Entities.Common;

/// <summary>
/// SQL Server'ın uniqueidentifier sıralamasına göre artan kimlik üretir. Böylece kimlik kayıt öncesinde bilinir,
/// kümelenmiş indeks de parçalanmaz.
/// </summary>
public static class SequentialGuid
{
    private static long _last;

    public static Guid New()
    {
        long ticks = DateTime.UtcNow.Ticks, previous, next;
        do
        {
            previous = Interlocked.Read(ref _last);
            next = Math.Max(ticks, previous + 1);
        }
        while (Interlocked.CompareExchange(ref _last, next, previous) != previous);

        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes[..8]);
        Span<byte> time = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(time, next);

        // SQL Server önce 10-15, sonra 8-9 numaralı baytları karşılaştırır.
        time[..6].CopyTo(bytes[10..]);
        time[6..].CopyTo(bytes[8..]);
        return new Guid(bytes);
    }
}
