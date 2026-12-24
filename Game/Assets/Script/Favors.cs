using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Où en est le service demandé par un habitant ; écrit avec la sauvegarde.</summary>
[Serializable]
public class FavorState
{
    public string who;

    /// <summary>Valeur du compteur quand le service a été demandé.</summary>
    public int from;
    public bool done;

    /// <summary>La pensée que ce service laisse à la maison est déjà venue.</summary>
    public bool remembered;
}

/// <summary>
/// Un service par habitant. Chacun ressemble à quelqu'un de la vraie vie : c'est à la maison, après coup,
/// que le joueur s'en souvient. Une aide durable remercie le héros.
/// </summary>
public static class Favors
{
    public class Favor
    {
        public string who;

        /// <summary>Nombre de Sceaux brisés avant que l'habitant n'ose demander.</summary>
        public int seals;

        /// <summary>Ce qu'il reste à faire, pour le journal.</summary>
        public string goal;
        public int target = 1;
        public Func<int> count;

        /// <summary>Ce qui se répète à volonté se compte à partir de la demande ; le reste, depuis le début de la partie.</summary>
        public bool fromNow;

        public string[] ask, thanks;
        public string gift;

        /// <summary>Ce qui lui revient, une fois rentré.</summary>
        public string memory;

        public string shop, shopLabel;
    }

    public const int ElenHealth = 15;
    public const float SecondChanceHealth = 0.4f;

    private const string Hero = "Bob", VillageTour = "Tour du monde";

    public static readonly Favor[] All =
    {
        new Favor
        {
            who = "Toren", goal = "chasse les monstres", target = 10, fromNow = true, count = () => GameProgress.Data.monstersSlain,
            ask = new[] { "Assieds-toi une minute. Je ne dors plus très bien. Ça gratte aux volets, la nuit.", "Si tu en croises une dizaine, là-dehors, fais-leur passer l’envie de revenir." },
            thanks = new[] { "J’ai dormi. Une nuit entière, tu te rends compte ?", "Tiens, mon vieux manteau. Il est lourd, mais il en a vu d’autres." },
            gift = "Le manteau de Toren : 10 % de dégâts en moins",
            memory = "Le manteau de papi est encore dans l'entrée. Il est trop grand pour moi.",
            shop = "Longsword", shopLabel = "Voir les armes lourdes"
        },
        new Favor
        {
            who = "Elen", goal = "cueille des plantes", target = 3, fromNow = true, count = () => GameProgress.Data.plantsPicked,
            ask = new[] { "Tu as les traits tirés. Je ne pose pas de question.", "Rapporte-moi trois plantes des terres, n’importe lesquelles. Marcher pour les trouver, c’est déjà la moitié du remède." },
            thanks = new[] { "Elles sont belles. Tu les as choisies ?", "Bois ça. Doucement. Et reviens, même quand ça va." },
            gift = "La tisane d'Elen : +15 points de santé",
            memory = "Il y a un numéro sur le frigo. « Appelez, même quand ça va. »",
            shop = "Shop des Stastitiques", shopLabel = "Ouvrir le Pavillon des Héros"
        },
        new Favor
        {
            who = "Jarn", seals = 1, goal = "pare au dernier moment", target = 5, fromNow = true, count = () => GameProgress.Data.blowsParried,
            ask = new[] { "Tu frappes bien. Mais tu recules trop tôt.", "Reste en face. Lève ta garde [{parade}] juste quand le coup arrive, pas avant. Cinq fois. Après, on en reparle." },
            thanks = new[] { "Tu vois ? Tu n’as pas bougé.", "Garde ce souffle-là. Il sert partout." },
            gift = "Le souffle de Jarn : compétence prête 10 % plus tôt",
            memory = "Au collège, le prof de sport comptait avec moi. « Inspire. Encore un. »"
        },
        new Favor
        {
            who = "Bryn", seals = 1, goal = "gagne l'épreuve de la Colère", count = () => Won("1/" + TrialSite.Emotion),
            ask = new[] { "Dans la terre de feu, il y a un cercle de pierres où les braises ne s’éteignent pas.", "J’y suis allé, autrefois. J’en suis ressorti plus calme. Vas-y, et je m’occuperai de tes armes." },
            thanks = new[] { "Tu en es sorti. Moi, j’ai mis des années.", "Donne-moi ton arme. Voilà. Non, garde ton or." },
            gift = "Le tranchant de Bryn : 5 % de dégâts en plus",
            memory = "La porte ne grince plus. Le voisin a dû passer avec son huile. Il n'a rien dit.",
            shop = "Sword", shopLabel = "Voir les épées et les masses"
        },
        new Favor
        {
            who = "Lysa", seals = 1, goal = "décroche quand on t'appelle",
            count = () => GameProgress.Data.callsAnswered + (GameProgress.Data.stepsTaken > 3 ? 1 : 0), // il a rappelé de lui-même
            ask = new[] { "Dis... Quand tu es loin, des fois, on t’appelle.", "On n’a rien de spécial à dire. Décroche quand même. Une fois. D’accord ?" },
            thanks = new[] { "Tu as décroché !", "J’ai dessiné une carte au trésor. J’ai mis des étoiles là où tu as laissé des choses." },
            gift = "La carte de Lysa : les souvenirs perdus s'y voient",
            memory = "Il y a un dessin plié dans mon livre. Une carte au trésor. Le salon, c'était la mer."
        },
        new Favor
        {
            who = "Maela", seals = 2, goal = "retrouve des souvenirs", target = 3, count = () => GameProgress.Data.souvenirs.Count,
            ask = new[] { "Tu te rappelles, quand on visait des boîtes de conserve ? Non ? Ça reviendra.", "Il y a des objets perdus, dans les terres. Ils ne sont pas d’ici. Retrouves-en trois, et regarde-les bien." },
            thanks = new[] { "Alors, ça revient ?", "Respire avant de tirer. C’est toi qui me l’as appris." },
            gift = "Le conseil de Maela : 5 % de coups critiques en plus",
            memory = "On s'écrivait tous les jours, à une époque. J'ai encore son numéro.",
            shop = "Bow", shopLabel = "Voir les arcs et l’arbalète"
        },
        new Favor
        {
            who = "Varek", seals = 2, goal = "ouvre les coffres des camps", target = 3, count = () => CampChests,
            ask = new[] { "Je fais ma ronde, la nuit. Je regarde quelles fenêtres sont allumées.", "Il y a des camps dans les terres, avec des coffres. Ouvres-en trois. J’aime savoir que quelqu’un y est passé." },
            thanks = new[] { "Trois de moins à surveiller.", "Si tu tombes dans un donjon, je monterai te relever. Une fois. J’ai les clés." },
            gift = "La ronde de Varek : il te relève une fois par donjon",
            memory = "Le courrier est empilé devant ma porte. Bien droit. Le gardien fait ça depuis des mois."
        },
        new Favor
        {
            who = "Syra", seals = 3, goal = "affronte un cauchemar", count = () => Enumerable.Range(0, 4).Sum(l => Won(l + "/" + TrialSite.Nightmare)),
            ask = new[] { "Chhh. Moi aussi, j’en ai un. Un cauchemar. Toujours le même.", "Il y en a dans chaque terre, au milieu des pierres penchées. Bats-en un. Un seul. Je veux savoir si c’est possible." },
            thanks = new[] { "Alors, c’est possible.", "Regarde mes pieds. Là. On peut passer sans faire de bruit, et sans se fatiguer." },
            gift = "Le pas de Syra : esquiver coûte 25 % d'endurance en moins",
            memory = "On s'asseyait au fond du bus, sans parler. C'était bien.",
            shop = "Dagger", shopLabel = "Voir les lames de l’ombre"
        }
    };

