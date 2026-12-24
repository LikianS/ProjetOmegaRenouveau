using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Le scénario. Quelqu'un qui ne sort plus de chez lui se réfugie dans un jeu, où un village compte sur lui.
/// Quatre terres reliées par un équilibre fragile, chacune façonnée par une émotion.
/// Dans chaque terre, un premier donjon garde le Sceau ; le briser ouvre le donjon du Cœur, qu'il faut ranimer.
/// Les quatre Cœurs ranimés, la vague finale marche sur le Refuge ; la repousser aide à ouvrir la porte, dans la vraie vie.
/// </summary>
public static class Story
{
    public class Land
    {
        public BiomeProfile.BiomeType biome;
        public Emotion emotion;

        /// <summary>« de la Colère », pour écrire « le Cœur de la Colère ».</summary>
        public string of;
        public string title;
        public Color color;

        /// <summary>Force que le Cœur ranimé laisse au héros, pour toute la partie.</summary>
        public string gift;

        /// <summary>Ce que le héros en retient, une fois rentré chez lui.</summary>
        public string thought;

        // Identifiants des deux donjons ; ils figurent dans les sauvegardes.
        public string seal, heart;
        public string sealRoom, heartRoom;

        /// <summary>Conseil donné en entrant dans l'arène de son gardien.</summary>
        public string trial;

        public bool SealBroken => Done(seal) || HeartAwake;
        public bool HeartAwake => Done(heart);

        /// <summary>L'énigme du Cœur est résolue : il ne reste que son gardien, dans l'arène.</summary>
        public bool GuardianWaits => !HeartAwake && heartRoom != Arena && GameProgress.Data.completedRooms.Contains(heartRoom);

        private static bool Done(string dungeon) => GameProgress.Data.completedDungeons.Contains(dungeon);
    }

    /// <summary>Salle où attendent les gardiens des quatre émotions.</summary>
    public const string Arena = "DonjonArene";

    public static readonly Land[] Lands =
    {
        new Land
        {
            biome = BiomeProfile.BiomeType.Fire, emotion = Emotion.Colere, of = "de la Colère", title = "La terre de feu",
            gift = "Ardeur : 15 % de dégâts en plus",
            thought = "J'ai écrit tout ce que je n'avais pas dit. Trois pages. Puis je les ai rangées.",
            color = new Color(1f, 0.35f, 0.1f),
            seal = "DeepFire", sealRoom = "DonjonPieges", heart = "Fire", heartRoom = Arena,
            trial = "Tiens bon jusqu'au gardien"
        },
        new Land
        {
            biome = BiomeProfile.BiomeType.Water, emotion = Emotion.Tristesse, of = "de la Tristesse", title = "La terre d'eau",
            gift = "Apaisement : la santé revient deux fois plus vite",
            thought = "J'ai pleuré sous la douche. L'eau était chaude. C'était bien.",
            color = new Color(0.25f, 0.55f, 1f),
            seal = "DeepWater", sealRoom = "DonjonCristaux", heart = "Water", heartRoom = "DonjonRunes",
            trial = "Ne fuis pas la marée, approche-toi"
        },
        new Land
        {
            biome = BiomeProfile.BiomeType.Earth, emotion = Emotion.Joie, of = "de la Joie", title = "La terre des forêts",
            gift = "Élan : endurance récupérée 25 % plus vite",
            thought = "Je chantais, en faisant chauffer l'eau. Je m'en suis rendu compte au refrain.",
            color = new Color(1f, 0.85f, 0.25f),
            seal = "DeepEarth", sealRoom = "DonjonMob", heart = "Earth", heartRoom = "Armure enigme",
            trial = "Trouve un creux dans la fête"
        },
        new Land
        {
            biome = BiomeProfile.BiomeType.Air, emotion = Emotion.Stress, of = "du Stress", title = "La terre d'air",
            gift = "Sang-froid : compétence prête 25 % plus tôt",
            thought = "J'ai fait une liste. Il n'y a qu'une ligne dessus.",
            color = new Color(0.75f, 0.6f, 1f),
            seal = "DeepAir", sealRoom = "MirrorScene 1", heart = "Air", heartRoom = "MirrorScene 2",
            trial = "Une chose à la fois"
        }
    };

