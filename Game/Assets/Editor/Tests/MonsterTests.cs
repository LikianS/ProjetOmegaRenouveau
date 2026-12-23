using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Chaque monstre a une apparence par émotion, et ses gestes blessent toujours au bon moment.</summary>
public class MonsterTests
{
    private GameObject enemy;

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(enemy);

    private void Take(string prefab) =>
        enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemy/{prefab}.prefab"));

    [Test]
    public void EveryMonster_LooksLikeItsEmotion([Values("Enemy", "Enemy 1", "EnemyM", "EnemyM 1")] string prefab)
    {
        Take(prefab);
        var look = enemy.GetComponent<MonsterLook>();
        var emotions = new[] { Emotion.None, Emotion.Colere, Emotion.Tristesse, Emotion.Joie, Emotion.Stress };
        Assert.AreEqual(5, emotions.Select(look.Of).Where(m => m != null).Distinct().Count());
        foreach (Emotion emotion in emotions)
        {
            MonsterLook.Dress(enemy, emotion);
            Assert.AreSame(look.Of(emotion), look.body.sharedMesh);
            Assert.AreEqual(look.body.bones.Length, look.body.sharedMesh.bindposes.Length);
        }
        Assert.IsTrue(look.body.bones.All(b => b != null));

        if (look.guardian == null)
        {
            MonsterLook.Crown(enemy, Emotion.Joie);
            Assert.AreSame(look.stress, look.body.sharedMesh, "sans modèle de gardien, il garde l'apparence de la terre");
            return;
        }
        Assert.AreEqual(4, emotions.Skip(1).Select(look.GuardianOf).Where(m => m != null).Distinct().Count(), "un gardien par émotion");
        foreach (Emotion emotion in emotions.Skip(1))
        {
            MonsterLook.Crown(enemy, emotion);
            MonsterLook.Dress(enemy, Emotion.Joie);
            Assert.AreSame(look.GuardianOf(emotion), look.body.sharedMesh, "un gardien garde sa couronne");
            Assert.AreEqual(look.body.bones.Length, look.body.sharedMesh.bindposes.Length);
        }
    }

    [TestCase("EnemyM", "isAttacking")]
    [TestCase("EnemyM 1", "isAttacking")]
    [TestCase("Enemy", "isAttackingM")]
    [TestCase("Enemy 1", "isAttackingM")]
    public void EveryMonster_HurtsOnlyDuringItsBlow(string prefab, string attack)
    {
        Take(prefab);
        Animator animator = enemy.GetComponentInChildren<Animator>();
        Collider blow = enemy.GetComponentInChildren<EnemyAttackCollider>(true).GetComponent<Collider>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Update(0.2f);
        Assert.IsFalse(blow.enabled, "au repos");
        animator.SetBool(attack, true);
        float hurts = 0f;
        for (float t = 0f; t < 3f; t += 0.02f)
        {
            animator.Update(0.02f);
            animator.SetBool(attack, false);
            if (blow.enabled)
                hurts += 0.02f;
        }
        Assert.That(hurts, Is.InRange(0.08f, 1f));
        Assert.IsFalse(blow.enabled, "après le coup");
    }

    [TestCase("EnemyM", "speed")]
    [TestCase("Enemy", "isMoving")]
    public void StunnedMonster_WalksAgainAfterwards(string prefab, string moving)
    {
        Take(prefab);
        Animator animator = enemy.GetComponentInChildren<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Update(0.1f);
        animator.SetTrigger("isStunned");
        for (int i = 0; i < 100; i++)
            animator.Update(0.02f);
        int dizzy = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
        if (moving == "speed")
            animator.SetFloat(moving, 3f);
        else
            animator.SetBool(moving, true);
        for (int i = 0; i < 30; i++)
            animator.Update(0.02f);
        Assert.AreNotEqual(dizzy, animator.GetCurrentAnimatorStateInfo(0).shortNameHash);
    }
}
