using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Ramène le héros sur la terre ferme s'il tombe là d'où il ne pourrait pas remonter : lac, lave ou trou dans le décor.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class SafeGround : MonoBehaviour
{
    private const float NoteDelay = 0.4f, SinkTime = 0.6f, RoomFall = 18f, NearShore = 30f;
    private const int LavaBurn = 15, Chill = 5;

    private PlayerController hero;
    private Vector3 firm;
    private bool known;
    private float nextNote, sinking;

    /// <summary>Nombre de fois où il a fallu le ramener.</summary>
    public int Rescues { get; private set; }

    private void Awake() => hero = GetComponent<PlayerController>();

    private void Update()
    {
        if (hero.playerStats == null || hero.playerStats.IsDead || !hero.characterController.enabled)
            return;
        Vector3 here = transform.position;
        WorldMap map = ChunkManager.CurrentMap;
        bool wild = map != null && new Vector2(here.x, here.z).magnitude > map.villageRadius;
        WorldMap.Sample ground = wild ? map.At(here.x, here.z) : default;

        if (hero.characterController.isGrounded && !hero.IsDashing && Time.time >= nextNote && (!wild || ground.height > WorldMap.DryLevel + 0.6f) && CanWalk(here, wild))
        {
            nextNote = Time.time + NoteDelay;
            firm = here;
            known = true;
        }
        if (!known)
            return;

        // Le fond du vide a déjà sa propre issue ; en dessous, plus rien ne l'arrêterait.
        bool liquid = wild && ground.biome < 2 && here.y < WorldMap.LiquidLevel;
        bool fallen = here.y < (map != null ? WorldMap.VoidFloor - 10f : firm.y - RoomFall);
        sinking = liquid || fallen ? sinking + Time.deltaTime : 0f;
        if (sinking < SinkTime)
            return;
        sinking = 0f;
        Bring(liquid, ground.biome);
    }

    /// <summary>
    /// Une paroi raide où l'on glisse n'est pas un sol sûr : y ramener le héros le ferait retomber sans fin.
    /// Dans le monde ouvert, il faut aussi que les monstres puissent y marcher.
    /// </summary>
    private bool CanWalk(Vector3 here, bool wild)
    {
        if (!Physics.Raycast(here, Vector3.down, out RaycastHit floor, 2f, ~0, QueryTriggerInteraction.Ignore)
            || Vector3.Angle(floor.normal, Vector3.up) > hero.characterController.slopeLimit)
            return false;
        return !wild || NavMesh.SamplePosition(floor.point, out _, 0.5f, NavMesh.AllAreas);
    }

    /// <summary>Tombé dans un lac, la lave ou le vide du monde ouvert. Faux s'il n'y a nulle part où le ramener.</summary>
    public bool Rescue()
    {
        WorldMap map = ChunkManager.CurrentMap;
        if (map == null || !known || hero.playerStats.IsDead)
            return false;
        Bring(true, map.At(transform.position.x, transform.position.z).biome);
        return true;
    }

    private void Bring(bool hurts, int land)
    {
        Vector3 here = transform.position, back = firm;
        // La dernière terre foulée peut être loin : la berge la plus proche convient mieux.
        if (hurts && Vector3.Distance(new Vector3(here.x, firm.y, here.z), firm) > NearShore
            && NavMesh.SamplePosition(here, out NavMeshHit shore, NearShore, NavMesh.AllAreas))
            back = shore.position + Vector3.up * 1.2f;
        hero.characterController.enabled = false;
        transform.position = back + Vector3.up * 0.1f;
        Physics.SyncTransforms();
        hero.characterController.enabled = true;
        hero.Land();
        Rescues++;
        if (!hurts)
            return;
        bool lava = land == 1;
        Effects.Burst(back, lava ? Effects.Fire : Effects.Frost, 1.5f, 40);
        // Une maladresse blesse, mais ne tue pas.
        int harm = Mathf.Min(lava ? LavaBurn : Chill, hero.playerStats.CurrentHealth - 1);
        if (harm > 0)
            hero.playerStats.TakeDamage(harm);
    }
}
