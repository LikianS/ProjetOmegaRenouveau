using UnityEngine;

/// <summary>Corde de l'arc : elle suit la main qui la tire, avec une flèche encochée, puis se détend au départ du tir.</summary>
public class BowString : MonoBehaviour
{
    public LineRenderer line;

    [Tooltip("Flèche encochée, visible seulement pendant que la corde est tendue")]
    public Transform arrow;

    [Tooltip("Milieu de la corde au repos ; ses bouts sont de part et d'autre, le long de l'axe Z")]
    public Vector3 rest = new Vector3(0.26f, 0f, 0f);
    public float halfLength = 0.6f;

    private HeroRig rig;

    private void Start() => rig = GetComponentInParent<HeroRig>();

    private void LateUpdate()
    {
        if (rig != null)
            Pull(rig.IsDrawingBow ? rig.rightHand.parent : null);
    }

    /// <summary>Tend la corde jusqu'à cette main, ou la détend si elle est absente.</summary>
    public void Pull(Transform hand)
    {
        Vector3 middle = hand != null ? transform.InverseTransformPoint(hand.position) : rest;
        line.SetPosition(0, rest + Vector3.forward * halfLength);
        line.SetPosition(1, middle);
        line.SetPosition(2, rest + Vector3.back * halfLength);

        arrow.gameObject.SetActive(hand != null);
        if (hand != null)
            arrow.SetPositionAndRotation(hand.position, Quaternion.LookRotation(transform.position - hand.position));
    }
}