    private static int Won(string trial) => GameProgress.Data.trials.Contains(trial) ? 1 : 0;

    public static int CampChests => GameProgress.Data.collectedPickups.Count(id => id.StartsWith("Design world/"));

    // ---------------------------------------------------------------- Avancement

    private static FavorState StateOf(Favor favor) => GameProgress.Data.favors.Find(s => s.who == favor.who);

    private static Favor Of(string who) => Array.Find(All, f => f.who == who);

    private static int Progress(Favor favor, FavorState state) => Mathf.Clamp(favor.count() - state.from, 0, favor.target);

    private static bool IsReady(Favor favor, FavorState state) => !state.done && Progress(favor, state) >= favor.target;

    public static bool IsDone(string who) => GameProgress.Data.favors.Exists(s => s.who == who && s.done);

    /// <summary>On ne demande rien à un inconnu, et Lysa attend d'abord qu'il ait salué tout le monde.</summary>
    private static bool Knows(string who)
    {
        QuestDataScriptable tour = Resources.LoadAll<QuestDataScriptable>("Quete").FirstOrDefault(q => q.questName == VillageTour);
        return tour != null && (who == "Lysa" ? tour.isCompleted : tour.steps.Exists(s => s.isCompleted && s.stepDescription.StartsWith(who)));
    }

    /// <summary>Cet habitant a quelque chose à dire à propos d'un service : demander, ou remercier.</summary>
    public static bool Awaits(string who)
    {
        Favor favor = Of(who);
        if (favor == null)
            return false;
        FavorState state = StateOf(favor);
        return state != null ? IsReady(favor, state) : Story.SealsBroken >= favor.seals && Knows(who);
    }

    /// <summary>Dialogue de demande ou de remerciement, ou null.</summary>
    public static DialogueData DialogueOf(string who)
    {
        if (!Awaits(who))
            return null;
        Favor favor = Of(who);
        FavorState state = StateOf(favor);
        var lines = new List<(string, string)>();
        if (state == null)
            lines.AddRange(favor.ask.Select(t => (who, t)));
        if (state == null && AlreadyDone(favor))
            lines.Add((Hero, "C’est déjà fait."));
        if (state != null || AlreadyDone(favor))
            lines.AddRange(favor.thanks.Select(t => (who, t)));
        return Script.Write(lines, favor.shop, favor.shopLabel);
    }

