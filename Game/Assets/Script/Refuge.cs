using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Le village reprend vie à mesure que les Cœurs battent : chacun ramène un habitant et quelque chose à regarder.
/// La Colère rallume les lanternes, la Tristesse fait fleurir, la Joie tend des fanions, le Stress laisse tourner les moulinets.
/// </summary>
public class Refuge : MonoBehaviour
{
    private class Return
    {
        public Emotion emotion;
        public string who;
        public Vector2 place;
        public string notice;
        public (string who, string text)[] words;
    }

    private const string Hero = "Bob";

    private static readonly Return[] Returns =
    {
        new Return
        {
            emotion = Emotion.Colere, who = "Odon", place = new Vector2(17f, 2f), notice = "Le four s'est rallumé\nOdon est revenu",
            words = new[] { ("Odon", "Le four ne prenait plus. J’ai crié dessus, j’ai tapé dessus. Rien."), ("Odon", "Et ce matin, la flamme était là. Tiens. Il est encore chaud.") }
        },
        new Return
        {
            emotion = Emotion.Tristesse, who = "Nell", place = new Vector2(-11f, 9f), notice = "Il y a des fleurs entre les pavés\nNell est revenue",
            words = new[] { ("Nell", "J’ai lavé les draps de toute la rue. Il a plu trois fois dessus."), ("Nell", "Ça finit toujours par sécher, tu sais.") }
        },
        new Return
        {
            emotion = Emotion.Joie, who = "Pim", place = new Vector2(1f, -3f), notice = "Quelqu'un rit sur la place\nPim est revenu",
            words = new[] { ("Pim", "Halte ! Je suis le roi de la place. Le mot de passe ?"), (Hero, "... Dimanche ?"), ("Pim", "C’est bon. Tu peux passer.") }
        },
        new Return
        {
            emotion = Emotion.Stress, who = "Ivo", place = new Vector2(7f, 17f), notice = "Le vent est retombé\nIvo est revenu",
            words = new[] { ("Ivo", "J’avais tellement de lettres en retard que je n’osais plus sortir."), ("Ivo", "J’en ai porté une. Puis une autre. Le sac est encore lourd. Mais regarde : je marche.") }
        }
    };

    // Ce que disent les autres, au premier Cœur, au deuxième, au troisième, puis au dernier.
    private static readonly Dictionary<string, string[]> News = new Dictionary<string, string[]>
    {
        ["Kael"] = new[]
        {
            "Tu as entendu ? Un battement. Tout le monde s’est arrêté pour écouter.",
            "Cette nuit, j’ai laissé la porte nord ouverte. Pour la première fois.",
            "Je me suis surpris à siffler pendant ma ronde. Ne le répète pas."
        },
        ["Mira"] = new[]
        {
            "On sera un de plus à table, ce soir. J’ai rapproché les chaises.",
            "J’ai retrouvé la nappe du dimanche. Elle était au fond de l’armoire.",
            "Ta sœur a ri, tout à l’heure. Un vrai rire. Je l’ai entendu depuis la cuisine.",
            "Quoi qu’il arrive demain, je te garde une assiette."
        },
        ["Pedro"] = new[]
        {
            "Un client, ce matin. Il a pris son temps. Il a même dit bonjour.",
            "Il me faudrait un deuxième étal. Tu te rends compte ?",
            "On reparle de la fête du village. Je fournis les pommes.",
            "Demain, je ferme plus tôt. J’ai un village à défendre."
        },
        ["Orvan"] = new[]
        {
            "Mes étincelles tiennent plus longtemps, depuis hier. Regarde celle-là.",
            "J’ai dormi sans lampe. À mon âge.",
            "On m’a demandé un tour de magie. J’en connaissais encore un.",
            "Quatre battements. Je les ai comptés deux fois."
        }
    };

