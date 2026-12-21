namespace VetNexus.Business.Finance;

/// <summary>Makbuz için tutarın yazıyla karşılığı: 1250,50 → "Bin iki yüz elli Türk lirası elli kuruş".</summary>
public static class AmountInWords
{
    private static readonly string[] Ones = ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];
    private static readonly string[] Tens = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
    private static readonly string[] Groups = ["", "bin", "milyon", "milyar", "trilyon"];

    public static string Write(decimal amount)
    {
        amount = Math.Round(Math.Abs(amount), 2, MidpointRounding.AwayFromZero);
        var lira = (long)amount;
        var kurus = (int)((amount - lira) * 100);
        var text = Number(lira) + " Türk lirası" + (kurus > 0 ? $" {Number(kurus)} kuruş" : "");
        return char.ToUpper(text[0], Formatting.Turkish) + text[1..];
    }

    private static string Number(long number)
    {
        if (number == 0) return "sıfır";
        var parts = new List<string>();
        for (var i = 0; number > 0; i++, number /= 1000)
        {
            var group = (int)(number % 1000);
            if (group == 0) continue;
            // "bir bin" denmez: 1000 → "bin"
            parts.Insert(0, $"{(i == 1 && group == 1 ? "" : Hundreds(group))} {Groups[i]}".Trim());
        }

        return string.Join(" ", parts);
    }

    private static string Hundreds(int number)
    {
        var hundred = (number / 100) switch { 0 => "", 1 => "yüz", var h => Ones[h] + " yüz" };
        return string.Join(" ", new[] { hundred, Tens[number / 10 % 10], Ones[number % 10] }.Where(p => p.Length > 0));
    }
}
