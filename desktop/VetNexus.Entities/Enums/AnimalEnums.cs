using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Hayvan türü.</summary>
public enum AnimalKind
{
    [Description("Sığır")] Cattle,
    [Description("Koyun")] Sheep,
    [Description("Keçi")] Goat,
    [Description("Tavuk")] Chicken,
    [Description("At")] Horse,
    [Description("Kedi")] Cat,
    [Description("Köpek")] Dog,
    [Description("Egzotik")] Exotic,
}

/// <summary>Hayvan grubu (veteriner uzmanlığı ve fiyat listesi için).</summary>
[Flags]
public enum AnimalGroup
{
    [Description("Büyükbaş")] Cattle = 1,
    [Description("Küçükbaş")] SmallRuminant = 2,
    [Description("Kanatlı")] Poultry = 4,
    [Description("At")] Horse = 8,
    [Description("Evcil")] Pet = 16,
    [Description("Egzotik")] Exotic = 32,
}

/// <summary>Cinsiyet; "Belirlenmedi" yalnız egzotik hayvanda kullanılır.</summary>
public enum Sex
{
    [Description("Dişi")] Female,
    [Description("Erkek")] Male,
    [Description("Belirlenmedi")] Unknown,
}

/// <summary>Sığırın verim yönü.</summary>
public enum CattleUse
{
    [Description("Süt")] Dairy,
    [Description("Et")] Beef,
    [Description("Kombine")] Combined,
}

/// <summary>Atın kullanım amacı.</summary>
public enum HorseUse
{
    [Description("Yarış")] Racing,
    [Description("Binicilik")] Riding,
    [Description("Tarım")] Farming,
    [Description("Damızlık")] Breeding,
}

/// <summary>Kanatlı partisinin üretim amacı.</summary>
public enum PoultryPurpose
{
    [Description("Et")] Meat,
    [Description("Yumurta")] Egg,
    [Description("Damızlık")] Breeding,
}

/// <summary>Irkın boyut sınıfı.</summary>
public enum BreedSize
{
    [Description("Küçük")] Small,
    [Description("Orta")] Medium,
    [Description("Büyük")] Large,
    [Description("Çok büyük")] Giant,
}

/// <summary>Evcil hayvanın yaşam alanı.</summary>
public enum LivingArea
{
    [Description("Ev içi")] Indoor,
    [Description("Bahçe")] Garden,
    [Description("Sokakla temaslı")] OutdoorContact,
}

/// <summary>Kayıttan çıkış nedeni.</summary>
public enum ExitReason
{
    [Description("Satış")] Sale,
    [Description("Kesim")] Slaughter,
    [Description("Ölüm")] Death,
    [Description("Kayıp")] Lost,
    [Description("Nakil")] Transfer,
}

/// <summary>Sağım zamanı.</summary>
public enum MilkingSession
{
    [Description("Sabah")] Morning,
    [Description("Akşam")] Evening,
}

/// <summary>Dişi sığırın süt durumu.</summary>
public enum MilkStatus
{
    [Description("Sağmal")] Lactating,
    [Description("Kuru")] Dry,
    [Description("Düve")] Heifer,
}

/// <summary>Egzotik hayvan sınıfı.</summary>
public enum ExoticClass
{
    [Description("Kuş")] Bird,
    [Description("Sürüngen")] Reptile,
    [Description("Küçük memeli")] SmallMammal,
}

/// <summary>Egzotik türde izlenen bakım konuları.</summary>
[Flags]
public enum ExoticTracking
{
    [Description("Yok")] None = 0,
    [Description("Deri değiştirme")] Molting = 1,
    [Description("Kış uykusu")] Hibernation = 2,
    [Description("Tüy, gaga ve tırnak")] FeatherBeakNail = 4,
    [Description("Diş kontrolü")] DentalCheck = 8,
}

/// <summary>Deri değiştirme sonucu.</summary>
public enum MoltResult
{
    [Description("Tam")] Complete,
    [Description("Parçalı")] Partial,
}