    private static readonly Dictionary<string, string> rooms = new Dictionary<string, string>
    {
        { "DonjonPieges", "Salle des Pièges : Observe leur rythme avant d'avancer" },
        { "DonjonCristaux", "Salle des Cristaux : Rassemble-les pour ouvrir la grille" },
        { "DonjonRunes", "Salle des Souvenirs : Retiens l'ordre des runes" },
        { "DonjonMob", "Salle des Gardiens : Vaincs-les et ouvre leurs coffres" },
        { "Armure enigme", "Salle des Blasons : Le tableau au mur guide tes choix" },
        { "MirrorScene 1", "Salle des Reflets : Guide la lumière jusqu'au récepteur" },
        { "MirrorScene 2", "Salle des Reflets : Guide la lumière jusqu'au récepteur" }
    };

    /// <summary>Habitant qui raconte l'aventure au nouveau venu.</summary>
    public const string Welcomer = "Kael";

    public static bool IsWelcomer(NPC npc) => NameOf(npc) == Welcomer;

    /// <summary>Prénom d'un habitant : celui qui dit la première réplique de son dialogue.</summary>
    public static string NameOf(NPC npc)
    {
        DialogueGroup first = npc.dialogueGroups.FirstOrDefault(g => g.dialogueData != null && g.dialogueData.dialogueLines.Count > 0);
        return first != null ? first.dialogueData.dialogueLines[0].speakerName.Trim() : npc.npcName;
    }

    /// <summary>Ce qu'une réponse de dialogue peut déclencher.</summary>
    public enum Event { None, FinalWave, GoHome }

    public const string Mother = "Mira";

    /// <summary>Tous les Cœurs battent, mais la vague n'est pas encore repoussée.</summary>
    public static bool WaveReady => HeartsAwake == Lands.Length && !GameProgress.Data.waveWon;

    /// <summary>Le Refuge est sauvé : il reste une porte à ouvrir, dans la vraie vie.</summary>
    public static bool DoorReady => GameProgress.Data.waveWon && !GameProgress.Data.wentOutside;

    /// <summary>Habitants rencontrés : ils se battront pendant la vague finale.</summary>
    public static int Allies => Resources.LoadAll<QuestDataScriptable>("Quete").Where(q => q.questName == "Tour du monde")
        .Sum(q => q.steps.Count(s => s.isCompleted));

    private static bool MealServed => GameClock.IsMealTime && GameProgress.Data.lastMeal != GameClock.Today;

    /// <summary>Dialogue que l'histoire ou l'heure impose à cet habitant, ou null.</summary>
    public static DialogueData DialogueOfTheMoment(NPC npc)
    {
        if (npc.npcName == Mother && MealServed)
            return Resources.Load<DialogueData>("Dialogue/Repas");
        string name = NameOf(npc);
        if (name != Welcomer || !WaveReady && !DoorReady)
            return Favors.DialogueOf(name) ?? Refuge.NewsOf(name);
        return Resources.Load<DialogueData>(WaveReady ? "Dialogue/Vague" : "Dialogue/Retour");
    }

    /// <summary>À appeler quand le héros commence à parler à un habitant.</summary>
    public static void Meet(NPC npc)
    {
        if (npc.npcName != Mother || !MealServed)
        {
            string name = NameOf(npc);
            if (name == Welcomer && (WaveReady || DoorReady))
                return;
            if (Favors.Awaits(name))
                Favors.Talk(name);
            else
                Refuge.HearNews(name);
            // Le pain d'Odon, encore chaud.
            var hungry = name == "Odon" ? Object.FindAnyObjectByType<PlayerStats>() : null;
            if (hungry != null)
                hungry.Heal(hungry.baseStats.maxHealth / 3);
            return;
        }
        GameProgress.Data.lastMeal = GameClock.Today;
        Mind.Change(Mind.Meal);
        var stats = Object.FindAnyObjectByType<PlayerStats>();
        stats.currentHealth = stats.baseStats.maxHealth;
    }

    public static void Trigger(Event storyEvent)
    {
        if (storyEvent == Event.FinalWave)
            FinalWave.Begin();
        else if (storyEvent == Event.GoHome)
            ScreenFader.FadeAndLoadScene("House Interior", 1f);
    }

