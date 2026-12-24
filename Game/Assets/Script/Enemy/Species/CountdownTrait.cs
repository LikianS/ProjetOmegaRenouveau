using System.Collections;
using UnityEngine;

/// <summary>Le Minuteur s'arrête et compte : trois, deux, un. Un seul coup suffit à le faire taire, sinon il sonne très loin.</summary>
public class CountdownTrait : MonsterTrait
{
    private const float Radius = 6.5f, Beat = 0.9f, Dazed = 1.6f;
    private const int Beats = 3;

    protected override float Pause => 7f;
    protected override float Far => 9f;
    protected override bool Fragile => true;

    protected override IEnumerator Act()
    {
        Watch(DangerZone.Warn(body, transform.position, Radius, Beats * Beat, body.damage * 5 / 3, Tint));
        Play("Incantation", "Idle");
        for (int i = Beats; i > 0; i--)
        {
            Announce(i.ToString());
            Effects.Ring(transform.position + Vector3.up * 0.2f, Tint, 1.5f);
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayEffectAt(SoundManager.Instance.uiMove, transform.position);
            yield return Hold(Beat);
        }
        Thud();
        yield return Hold(0.3f);
    }

    private void Announce(string text)
    {
        if (body.damageTextPrefab == null)
            return;
        GameObject label = Instantiate(body.damageTextPrefab, transform.position + Vector3.up * 2.6f, Quaternion.identity);
        if (label.TryGetComponent(out DamageText number))
            number.SetDamageText(text);
    }

    protected override void Interrupt()
    {
        bool cut = Busy && !body.IsDead && !body.IsStunned;
        base.Interrupt();
        if (cut)
            body.Stun(Dazed);
    }
}
