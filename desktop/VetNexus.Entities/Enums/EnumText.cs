using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;

namespace VetNexus.Entities;

/// <summary>Enum değerlerinin Türkçe görünen adı (<see cref="DescriptionAttribute"/>).</summary>
public static class EnumText
{
    private static readonly ConcurrentDictionary<Enum, string> Cache = new();

    public static string Text(this Enum value) => Cache.GetOrAdd(value, static v =>
    {
        var type = v.GetType();
        if (type.IsDefined(typeof(FlagsAttribute)) && !Enum.IsDefined(type, v))
        {
            var parts = Enum.GetValues(type).Cast<Enum>()
                .Where(p => Convert.ToInt64(p) != 0 && v.HasFlag(p)).Select(p => p.Text());
            return string.Join(", ", parts);
        }

        return type.GetField(v.ToString())?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? v.ToString();
    });
}