    private static readonly Vector2[] LanternPlaces =
    {
        new Vector2(-10f, 24f), new Vector2(3f, 22f), new Vector2(15f, 14f), new Vector2(-15f, 5f), new Vector2(-8f, -1f),
        new Vector2(14f, -4f), new Vector2(26f, -1f), new Vector2(-2f, -14f), new Vector2(-19f, 13f), new Vector2(36f, 1f)
    };
    private static readonly Vector2[] Beds =
    {
        new Vector2(-13f, 11f), new Vector2(9f, 19f), new Vector2(18f, 10f), new Vector2(-9f, 4f), new Vector2(14f, -7f),
        new Vector2(-4f, 25f), new Vector2(22f, -7f), new Vector2(-4f, -15f),
        new Vector2(-16f, 1f), new Vector2(7f, -12f), new Vector2(10f, 7f), new Vector2(28f, 3f)
    };
    private static readonly Vector2[] Masts =
    {
        new Vector2(-12f, 15f), new Vector2(-1f, 18f), new Vector2(11f, 12f), new Vector2(12f, 1f), new Vector2(3f, -9f), new Vector2(-9f, -5f)
    };

    private const float MastScale = 1.35f, MastHeight = 3.5f * MastScale, NightLight = 7f, DayLight = 1f, SignHeight = 2.75f;

    private readonly List<Light> lamps = new List<Light>();
    private readonly List<Transform> wings = new List<Transform>();
    private readonly List<(string name, NPC npc, SpriteRenderer sign)> signs = new List<(string, NPC, SpriteRenderer)>();
    private float nextLook;

    // Les vitres de la grande maison s'éclairent à la tombée du jour.
    private readonly List<(Renderer view, int slot)> panes = new List<(Renderer, int)>();
    private Texture warm;
    private bool? lit;

    // ---------------------------------------------------------------- Paroles

    private static string KeyOf(string who) => who + "/" + Story.HeartsAwake;

    /// <summary>Ce que cet habitant a à dire du dernier Cœur ranimé, ou null.</summary>
    public static DialogueData NewsOf(string who)
    {
        int hearts = Story.HeartsAwake;
        if (hearts == 0 || !News.TryGetValue(who, out string[] lines) || hearts > lines.Length || GameProgress.Data.newsHeard.Contains(KeyOf(who)))
            return null;
        var words = new[] { (who, lines[hearts - 1]) };
        return who == "Orvan" ? Script.Write(words, "Staff", "Voir les bâtons et les sceptres") : Script.Write(words);
    }

    /// <summary>À appeler quand un habitant commence à parler d'autre chose que d'un service.</summary>
    public static void HearNews(string who)
    {
        if (News.ContainsKey(who) && Story.HeartsAwake > 0 && !GameProgress.Data.newsHeard.Contains(KeyOf(who)))
            GameProgress.Data.newsHeard.Add(KeyOf(who));
    }

    /// <summary>Retour jamais annoncé d'un habitant, ou null.</summary>
    public static string TakeArrival()
    {
        Return back = Returns.FirstOrDefault(r => Story.HasGift(r.emotion) && !GameProgress.Data.newsHeard.Contains(r.who));
        if (back == null)
            return null;
        GameProgress.Data.newsHeard.Add(back.who);
        return back.notice;
    }

    // ---------------------------------------------------------------- Décor

    private void Start()
    {
        foreach (Return back in Returns.Where(r => Story.HasGift(r.emotion)))
            Welcome(back);
        if (Story.HasGift(Emotion.Colere))
            LightLanterns();
        if (Story.HasGift(Emotion.Tristesse))
            Bloom();
        if (Story.HasGift(Emotion.Joie))
            HangFlags();
        if (Story.HasGift(Emotion.Stress))
            PlantPinwheels();
        foreach (NPC npc in FindObjectsByType<NPC>(FindObjectsSortMode.None))
            signs.Add((Story.NameOf(npc), npc, null));
        foreach (MeshRenderer view in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (view.name != "Windows" && !view.name.EndsWith("_Lantern"))
                continue;
            Material[] made = view.sharedMaterials;
            for (int i = 0; i < made.Length; i++)
            {
                if (made[i] != null && made[i].name.StartsWith("Window_Panes"))
                {
                    panes.Add((view, i));
                    if (made[i].name.StartsWith("Window_Panes_On"))
                        warm = made[i].mainTexture;
                }
            }
        }
    }

    private void LightWindows(bool night)
    {
        if (lit == night)
            return;
        lit = night;
        var glow = new MaterialPropertyBlock();
        glow.SetColor("_BaseColor", new Color(5f, 4f, 2.8f));
        if (warm != null)
            glow.SetTexture("_BaseMap", warm);
        foreach ((Renderer view, int slot) in panes)
            view.SetPropertyBlock(night ? glow : null, slot);
    }

