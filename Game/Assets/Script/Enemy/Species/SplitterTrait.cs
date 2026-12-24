using System.Collections;
using UnityEngine;

/// <summary>La Ribambelle ne tombe pas seule : vaincue, elle se sépare en trois petites, plus fragiles et plus vives.</summary>
public class SplitterTrait : MonsterTrait
{
    private const int Count = 3;
    private const float Size = 0.58f, Share = 0.28f, Spread = 1.4f;

    protected override float Pause => 1f;
    protected override float Far => 0f;
    protected override bool Wants => false;
    protected override IEnumerator Act() { yield break; }

    protected override void OnDied()
    {
        for (int i = 0; i < Count; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 360f / Count, 0f) * transform.forward;
            if (!Ground(transform.position + way * Spread, out Vector3 spot))
                spot = transform.position;
            GameObject small = Instantiate(gameObject, spot, Quaternion.LookRotation(way), transform.parent);
            small.name = "Petite Ribambelle";
            // Ni descendance, ni barre de vie héritée.
            DestroyImmediate(small.GetComponent<SplitterTrait>());
            var bar = small.GetComponentInChildren<EnemyHealthBar>(true);
            if (bar != null)
                DestroyImmediate(bar.gameObject);
            small.transform.localScale *= Size;
            var one = small.GetComponent<EnemyBody>();
            one.Title = "Petite ribambelle";
            if (small.TryGetComponent(out MonsterLook look))
                look.Become(GetComponent<MonsterLook>().body.sharedMesh); // dans un donjon, il aurait repris l'allure ordinaire
            one.SetHealth(Mathf.CeilToInt(body.maxHealth * Share));
            one.damage = Mathf.Max(1, body.damage / 2);
            one.meleeAttackRange *= 0.8f;
            if (one is MeleeEnemyController walker)
                walker.chaseSpeed *= 1.3f;
        }
        Effects.Burst(transform.position + Vector3.up, Tint, 2f, 40);
    }
}