    public static bool Welcomed => GameProgress.Data.welcomed || GameProgress.Data.completedDungeons.Count > 0;

    /// <summary>Terre vers laquelle guider le héros : la dernière visitée, sinon la première qui reste. Null à la fin.</summary>
    public static Land Guided
    {
        get
        {
            Land last = Lands.FirstOrDefault(l => l.seal == GameProgress.Data.guidedLand);
            return last != null && !last.HeartAwake ? last : Lands.FirstOrDefault(l => !l.HeartAwake);
        }
    }

    /// <summary>Vrai si le héros a reçu le don de cette émotion.</summary>
    public static bool HasGift(Emotion emotion) => Lands.Any(l => l.emotion == emotion && l.HeartAwake);

    public static int HeartsAwake => Lands.Count(l => l.HeartAwake);
    public static int SealsBroken => Lands.Count(l => l.SealBroken);

    public static Land Of(BiomeProfile.BiomeType biome) => Lands.First(l => l.biome == biome);

    /// <summary>Terre à laquelle appartient ce donjon, ou null hors d'un donjon.</summary>
    public static Land LandOf(string dungeon) => Lands.FirstOrDefault(l => l.seal == dungeon || l.heart == dungeon);

    /// <summary>Terre à laquelle appartient une salle, d'après le nom de sa scène ; aucune hors des donjons.</summary>
    public static Land LandOfRoom(string room) => room == Arena && IsHeart(GameProgress.CurrentDungeon)
        ? LandOf(GameProgress.CurrentDungeon) // l'arène prend l'émotion du Cœur qui y mène
        : Lands.FirstOrDefault(l => l.sealRoom == room || l.heartRoom == room);

    public static bool IsHeart(string dungeon) => Lands.Any(l => l.heart == dungeon);

    /// <summary>Le donjon du Cœur reste fermé tant que le Sceau de sa terre tient.</summary>
    public static bool IsSealed(string dungeon) => IsHeart(dungeon) && !LandOf(dungeon).SealBroken;

    /// <summary>Salle propre à ce donjon ; l'arène directement si seul son gardien reste à vaincre.</summary>
    public static string RoomOf(string dungeon)
    {
        Land land = LandOf(dungeon);
        return land == null ? null : land.seal == dungeon ? land.sealRoom : land.GuardianWaits ? Arena : land.heartRoom;
    }

    /// <summary>Nom de la salle et conseil, affichés en y entrant.</summary>
    public static string Introduce(string scene) => scene == Arena ? $"Arène {LandOfRoom(scene).of} : {LandOfRoom(scene).trial}"
        : rooms.TryGetValue(scene, out string text) ? text : null;

    public static string Announce(string dungeon)
    {
        Land land = LandOf(dungeon);
        if (land == null)
            return "Donjon terminé";
        return land.heart == dungeon ? $"Cœur {land.of} ranimé : {HeartsAwake}/{Lands.Length}\n{land.gift}" : $"Sceau {land.of} brisé\nLe donjon du Cœur est ouvert";
    }

    /// <summary>Avancement de l'aventure, pour la liste des quêtes.</summary>
    public static string Journal()
    {
        string title = $"<color=#8F330F><b>Les quatre Cœurs</b></color> ({HeartsAwake}/{Lands.Length})\n";
        if (HeartsAwake == Lands.Length)
            return title + (FinalWave.Running != null ? "La vague est là\n<color=#8F330F>Défends le centre du Refuge</color>"
                : WaveReady ? $"La vague finale approche\n<color=#8F330F>Préviens {Welcomer} quand tu seras prêt</color>"
                : DoorReady ? $"Le Refuge a tenu\n<color=#8F330F>Demande à {Welcomer} de te ramener chez toi</color>" : "Le Refuge est en paix");
        if (!Welcomed)
            return title + $"Parle à {Welcomer}";

        // Le but suivi par le repère est en rouge.
        Land guided = Guided;
        return title + string.Join("\n", Lands.Where(l => !l.HeartAwake).Select(l =>
        {
            string goal = (l.SealBroken ? "Ranime le Cœur " : "Brise le Sceau ") + l.of;
            return l == guided ? $"<color=#8F330F>{goal}</color>" : goal;
        }));
    }
}