    private static bool AlreadyDone(Favor favor) => !favor.fromNow && favor.count() >= favor.target;

    /// <summary>À appeler quand ce dialogue commence.</summary>
    public static void Talk(string who)
    {
        if (!Awaits(who))
            return;
        Favor favor = Of(who);
        FavorState state = StateOf(favor);
        if (state == null)
        {
            state = new FavorState { who = who, from = favor.fromNow ? favor.count() : 0 };
            GameProgress.Data.favors.Add(state);
        }
        if (IsReady(favor, state))
            Thank(favor, state);
        if (QuestManager.Instance != null)
            QuestManager.Instance.UpdateQuestUI();
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    private static void Thank(Favor favor, FavorState state)
    {
        state.done = true;
        Mind.Change(Mind.Friend);
        var stats = Object.FindAnyObjectByType<PlayerStats>();
        if (stats != null)
            stats.ReceiveGifts();
        if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification(favor.gift, 6f);
    }

    /// <summary>À appeler quand un compteur change : le journal suit.</summary>
    public static void Refresh()
    {
        if (QuestManager.Instance != null && GameProgress.Data.favors.Exists(s => !s.done))
            QuestManager.Instance.UpdateQuestUI();
    }

    /// <summary>Services en cours, une ligne chacun ; vide s'il n'y en a pas.</summary>
    public static string Journal()
    {
        IEnumerable<string> lines = GameProgress.Data.favors.Where(s => !s.done && Of(s.who) != null).Select(s =>
        {
            Favor favor = Of(s.who);
            if (IsReady(favor, s))
                return $"<color=#8F330F>{s.who} t'attend</color>";
            return $"{s.who} : {favor.goal}" + (favor.target > 1 ? $" ({Progress(favor, s)}/{favor.target})" : "");
        });
        string all = string.Join("\n", lines);
        return all.Length == 0 ? "" : "<color=#8F330F><b>Au village</b></color>\n" + all;
    }

    /// <summary>Le souvenir d'un proche, que le dernier service rendu a réveillé ; une seule fois chacun.</summary>
    public static string TakeMemory()
    {
        FavorState state = GameProgress.Data.favors.Find(s => s.done && !s.remembered);
        if (state == null)
            return null;
        state.remembered = true;
        return Of(state.who)?.memory;
    }

    public static IEnumerable<string> Gifts => All.Where(f => IsDone(f.who)).Select(f => f.gift);

    // ---------------------------------------------------------------- Aides

    public static float Harm => IsDone("Toren") ? 0.9f : 1f;
    public static int Health => IsDone("Elen") ? ElenHealth : 0;
    public static float SkillDelay => IsDone("Jarn") ? 0.9f : 1f;
    public static float Damage => IsDone("Bryn") ? 1.05f : 1f;
    public static bool ShowsSouvenirs => IsDone("Lysa");
    public static float Critical => IsDone("Maela") ? 0.05f : 0f;
    public static float DashCost => IsDone("Syra") ? 0.75f : 1f;

    private static bool chanceUsed;

    /// <summary>Un nouveau donjon commence, ou le héros en est sorti.</summary>
    public static void RestoreSecondChance() => chanceUsed = false;

    /// <summary>Varek relève le héros, une fois par donjon.</summary>
    public static bool TakeSecondChance(Vector3 place)
    {
        if (chanceUsed || string.IsNullOrEmpty(GameProgress.CurrentDungeon) || !IsDone("Varek"))
            return false;
        chanceUsed = true;
        Effects.Burst(place, Effects.Gold, 2f, 50);
        Effects.Ring(place + Vector3.down * 0.8f, Effects.Gold, 4f);
        if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification("Varek t'a relevé\n« Allez. Debout. »");
        return true;
    }
}

/// <summary>Écrit un dialogue en cours de partie, à partir de ses répliques.</summary>
public static class Script
{
    private const string Later = "À plus tard";

    /// <param name="shop">Boutique proposée à la fin, ou null.</param>
    public static DialogueData Write(IReadOnlyList<(string who, string text)> lines, string shop = null, string shopLabel = null)
    {
        var data = ScriptableObject.CreateInstance<DialogueData>();
        data.name = "Dialogue de " + lines[0].who;
        for (int i = 0; i < lines.Count; i++)
        {
            data.dialogueLines.Add(new DialogueLine
            {
                id = i, speakerName = lines[i].who, dialogueText = lines[i].text, nextDialogueId = i + 1 < lines.Count ? i + 1 : -1
            });
        }
        if (shop != null)
        {
            data.dialogueLines[lines.Count - 1].choices = new List<DialogueChoice>
            {
                new DialogueChoice { choiceText = shopLabel, nextDialogueId = -1, opensShop = true, shopType = shop },
                new DialogueChoice { choiceText = Later, nextDialogueId = -1 }
            };
        }
        return data;
    }
}
