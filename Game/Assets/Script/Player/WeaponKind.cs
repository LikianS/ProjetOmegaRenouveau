using System.Linq;

/// <summary>Ce qui distingue une arme d'une autre : sa tenue, son geste, son effet et l'endroit où elle s'achète.</summary>
public class WeaponKind
{
    /// <summary>Garde, dans l'ordre des poses du contrôleur d'animation.</summary>
    public enum Guard { Shield, Staff, TwoHanded, Blade, Bow, Crossbow }

    public string name;
    public Guard guard;

    /// <summary>Gestes d'attaque possibles (paramètre AttackIndex) : 1 à 3 à une main, 4 tir ou sort, 5 et 6 à deux mains,
    /// 7 estoc, 8 et 9 deux lames, 10 arbalète.</summary>
    public int[] attacks;

    /// <summary>Boutique qui la vend et l'améliore, et prix d'achat (0 : possédée dès le départ).</summary>
    public string shop;
    public int price;
    public string note;

    /// <summary>Temps entre l'appui et le coup.</summary>
    public float delay = 0.2f;
    public int hits = 1;
    public float push = 2f;

    /// <summary>Coup d'estoc : touche en ligne au lieu de balayer.</summary>
    public bool thrust;

    /// <summary>Étourdissement, au plus une fois par StunDelay.</summary>
    public float stun;

    /// <summary>Endurance rendue pour chaque ennemi touché.</summary>
    public float energy;

    /// <summary>Projectile tiré (Resources), et part des dégâts pour chaque trait d'une salve.</summary>
    public string projectile = "Arrow";
    public bool pierces;
    public float volleyShare = 1f;

    /// <summary>Montre l'objet de la main gauche du héros : bouclier ou grimoire.</summary>
    public bool withOffhand;

    public const float StunDelay = 4f;

    public WeaponStats stats;

