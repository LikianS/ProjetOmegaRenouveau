using System.Linq;

/// <summary>Une classe jouable : ses armes, son atout et sa compétence.</summary>
public class Hero
{
    public enum Skill { Whirlwind, Volley, FrostNova }

    public string id;
    public string description;
    public string perk;
    public string[] weapons;

    /// <summary>Part des dégâts reçus que l'armure absorbe.</summary>
    public float armor;
    public float speed = 1f;
    public float staminaRegen = 1f;

    public Skill skill;
    public string skillName;
    public string skillDescription;
    public float skillCost;
    public float skillCooldown;

    public const string Knight = "Chevalier";
    public const string Archer = "Archer";
    public const string Mage = "Mage";

    public static readonly Hero[] All =
    {
        new Hero
        {
            id = Knight,
            description = "Solide au corps à corps, il tient la ligne derrière son bouclier.",
            perk = "Armure : 20 % de dégâts en moins",
            weapons = new[] { "Épée", "Grande Hache", "Masse", "Lance", "Espadon" },
            armor = 0.2f,
            skill = Skill.Whirlwind,
            skillName = "Tourbillon",
            skillDescription = "Frappe deux fois tous les ennemis autour de lui",
            skillCost = 35f,
            skillCooldown = 6f
        },
        new Hero
        {
            id = Archer,
            description = "Rapide et précis, il garde ses distances et frappe avant d'être vu.",
            perk = "Agilité : 15 % de vitesse en plus",
            weapons = new[] { "Arc", "Dague", "Arc long", "Arbalète", "Lames jumelles" },
            speed = 1.15f,
            skill = Skill.Volley,
            skillName = "Salve",
            skillDescription = "Tire cinq traits en éventail",
            skillCost = 30f,
            skillCooldown = 5f
        },
        new Hero
        {
            id = Mage,
            description = "Ses boules de feu explosent et touchent des groupes entiers.",
            perk = "Concentration : endurance récupérée 50 % plus vite",
            weapons = new[] { "Bâton", "Dague", "Baguette", "Sceptre de givre", "Faux" },
            staminaRegen = 1.5f,
            skill = Skill.FrostNova,
            skillName = "Nova de givre",
            skillDescription = "Blesse et fige les ennemis proches",
            skillCost = 40f,
            skillCooldown = 8f
        }
    };

    /// <summary>Faux tant que le joueur n'a pas choisi sa classe dans cette partie.</summary>
    public static bool IsChosen => All.Any(h => h.id == GameProgress.Data.heroClass);

    /// <summary>Classe de la partie en cours ; le chevalier tant que rien n'est choisi.</summary>
    public static Hero Current => All.FirstOrDefault(h => h.id == GameProgress.Data.heroClass) ?? All[0];

    public bool CanUse(string weapon) => weapons.Contains(weapon);

    /// <summary>Classes capables de manier une arme, pour l'expliquer au joueur.</summary>
    public static string UsersOf(string weapon) =>
        string.Join(" ou ", All.Where(h => h.CanUse(weapon)).Select(h => h.id.ToLower()));
}
