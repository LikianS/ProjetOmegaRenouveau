using System.Collections;
using UnityEngine;

/// <summary>
/// Cœur d'une terre : il apparaît quand la salle est résolue, et ne se ranime que si le héros porte l'aura de son émotion.
/// </summary>
public class BiomeHeart : RoomGoal
{
    private const float AwakeTime = 1.5f;

    private Story.Land land;
    private ParticleSystem orb;

    public override string Objective => $"Le Cœur {land.of} s'éveille : réponds-lui par ton aura [{GameInput.EmotionLabel(land.emotion)}]";

    public static BiomeHeart Appear(Story.Land land)
    {
        var player = GameObject.FindWithTag("Player").transform;
        Vector3 eye = player.position + Vector3.up * 0.6f;
        // Devant le héros et sur le côté, pour qu'il ne le cache pas ; sans traverser un mur.
        Vector3 way = Quaternion.Euler(0f, 35f, 0f) * player.forward;
        float room = Physics.SphereCast(eye, 0.4f, way, out RaycastHit wall, 3f, ~0, QueryTriggerInteraction.Ignore) ? wall.distance : 3f;

        var heart = new GameObject("Coeur").AddComponent<BiomeHeart>();
        heart.land = land;
        heart.transform.position = eye + way * room;
        heart.orb = Effects.Orb(heart.transform, land.color);
        Effects.Burst(heart.transform.position, land.color, 1f);
        SoundManager.Instance?.PlayDialogueSound();
        heart.StartCoroutine(heart.Await());
        return heart;
    }

    private IEnumerator Await()
    {
        yield return new WaitForSeconds(AwakeTime);
        var aura = FindAnyObjectByType<EmotionAuraController>();
        while (aura != null && aura.currentEmotion != land.emotion)
            yield return null;

        ParticleSystem.MainModule main = orb.main;
        main.startSize = 1.6f;
        Effects.Burst(transform.position, land.color, 3f, 80);
        Effects.Ring(transform.position + Vector3.down * 1.4f, land.color, 6f);
        SoundManager.Instance?.PlayItemPickup();
        yield return new WaitForSeconds(AwakeTime);
        Complete();
    }
}
