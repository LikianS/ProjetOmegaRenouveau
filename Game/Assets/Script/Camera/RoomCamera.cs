using Cinemachine;
using Cinemachine.Utility;
using UnityEngine;

/// <summary>
/// Garde le héros et ses ennemis visibles dans les salles étroites.
/// Un mur vu de derrière est invisible : tant que rien ne cache le héros, la caméra garde ses distances.
/// Sinon elle reste dans la pièce, mais monte et regarde par-dessus lui au lieu de se coller à son dos.
/// </summary>
public class RoomCamera : CinemachineExtension
{
    [Tooltip("Hauteur au-dessus du héros quand la caméra est retenue par un mur")]
    public float raisedHeight = 3.2f;
    [Tooltip("Inclinaison à ne pas dépasser alors, pour voir devant le héros et pas seulement ses pieds")]
    public float raisedPitch = 46f;
    [Tooltip("Temps pendant lequel elle reste retenue une fois la vue dégagée, pour ne pas osciller")]
    public float hold = 0.3f;

    [Tooltip("Un pilier qui ne fait que passer devant le héros ne déplace pas la caméra")]
    public float patience = 0.15f;

    private const float Skin = 0.2f;
    private const float PullTime = 0.3f, ReleaseTime = 0.45f;

    private static readonly RaycastHit[] hits = new RaycastHit[16];

    private class View
    {
        public Vector3 shift;
        public float raised;
        public float hiddenFor;
        public float heldUntil;
        public Vector3 heldShift;
    }

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
        ref CameraState state, float deltaTime)
    {
        if (VirtualCamera.Follow == null)
            return;
        View view = GetExtraState<View>(vcam);

        if (stage == CinemachineCore.Stage.Body)
        {
            bool settled = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            Vector3 wanted = state.CorrectedPosition;
            Vector3 shift = Place(VirtualCamera.Follow.position, wanted, out bool pulled) - wanted;
            view.hiddenFor = pulled ? view.hiddenFor + Mathf.Max(0f, deltaTime) : 0f;
            if (pulled && settled && view.raised < 0.01f && view.hiddenFor < patience)
            {
                pulled = false;
                shift = Vector3.zero;
            }
            if (pulled)
            {
                view.heldUntil = Time.time + hold;
                view.heldShift = shift;
            }
            else if (settled && Time.time < view.heldUntil)
            {
                pulled = true;
                shift = view.heldShift;
            }

            float time = pulled ? PullTime : ReleaseTime;
            view.shift += settled ? Damper.Damp(shift - view.shift, time, deltaTime) : shift - view.shift;
            float goal = pulled ? 1f : 0f;
            view.raised += settled ? Damper.Damp(goal - view.raised, time, deltaTime) : goal - view.raised;
            state.PositionCorrection += view.shift;
        }
        else if (stage == CinemachineCore.Stage.Aim && view.raised > 0.01f)
        {
            state.RawOrientation = Tilt(state.RawOrientation, view.raised);
        }
    }

    /// <summary>Où mettre la caméra pour voir le héros, au plus près de la place voulue.</summary>
    public Vector3 Place(Vector3 hero, Vector3 wanted, out bool pulled)
    {
        // Comme à l'image, une face vue de dos ne compte pas.
        pulled = Nearest(wanted, hero, 0f, out _);
        if (!pulled)
            return wanted;

        Vector3 back = wanted - hero;
        float reach = Nearest(hero, wanted, Skin, out float wall) ? wall / back.magnitude : 1f;
        if (reach >= 1f)
        {
            // Rien du côté du héros : l'obstacle ne se voit que de la caméra, elle passe devant.
            Nearest(wanted, hero, 0f, out float cover);
            reach = Mathf.Clamp01(1f - (cover + Skin) / back.magnitude);
        }
        float height = Mathf.Lerp(raisedHeight, back.y, reach);
        Vector3 foot = hero + new Vector3(back.x, 0f, back.z) * reach;
        if (Nearest(foot, foot + Vector3.up * (height + Skin), 0f, out float ceiling))
            height = Mathf.Max(0f, ceiling - Skin);
        return foot + Vector3.up * height;
    }

    /// <summary>Relève le regard vers ce qui se passe devant le héros.</summary>
    public Quaternion Tilt(Quaternion look, float amount)
    {
        Vector3 angles = look.eulerAngles;
        float pitch = Mathf.DeltaAngle(0f, angles.x);
        angles.x = Mathf.Lerp(pitch, Mathf.Min(pitch, raisedPitch), amount);
        return Quaternion.Euler(angles);
    }

    /// <summary>Premier décor rencontré : ni le héros, ni les ennemis, ni les zones sans matière.</summary>
    private static bool Nearest(Vector3 from, Vector3 to, float radius, out float distance)
    {
        Vector3 way = to - from;
        distance = way.magnitude;
        if (distance < 0.01f)
            return false;
        way /= distance;
        int count = radius > 0f
            ? Physics.SphereCastNonAlloc(from, radius, way, hits, distance, 1, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(from, way, hits, distance, 1, QueryTriggerInteraction.Ignore);
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            Collider part = hits[i].collider;
            if (hits[i].distance >= distance || part.CompareTag("Player") || part.attachedRigidbody != null || Combat.LivingEnemy(part) != null)
                continue;
            distance = hits[i].distance;
            found = true;
        }
        return found;
    }
}