    private void Welcome(Return back)
    {
        if (!Ground(back.place, 0.6f, out Vector3 place))
            return;
        var body = new GameObject("PNJ_" + back.who);
        body.SetActive(false);
        body.transform.SetParent(transform, false);
        body.transform.SetPositionAndRotation(place, FacingSquare(place));
        var reach = body.AddComponent<SphereCollider>();
        reach.isTrigger = true;
        reach.radius = 2f;
        var npc = body.AddComponent<NPC>();
        npc.npcName = back.who;
        npc.dialogueGroups.Add(new DialogueGroup { dialogueData = Script.Write(back.words) });
        Instantiate(Load(back.who), body.transform, false);
        body.SetActive(true);
    }

    private static GameObject Load(string piece) => Resources.Load<GameObject>("Refuge/" + piece);

    private void LightLanterns()
    {
        foreach (Vector2 spot in LanternPlaces)
        {
            if (!Ground(spot, 0.5f, out Vector3 place))
                continue;
            GameObject post = Instantiate(Load("Lanterne"), place, FacingSquare(place) * Quaternion.Euler(0f, 90f, 0f), transform);
            var lamp = new GameObject("Lueur").AddComponent<Light>();
            lamp.transform.SetParent(post.transform, false);
            lamp.transform.localPosition = new Vector3(-0.64f, 2f, 0f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.72f, 0.38f);
            lamp.range = 11f;
            lamps.Add(lamp);
        }
    }

