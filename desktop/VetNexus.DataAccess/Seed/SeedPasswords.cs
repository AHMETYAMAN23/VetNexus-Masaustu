namespace VetNexus.DataAccess.Seed;

/// <summary>İlk kurulumda açılan hesapların parolaları. Kaynak kodda durmaz, yerel ayar dosyasından okunur.</summary>
/// <param name="Admin"><c>admin</c> hesabının parolası.</param>
/// <param name="Demo">Örnek kullanıcıların ortak parolası.</param>
public sealed record SeedPasswords(string Admin, string Demo);
