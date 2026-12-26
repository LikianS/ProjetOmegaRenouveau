using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>Ce que les terres offrent à combattre et à faire, et ce qui ne doit jamais bloquer une partie.</summary>
public partial class GameLoopTests
{
    private ChunkManager Lands => Object.FindAnyObjectByType<ChunkManager>();
    private static PlayerController Player => Object.FindAnyObjectByType<PlayerController>();

    private static void Heal() => Stats.currentHealth = Stats.baseStats.maxHealth;

    private IEnumerator Settle()
    {
        yield return Wait(0.2f);
        yield return Until(() => Get<List<Vector2Int>>(Lands, "pendingChunks").Count == 0, "zones chargées");
        yield return Wait(0.4f);
    }

    /// <summary>Se rend dans un cercle de pierres, sans autre ennemi autour.</summary>
    private IEnumerator GoToTrial(int land, int kind)
    {
        WorldMap.Trial spot = Lands.Map.trials.First(t => t.biome == land && t.kind == kind);
        MovePlayer(spot.position + Vector3.forward * 2f + Vector3.up * 1.2f);
        yield return Settle();
        foreach (var enemy in Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None))
            Object.Destroy(enemy.gameObject);
        yield return null;
    }

    private static TrialSite Site(int land, int kind, WorldMap map)
    {
        Vector3 place = map.trials.First(t => t.biome == land && t.kind == kind).position;
        return Object.FindObjectsByType<TrialSite>(FindObjectsSortMode.None).First(s => (s.transform.position - place).magnitude < 0.5f);
    }

    private EnemyBody Call(Species kind, Vector3 place)
    {
        BiomeProfile biome = Lands.BiomeOf(Story.Lands.First(l => l.emotion == kind.emotion).biome);
        Assert.IsTrue(NavMesh.SamplePosition(place, out NavMeshHit hit, 4f, NavMesh.AllAreas), "sol pour " + kind.name);
        GameObject enemy = WorldChunk.Summon(kind.BodyAmong(biome.enemies), hit.position, Quaternion.identity, null, biome);
        kind.Turn(enemy);
        return enemy.GetComponent<EnemyBody>();
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator Species_EachHasItsAttack() => Flatten(SpeciesSteps());

    private IEnumerator SpeciesSteps()
    {
        yield return Play(World);
        yield return StartGame();
        foreach (Species kind in Species.All)
        {
            int land = System.Array.FindIndex(WorldBiomes(), b => Story.Of(b).emotion == kind.emotion);
            yield return GoToTrial(land, TrialSite.Nightmare);
            Vector3 center = Site(land, TrialSite.Nightmare, Lands.Map).transform.position;
            EnemyBody body = Call(kind, center + Vector3.forward * 5f);
            var trait = body.GetComponent<MonsterTrait>();
            Assert.AreEqual(kind.name, body.GetComponent<MonsterLook>().body.sharedMesh.name);
            Assert.AreEqual(kind.name, body.Title);
            Assert.AreEqual(body.GetComponent<MonsterLook>().body.bones.Length, kind.Model.bindposes.Length);
            Vector3 stand = center + Vector3.back * 1.5f + Vector3.up * 1.1f;
            MovePlayer(stand);
            Time.timeScale = 2f;

            if (kind.trait == typeof(SplitterTrait))
            {
                yield return Wait(0.3f);
                body.TakeDamage(100000);
                List<EnemyBody> small = Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None).Where(e => !e.IsDead).ToList();
                Assert.AreEqual(3, small.Count, "trois petites");
                yield return Wait(0.5f);
                Assert.IsTrue(small.All(e => e.agent.isOnNavMesh && e.GetComponent<MonsterLook>().body.sharedMesh == kind.Model));
                small.ForEach(e => e.TakeDamage(100000));
                Assert.IsFalse(Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None).Any(e => !e.IsDead), "elles n'ont pas de descendance");
                Time.timeScale = 1f;
                continue;
            }

            EnemyBody friend = null;
            if (kind.trait == typeof(HealerTrait))
            {
                friend = Call(Species.Of(kind.emotion, true), center + Vector3.right * 5f);
                Object.DestroyImmediate(friend.GetComponent<MonsterTrait>());
                yield return null;
                friend.TakeDamage(friend.maxHealth / 2);
            }
            float ratio = friend != null ? friend.HealthRatio : 0f;
            yield return Until(() =>
            {
                Heal();
                return trait == null || body.IsDead || trait.Done > 0;
            }, "attaque de " + kind.name, 25f);
            Assert.IsTrue(kind.trait == typeof(BurstTrait) || !body.IsDead, kind.name + " survit à son attaque");
            if (friend != null)
                Assert.Greater(friend.HealthRatio, ratio, "alliée soignée");
            if (kind.trait == typeof(PuddleTrait))
            {
                Puddle puddle = Object.FindAnyObjectByType<Puddle>();
                Assert.IsNotNull(puddle, "flaque");
                MovePlayer(puddle.transform.position + Vector3.up * 1.1f);
                yield return Until(() => Get<float>(Player, "slowUntil") > Time.time, "la flaque ralentit", 3f);
            }

            // Étourdi au milieu de son attaque, il s'arrête, et ses zones avec lui.
            if (kind.trait != typeof(BurstTrait))
            {
                if (friend != null)
                    friend.TakeDamage(Mathf.RoundToInt(friend.maxHealth * 0.4f));
                yield return Until(() =>
                {
                    Heal();
                    if (!trait.Busy && Flat(Player.transform.position - body.transform.position) < 3.6f)
                        MovePlayer(center + (body.transform.position.z > center.z ? Vector3.back : Vector3.forward) * 4.5f + Vector3.up * 1.1f);
                    return trait.Busy;
                }, "nouvelle attaque de " + kind.name, 25f);
                yield return Wait(0.2f);
                body.Stun(1f);
                Assert.IsFalse(trait.Busy, kind.name + " interrompu");
                Assert.IsTrue(body.IsStunned, kind.name + " étourdi");
                yield return Wait(0.1f);
                Assert.IsNull(Object.FindAnyObjectByType<DangerZone>(), "zones éteintes");
                Assert.IsTrue(body.agent.isOnNavMesh && body.GetComponent<MonsterLook>().body.enabled, "au sol et visible");
                yield return Until(() => !body.IsStunned, "il se remet", 5f);
            }
            Time.timeScale = 1f;
        }
    }

    private BiomeProfile.BiomeType[] WorldBiomes() => Enumerable.Range(0, 4)
        .Select(i => Site0(i)).ToArray();

    private BiomeProfile.BiomeType Site0(int land) => land switch
    {
        0 => BiomeProfile.BiomeType.Water,
        1 => BiomeProfile.BiomeType.Fire,
        2 => BiomeProfile.BiomeType.Earth,
        _ => BiomeProfile.BiomeType.Air
    };

    [UnityTest, Timeout(300000)]
    public IEnumerator Trials_AreWonByTheirRulesAndPayOnce() => Flatten(TrialSteps());

    private IEnumerator TrialSteps()
    {
        yield return Play(World);
        yield return StartGame();
        int won = 0;
        for (int land = 0; land < 4; land++)
        {
            yield return GoToTrial(land, TrialSite.Emotion);
            TrialSite site = Site(land, TrialSite.Emotion, Lands.Map);
            Vector3 center = site.transform.position;
            MovePlayer(center + Vector3.forward * 1.8f + Vector3.up * 1.1f);
            yield return Wait(0.2f);
            yield return Press(Key.E);
            Assert.IsNotNull(site.Running, "la touche E lance l'épreuve");
            Assert.AreSame(site.Running, RoomGoal.Current);
            yield return Wait(0.3f);
            Assert.IsNotNull(GameObject.Find("Objective"), "objectif affiché");

            // S'éloigner y renonce, sans rien coûter ni rapporter.
            int gold = Stats.baseStats.gold, energy = Mind.Energy;
            if (land == 0)
            {
                Time.timeScale = 3f;
                // Sur la terre ferme : d'un lac, il serait ramené dans le cercle.
                Vector3 far = Enumerable.Range(0, 36).Select(i => center + Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward * 18f)
                    .First(p => Lands.Map.At(p.x, p.z).height > WorldMap.DryLevel + 1f);
                far.y = Lands.Map.At(far.x, far.z).height + 1.2f;
                MovePlayer(far);
                yield return Until(() => site.Running == null, "abandon", 6f);
                Assert.IsNull(RoomGoal.Current);
                Assert.IsFalse(site.Won);
                Assert.AreEqual(gold, Stats.baseStats.gold);
                Time.timeScale = 1f;
                MovePlayer(center + Vector3.forward * 1.8f + Vector3.up * 1.1f);
                yield return Wait(0.2f);
                yield return Press(Key.E);
                yield return Wait(0.1f);
            }

            Trial trial = site.Running;
            Time.timeScale = 2f;
            int lamp = 0;
            yield return Until(() =>
            {
                Heal();
                if (trial is LanternTrial lanterns)
                    MovePlayer(lanterns.Lantern(lamp++ / 8 % 5) + Vector3.up * 1.1f);
                else if (trial is FireflyTrial flies)
                    MovePlayer(new Vector3(flies.Firefly.x, center.y + 1.1f, flies.Firefly.z));
                else if (trial is OrderTrial order && lamp++ % 6 == 0)
                    MovePlayer((lamp % 12 == 1 ? center : order.Next) + Vector3.up * 1.1f);
                return site.Running == null;
            }, "épreuve de la terre " + land, 40f);
            Time.timeScale = 1f;
            Assert.IsTrue(site.Won, "épreuve gagnée " + land);
            Assert.AreEqual(gold + Trial.EmotionGold, Stats.baseStats.gold);
            Assert.AreEqual(Mathf.Min(Mind.Max, energy + Mind.Trial), Mind.Energy);
            Assert.AreEqual(++won, SaveManager.LoadGame().progress.trials.Count);

            MovePlayer(center + Vector3.forward * 1.8f + Vector3.up * 1.1f);
            yield return Wait(0.2f);
            yield return Press(Key.E);
            Assert.IsNull(site.Running, "une seule fois");
        }
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator Trials_NightmaresCanBeBeaten() => Flatten(NightmareSteps());

    private IEnumerator NightmareSteps()
    {
        yield return Play(World);
        yield return StartGame();
        for (int land = 0; land < 4; land++)
        {
            yield return GoToTrial(land, TrialSite.Nightmare);
            TrialSite site = Site(land, TrialSite.Nightmare, Lands.Map);
            int gold = Stats.baseStats.gold, most = 0;
            Trial trial = site.Begin();
            Time.timeScale = 2f;
            var kinds = new HashSet<string>();
            yield return Until(() =>
            {
                Heal();
                List<EnemyBody> left = trial == null ? new List<EnemyBody>() : trial.GetComponentsInChildren<EnemyBody>().Where(e => !e.IsDead).ToList();
                left.ForEach(e => kinds.Add(e.Title ?? ""));
                most = Mathf.Max(most, left.Count);
                if (left.Count > 0 && Time.frameCount % 20 == 0)
                    left[0].TakeDamage(100000);
                return site.Running == null;
            }, "cauchemar de la terre " + land, 40f);
            Time.timeScale = 1f;
            Assert.IsTrue(site.Won);
            Assert.GreaterOrEqual(most, 3, "seconde vague plus forte");
            Assert.IsTrue(kinds.Any(k => k.EndsWith("meneur")), "un meneur");
            Assert.AreEqual(gold + Trial.NightmareGold, Stats.baseStats.gold);
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_PlantsHelpOnce() => Flatten(PlantSteps());

    private IEnumerator PlantSteps()
    {
        yield return Play(World);
        yield return StartGame();
        foreach (WorldMap.Trial spot in Lands.Map.trials)
        {
            MovePlayer(spot.position + Vector3.up * 3f);
            yield return Settle();
            Remedy plant = Object.FindAnyObjectByType<Remedy>();
            if (plant == null)
                continue;
            int land = Get<int>(plant, "land");
            Vector3 place = plant.transform.position;
            foreach (var enemy in Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None))
                Object.Destroy(enemy.gameObject);
            Stats.currentHealth = Stats.baseStats.maxHealth / 2;
            Stats.currentStamina = 1f;
            float speed = Stats.SpeedMultiplier;
            MovePlayer(place + Vector3.right * 1f + Vector3.up * 1.4f);
            yield return Wait(0.2f);
            yield return Press(Key.E);
            yield return Wait(0.1f);
            Assert.IsTrue(plant == null, "plante cueillie");
            if (land == 0)
                Assert.GreaterOrEqual(Stats.CurrentHealth, Stats.baseStats.maxHealth * 0.8f);
            else if (land == 2)
                Assert.AreEqual(Stats.baseStats.maxStamina, Stats.currentStamina, 1f);
            else if (land == 3)
                Assert.Greater(Stats.SpeedMultiplier, speed * 1.1f);

            MovePlayer(-place + Vector3.up * 30f);
            yield return Settle();
            MovePlayer(place + Vector3.up * 2f);
            yield return Settle();
            Assert.IsFalse(Object.FindObjectsByType<Remedy>(FindObjectsSortMode.None).Any(r => (r.transform.position - place).magnitude < 1f), "pas deux fois");
            yield break;
        }
        Assert.Fail("aucune plante près des épreuves");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_CliffsAreNotSafeGround() => Flatten(CliffSteps());

    private IEnumerator CliffSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return GoToTrial(3, TrialSite.Emotion);
        yield return Wait(1f);
        var ground = Player.GetComponent<SafeGround>();
        Vector3 firm = Player.transform.position;
        int held = 0;
        for (float reach = 8f; reach < 40f && held < 3; reach += 1f)
            for (int turn = 0; turn < 360 && held < 3; turn += 10)
            {
                Vector3 above = firm + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * reach + Vector3.up * 40f;
                if (!Physics.Raycast(above, Vector3.down, out RaycastHit wall, 80f, ~0, QueryTriggerInteraction.Ignore)
                    || Vector3.Angle(wall.normal, Vector3.up) < 60f || !wall.collider.name.Contains("Chunk"))
                    continue;
                Heal();
                MovePlayer(wall.point + wall.normal * 0.6f + Vector3.up * 0.7f);
                bool touched = false;
                for (float end = Time.time + 0.7f; Time.time < end;)
                {
                    touched |= Player.characterController.isGrounded;
                    yield return null;
                }
                if (!touched)
                    continue;
                held++;
                Assert.IsTrue(ground.Rescue());
                Assert.IsTrue(Physics.Raycast(Player.transform.position, Vector3.down, out RaycastHit floor, 3f, ~0, QueryTriggerInteraction.Ignore), "un sol sous le héros");
                Assert.LessOrEqual(Vector3.Angle(floor.normal, Vector3.up), 45f, "jamais ramené sur une paroi");
                yield return Wait(0.5f);
            }
        Assert.Greater(held, 0, "aucune paroi essayée");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_NobodyStaysLost() => Flatten(LostSteps());

    private IEnumerator LostSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return GoToTrial(0, TrialSite.Emotion);
        var ground = Player.GetComponent<SafeGround>();
        yield return Wait(1f);
        Vector3 firm = Player.transform.position;

        // Sous le monde, puis au fond d'un lac.
        MovePlayer(firm + Vector3.down * 60f);
        yield return Until(() => ground.Rescues == 1, "ramené du vide", 8f);
        ChunkManager world = Lands;
        yield return Wait(0.5f);
        Assert.Less((Player.transform.position - firm).magnitude, 4f, "au dernier sol sûr");
        WorldMap map = Lands.Map;
        Vector3 lake = default;
        for (int x = -250; x < 250 && lake == default; x += 3)
            for (int z = -250; z < 250 && lake == default; z += 3)
            {
                WorldMap.Sample s = map.At(x, z);
                if (s.biome == 0 && s.height < WorldMap.LiquidLevel - 1.6f && s.radius < map.limitRadius - 10f && s.radius > map.villageRadius + 10f)
                    lake = new Vector3(x, s.height + 1.2f, z);
            }
        if (lake != default)
        {
            Heal();
            MovePlayer(new Vector3(lake.x, WorldMap.LiquidLevel + 4f, lake.z)); // il y tombe
            yield return Until(() => ground.Rescues == 2, "ramené du lac", 8f);
            yield return Wait(0.3f);
            Assert.Greater(Player.transform.position.y, WorldMap.LiquidLevel, "hors de l'eau");
            Assert.Greater(Stats.CurrentHealth, 0);
            Assert.AreSame(world, Lands, "le monde n'est pas rechargé");
            Assert.IsFalse(ScreenFader.IsFading);
        }

        // Un ennemi projeté hors du sol y revient, et un recul ne l'en sort pas.
        yield return GoToTrial(2, TrialSite.Emotion);
        Vector3 center = Site(2, TrialSite.Emotion, Lands.Map).transform.position;
        foreach (Species kind in Species.Of(Emotion.Joie))
        {
            EnemyBody body = Call(kind, center + Vector3.right * 4f);
            Object.DestroyImmediate(body.GetComponent<MonsterTrait>());
            yield return Wait(0.3f);
            body.agent.enabled = false;
            body.transform.position += Vector3.up * 25f;
            body.agent.enabled = true;
            yield return Until(() => body.agent.isOnNavMesh, kind.name + " revenu au sol", 5f);
            for (int i = 0; i < 6; i++)
            {
                body.TakeDamage(1, Vector3.right, 12f);
                yield return Wait(0.2f);
            }
            Assert.IsTrue(body.agent.isOnNavMesh, "toujours au sol");
            Object.Destroy(body.gameObject);
        }
    }

    /// <summary>Une longue séance accélérée : toutes les terres, tous les monstres, tous les coups. La moindre erreur fait échouer.</summary>
    [UnityTest, Timeout(300000)]
    public IEnumerator Stability_LongSessionThroughEveryLand() => Flatten(StabilitySteps());

    private IEnumerator StabilitySteps()
    {
        yield return Play(World);
        yield return StartGame();
        var random = new System.Random(5);
        var met = new HashSet<string>();
        int fights = 0;
        List<Vector3> places = Lands.Map.camps.Select(c => c.position).Concat(Lands.Map.trials.Select(t => t.position))
            .Concat(Lands.Map.souvenirs.Select(s => s.position)).OrderBy(_ => random.Next()).ToList();
        float end = Time.realtimeSinceStartup + 60f;
        for (int stop = 0; Time.realtimeSinceStartup < end; stop++)
        {
            Time.timeScale = 1f;
            Vector3 place = places[stop % places.Count];
            MovePlayer(place + Vector3.up * 1.4f);
            yield return Settle();
            Time.timeScale = 3f;
            TrialSite near = Object.FindObjectsByType<TrialSite>(FindObjectsSortMode.None).FirstOrDefault(t => (t.transform.position - place).magnitude < 1f);
            if (near != null && !near.Won && RoomGoal.Current == null)
                near.Begin();
            float leave = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < leave)
            {
                Heal();
                foreach (var enemy in Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None))
                {
                    met.Add(enemy.Title ?? "");
                    int draw = random.Next(60);
                    if (draw == 0)
                        enemy.TakeDamage(random.Next(5, 60), Random.insideUnitSphere, random.Next(0, 6));
                    else if (draw == 1)
                        enemy.Stun(0.6f);
                    else if (draw == 2)
                        Combat.Hurt(enemy.transform, 20, enemy.transform.position + Vector3.right, 2f);
                }
                if (random.Next(20) == 0)
                    MovePlayer(place + new Vector3(random.Next(-6, 7), 2f, random.Next(-6, 7)));
                fights++;
                yield return null;
            }
            foreach (var enemy in Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None))
            {
                Vector3 p = enemy.transform.position;
                Assert.IsFalse(float.IsNaN(p.x) || p.y < -25f || p.y > 120f, $"{enemy.name} hors du monde : {p}");
            }
            Assert.IsFalse(Stats.IsDead);
        }
        Time.timeScale = 1f;
        Debug.Log($"[séance] {fights} images, rencontrés : {string.Join(", ", met.OrderBy(m => m))}");
        Assert.GreaterOrEqual(met.Count(m => Species.All.Any(s => m.StartsWith(s.name))), 6, string.Join(", ", met));
    }
}
