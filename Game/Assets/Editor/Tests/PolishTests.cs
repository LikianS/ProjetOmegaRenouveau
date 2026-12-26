using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>Les sensations de combat, le ciel et l'ambiance des salles.</summary>
public partial class GameLoopTests
{
    [UnityTest, Timeout(240000)]
    public IEnumerator Combat_ForgivesTimingAndAim() => Flatten(CombatFeelSteps());

    private IEnumerator CombatFeelSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel("DonjonMob");
        Calm();
        var foes = Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None);
        foreach (EnemyBody other in foes)
            other.gameObject.SetActive(false);
        EnemyBody foe = foes.OfType<MeleeEnemyController>().First();
        foe.gameObject.SetActive(true);
        foe.agent.enabled = false;
        foe.SetHealth(100000);
        int hits = 0;
        foe.Hurt += () => hits++;
        Stats.ChooseHero(Hero.Knight);
        yield return Wait(0.3f);

        var player = Object.FindAnyObjectByType<PlayerController>();
        Vector3 ahead = player.transform.forward;
        foe.transform.position = player.transform.position + Quaternion.Euler(0f, 45f, 0f) * ahead * 1.6f - Vector3.up;
        Physics.SyncTransforms();
        Stats.currentStamina = Stats.baseStats.maxStamina;

        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;
        yield return Click(mouse);
        Vector3 way = foe.transform.position - player.transform.position;
        way.y = 0f;
        Assert.Less(Vector3.Angle(player.transform.forward, way), 5f, "le coup se tourne vers l'ennemi presque en face");
        yield return Until(() => hits > 0, "le premier coup porte", 2f);
        Assert.IsTrue(foe.GetComponentInChildren<SkinnedMeshRenderer>().HasPropertyBlock(), "l'ennemi touché s'éclaire");

        var busy = typeof(PlayerController).GetField("isAttacking", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsTrue((bool)busy.GetValue(player), "le premier geste n'est pas fini");
        yield return Wait(0.15f);
        Assert.IsFalse(foe.GetComponentInChildren<SkinnedMeshRenderer>().HasPropertyBlock(), "puis il reprend ses couleurs");
        int before = hits;
        yield return Click(mouse);
        yield return Until(() => hits > before, "un appui donné trop tôt n'est pas perdu", 2f);
        yield return Wait(0.8f);
        Assert.AreEqual(1f, player.animator.speed, "le geste reprend sa vitesse");
        InputSystem.RemoveDevice(mouse);
    }

    private static IEnumerator Click(Mouse mouse)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return null;
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator Sky_FollowsTheHour() => Flatten(SkySteps());

    private IEnumerator SkySteps()
    {
        yield return Play(World);
        yield return StartGame();
        var cycle = Object.FindAnyObjectByType<DayNightCycle>();
        Assert.AreEqual("Custom/WorldSky", RenderSettings.skybox.shader.name);

        yield return SetHour(1, 59);
        Color late = RenderSettings.ambientSkyColor, far = RenderSettings.fogColor;
        yield return SetHour(2, 1);
        Assert.Less(((Vector4)(RenderSettings.ambientSkyColor - late)).magnitude + ((Vector4)(RenderSettings.fogColor - far)).magnitude, 0.02f,
            "la nuit ne change pas d'un coup");
        Assert.Greater(cycle.sunLight.intensity, 0.3f, "la lune éclaire");

        foreach (int hour in new[] { 0, 3, 6, 8, 12, 17, 20, 22 })
        {
            yield return SetHour(hour, 30);
            Assert.Less(cycle.sunLight.transform.forward.y, 0.001f, $"la lumière vient d'en haut à {hour} h 30");
            Color.RGBToHSV(cycle.sunLight.color, out _, out float saturation, out _);
            Assert.Less(saturation, 0.8f, $"une lumière qui laisse voir toutes les couleurs à {hour} h 30");
        }
        yield return SetHour(12, 0);
        Assert.Greater(DayNightCycle.Daylight, 0.99f);
    }

    private static IEnumerator SetHour(int hour, int minute)
    {
        GameClock.Source = () => new System.DateTime(2026, 6, 5, hour, minute, 0);
        yield return null;
        yield return null;
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator Rooms_AllHaveTheirMood() => Flatten(MoodSteps());

    private IEnumerator MoodSteps()
    {
        yield return Play(World);
        yield return StartGame();
        foreach (string room in Story.Lands.SelectMany(l => new[] { l.sealRoom, l.heartRoom }).Distinct())
        {
            yield return Travel(room);
            Assert.AreEqual(1, Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Count(v => v.isGlobal && v.gameObject.scene.name == room), $"un seul réglage d'image dans {room}");
            Assert.IsTrue(RenderSettings.fog, $"une brume dans {room}");
            Assert.AreEqual(FogMode.ExponentialSquared, RenderSettings.fogMode, room);
        }
    }
}