    private void Bloom()
    {
        foreach (Vector2 spot in Beds)
            if (Ground(spot, 0.8f, out Vector3 place))
                Instantiate(Load("Bac"), place, FacingSquare(place), transform);

        var random = new System.Random(7);
        for (int i = 0; i < 90; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f, far = Mathf.Lerp(9f, 42f, (float)random.NextDouble());
            if (!Ground(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far, 0.35f, out Vector3 place))
                continue;
            var flower = new GameObject("Fleur", typeof(MeshFilter), typeof(MeshRenderer));
            flower.transform.SetParent(transform, false);
            flower.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, angle * 500f, 0f));
            flower.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.9f, (float)random.NextDouble());
            // Les trois premiers modèles de la terre d'eau sont des fleurs.
            flower.GetComponent<MeshFilter>().sharedMesh = WorldFlora.Pick(0, 5f, random.NextDouble() * 0.74);
            flower.GetComponent<MeshRenderer>().sharedMaterial = WorldFlora.Material;
        }
        foreach (Vector2 spot in new[] { new Vector2(-12f, 9f), new Vector2(17f, 9f), new Vector2(2f, 20f) })
        {
            var swarm = new GameObject("Papillons").AddComponent<Critters>();
            swarm.transform.SetParent(transform, false);
            float floor = Ground(spot, 0f, out Vector3 place) ? place.y : 0f;
            swarm.transform.position = new Vector3(spot.x, floor, spot.y);
            swarm.Release(2, false, random, _ => floor);
        }
    }

    private void HangFlags()
    {
        var tops = new List<Vector3>();
        foreach (Vector2 spot in Masts)
        {
            if (!Ground(spot, 0.4f, out Vector3 place))
                continue;
            Instantiate(Load("Mat"), place, Quaternion.identity, transform).transform.localScale = Vector3.one * MastScale;
            tops.Add(place + Vector3.up * MastHeight);
        }
        var colors = new[] { new Color(0.9f, 0.3f, 0.25f), new Color(1f, 0.8f, 0.25f), new Color(0.35f, 0.6f, 0.9f), new Color(0.5f, 0.78f, 0.4f) };
        for (int i = 0; i + 1 < tops.Count; i++)
        {
            var shape = new WorldFlora.Shape(i);
            Vector3 from = tops[i], along = tops[i + 1] - from;
            int flags = Mathf.Max(4, Mathf.RoundToInt(along.magnitude / 0.8f));
            Vector3 Point(float t) => from + along * t + Vector3.down * (Mathf.Sin(t * Mathf.PI) * along.magnitude * 0.05f);
            for (int f = 0; f < flags; f++)
            {
                Vector3 a = Point(f / (float)flags), b = Point((f + 1f) / flags), side = (b - a) * 0.12f;
                shape.Face(a, b, b + Vector3.down * 0.03f, new Color(0.35f, 0.25f, 0.15f), 0f);
                shape.Face(a, b + Vector3.down * 0.03f, a + Vector3.down * 0.03f, new Color(0.35f, 0.25f, 0.15f), 0f);
                shape.Face(a + side, b - side, (a + b) * 0.5f + Vector3.down * 0.5f, colors[(f + i) % colors.Length], 0f);
            }
            var garland = new GameObject("Fanions", typeof(MeshFilter), typeof(MeshRenderer));
            garland.transform.SetParent(transform, false);
            garland.GetComponent<MeshFilter>().mesh = shape.ToMesh();
            garland.GetComponent<MeshRenderer>().sharedMaterial = WorldFlora.Material;
        }
    }

    private void PlantPinwheels()
    {
        var random = new System.Random(4);
        for (int i = 0; i < 40 && wings.Count < 16; i++)
        {
            float angle = i * 2.4f, far = Mathf.Lerp(10f, 34f, (float)random.NextDouble());
            if (!Ground(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far, 0.5f, out Vector3 place))
                continue;
            GameObject stick = Instantiate(Load("Moulinet"), place, FacingSquare(place), transform);
            GameObject wing = Instantiate(Load("Ailes"), stick.transform, false);
            wing.transform.localPosition = new Vector3(0f, 1.7f, 0.06f);
            wing.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.15f, (float)random.NextDouble());
            wings.Add(wing.transform);
        }
    }

    private static Quaternion FacingSquare(Vector3 place) => Quaternion.LookRotation(new Vector3(-place.x, 0f, 2f - place.z));

    /// <summary>Sol du village à cet endroit ; faux si une maison, un mur ou quelqu'un l'occupe.</summary>
    private static bool Ground(Vector2 spot, float room, out Vector3 place)
    {
        place = default;
        var above = new Vector3(spot.x, 1.6f, spot.y);
        if (room > 0f && Physics.CheckCapsule(above, above + Vector3.up * 2f, room, ~0, QueryTriggerInteraction.Ignore))
            return false;
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore) || hit.point.y > 0.4f)
            return false;
        place = hit.point;
        return true;
    }

    // ---------------------------------------------------------------- Vie

    private void Update()
    {
        bool night = GameClock.TimeOfDay < 0.27f || GameClock.TimeOfDay > 0.73f;
        LightWindows(night);
        for (int i = 0; i < lamps.Count; i++)
            lamps[i].intensity = (night ? NightLight : DayLight) * (0.92f + 0.08f * Mathf.Sin(Time.time * 3f + i * 1.7f));
        for (int i = 0; i < wings.Count; i++)
            wings[i].Rotate(0f, 0f, Time.deltaTime * (60f + 45f * Mathf.Sin(Time.time * 0.4f + i)), Space.Self);
        ShowSigns();
    }

    /// <summary>Une petite gemme flotte au-dessus de qui a un service à demander, ou un merci à dire.</summary>
    private void ShowSigns()
    {
        bool look = Time.time >= nextLook;
        if (look)
            nextLook = Time.time + 0.5f;
        Camera eye = Camera.main;
        for (int i = 0; i < signs.Count; i++)
        {
            (string name, NPC npc, SpriteRenderer sign) = signs[i];
            if (npc == null)
                continue;
            if (look)
            {
                bool waits = FinalWave.Running == null && Favors.Awaits(name);
                if (waits && sign == null)
                {
                    sign = new GameObject("Signe").AddComponent<SpriteRenderer>();
                    sign.transform.SetParent(transform, false);
                    sign.sprite = UITheme.Get.gem;
                    sign.color = UITheme.Gold;
                    sign.transform.localScale = Vector3.one * (0.42f / sign.sprite.bounds.size.y);
                    signs[i] = (name, npc, sign);
                }
                if (sign != null)
                    sign.enabled = waits;
            }
            if (sign == null || !sign.enabled || eye == null)
                continue;
            sign.transform.position = npc.transform.position + Vector3.up * (SignHeight + 0.08f * Mathf.Sin(Time.time * 2.5f + i));
            sign.transform.rotation = eye.transform.rotation;
        }
    }
}