    public static readonly WeaponKind[] All =
    {
        new WeaponKind
        {
            name = "Épée", guard = Guard.Shield, attacks = new[] { 1, 2, 3 }, shop = "Sword", withOffhand = true,
            note = "Équilibrée, avec le bouclier.",
            stats = new WeaponStats("Épée", 40, 0.15f, 1f, 0.25f, 2f, 80, 0.35f, 1.5f, 0.5f)
        },
        new WeaponKind
        {
            name = "Masse", guard = Guard.Shield, attacks = new[] { 1, 2 }, shop = "Sword", price = 150, withOffhand = true,
            stun = 1.2f, push = 3f, note = "Étourdit l'ennemi, toutes les 4 secondes.",
            stats = new WeaponStats("Masse", 38, 0.1f, 0.85f, 0.15f, 2f, 76, 0.3f, 1.3f, 0.4f)
        },
        new WeaponKind
        {
            name = "Grande Hache", guard = Guard.TwoHanded, attacks = new[] { 5, 6 }, shop = "Longsword",
            note = "Lente, mais chaque coup compte.",
            stats = new WeaponStats("Grande Hache", 50, 0.1f, 0.8f, 0.2f, 3f, 100, 0.3f, 1.2f, 0.5f)
        },
        new WeaponKind
        {
            name = "Lance", guard = Guard.TwoHanded, attacks = new[] { 7 }, shop = "Longsword", price = 180,
            thrust = true, note = "Longue portée : transperce les ennemis alignés.",
            stats = new WeaponStats("Lance", 38, 0.2f, 1.1f, 0.25f, 4.2f, 76, 0.4f, 1.6f, 0.5f)
        },
        new WeaponKind
        {
            name = "Espadon", guard = Guard.TwoHanded, attacks = new[] { 6 }, shop = "Longsword", price = 260,
            push = 4f, delay = 0.28f, note = "Large balayage qui repousse les groupes.",
            stats = new WeaponStats("Espadon", 68, 0f, 0.65f, 0.2f, 3.4f, 130, 0.2f, 1f, 0.45f)
        },
        new WeaponKind
        {
            name = "Arc", guard = Guard.Bow, attacks = new[] { 4 }, shop = "Bow", delay = 0.3f,
            note = "Rapide et précis.",
            stats = new WeaponStats("Arc", 30, 0.2f, 1.5f, 0.3f, 10f, 60, 0.4f, 2f, 0.6f)
        },
        new WeaponKind
        {
            name = "Arc long", guard = Guard.Bow, attacks = new[] { 4 }, shop = "Bow", price = 200, delay = 0.3f,
            pierces = true, note = "Porte loin : ses flèches traversent les ennemis.",
            stats = new WeaponStats("Arc long", 40, 0.1f, 1f, 0.3f, 14f, 80, 0.3f, 1.5f, 0.6f)
        },
        new WeaponKind
        {
            name = "Arbalète", guard = Guard.Crossbow, attacks = new[] { 10 }, shop = "Bow", price = 240, delay = 0.15f,
            push = 4f, volleyShare = 0.45f, note = "Un seul carreau, mais dévastateur. Longue à recharger.",
            stats = new WeaponStats("Arbalète", 75, 0f, 0.55f, 0.2f, 11f, 140, 0.2f, 0.9f, 0.5f)
        },
        new WeaponKind
        {
            name = "Dague", guard = Guard.Blade, attacks = new[] { 1, 2, 3 }, shop = "Dagger",
            note = "Vive et sournoise.",
            stats = new WeaponStats("Dague", 25, 0.3f, 2f, 0.4f, 1.5f, 50, 0.5f, 2.5f, 0.7f)
        },
        new WeaponKind
        {
            name = "Lames jumelles", guard = Guard.Blade, attacks = new[] { 8, 9 }, shop = "Dagger", price = 200,
            hits = 2, note = "Deux coups à chaque attaque.",
            stats = new WeaponStats("Lames jumelles", 18, 0.2f, 1.5f, 0.35f, 1.8f, 36, 0.4f, 2f, 0.6f)
        },
        new WeaponKind
        {
            name = "Faux", guard = Guard.TwoHanded, attacks = new[] { 6 }, shop = "Dagger", price = 220, delay = 0.25f,
            energy = 6f, note = "Rend de l'endurance pour chaque ennemi touché.",
            stats = new WeaponStats("Faux", 38, 0.1f, 0.9f, 0.2f, 3f, 76, 0.3f, 1.3f, 0.45f)
        },
        new WeaponKind
        {
            name = "Bâton", guard = Guard.Staff, attacks = new[] { 4 }, shop = "Staff", projectile = "Fireball", withOffhand = true,
            push = 1f, note = "Ses boules de feu explosent.",
            stats = new WeaponStats("Bâton", 30, 0.1f, 1f, 0.15f, 9f, 60, 0.35f, 1.6f, 0.4f)
        },
        new WeaponKind
        {
            name = "Baguette", guard = Guard.Blade, attacks = new[] { 4 }, shop = "Staff", price = 160, projectile = "Spark", withOffhand = true,
            delay = 0.12f, push = 0.5f, note = "Éclats rapides sur une seule cible.",
            stats = new WeaponStats("Baguette", 16, 0.5f, 2.2f, 0.3f, 8f, 32, 0.65f, 2.8f, 0.6f)
        },
        new WeaponKind
        {
            name = "Sceptre de givre", guard = Guard.Staff, attacks = new[] { 4 }, shop = "Staff", price = 240, projectile = "Frostball",
            stun = 1.5f, push = 0.5f, note = "Fige les ennemis touchés, toutes les 4 secondes.",
            stats = new WeaponStats("Sceptre de givre", 24, 0.1f, 0.9f, 0.15f, 9f, 48, 0.3f, 1.4f, 0.4f)
        }
    };

    public static WeaponKind Of(string name) => All.FirstOrDefault(w => w.name == name) ?? All[0];

    /// <summary>L'arc se tient de la main gauche, tout le reste de la droite.</summary>
    public bool IsBow => guard == Guard.Bow;
}
