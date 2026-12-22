using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Chaque action de chaque héros joue le bon geste, avec chacune de ses armes.</summary>
public class HeroAnimationTests
{
    private HeroRig rig;

    [TearDown]
    public void TearDown()
    {
        if (rig != null)
            Object.DestroyImmediate(rig.gameObject);
    }

    private void Take(string hero, string weapon)
    {
        TearDown();
        rig = Object.Instantiate(Resources.Load<HeroRig>("Heroes/" + hero));
        rig.animator.Rebind();
        rig.Hold(weapon, true);
        rig.animator.Update(0.2f);
    }

    /// <summary>Animations vues pendant cette durée, une fois l'action déclenchée.</summary>
    private HashSet<string> Seen(Action<Animator> act, float seconds = 0.4f)
    {
        act(rig.animator);
        var seen = new HashSet<string>();
        for (float t = 0f; t < seconds; t += 0.02f)
        {
            rig.animator.Update(0.02f);
            for (int layer = 0; layer < rig.animator.layerCount; layer++)
                seen.UnionWith(rig.animator.GetCurrentAnimatorClipInfo(layer).Where(c => c.weight > 0.9f).Select(c => c.clip.name));
        }
        return seen;
    }

    [Test]
    public void EveryWeapon_HasItsOwnGuardAndParry()
    {
        var guards = new Dictionary<string, (string guard, string parry)>
        {
            { "Épée", ("Blocking", "Block_Attack") },
            { "Grande Hache", ("Garde_Hache", "Parade_Hache") },
            { "Arc", ("Garde_Arc", "Parade_Arc") },
            { "Dague", ("Garde_Dague", "Parade_Dague") },
            { "Bâton", ("Garde_Baton", "Parade_Baton") }
        };
        foreach (Hero hero in Hero.All)
            foreach (string weapon in hero.weapons)
            {
                Take(hero.id, weapon);
                CollectionAssert.Contains(Seen(a => a.SetBool("IsBlocking", true)), guards[weapon].guard, $"{hero.id}, {weapon}");
                CollectionAssert.Contains(Seen(a => a.SetTrigger("Parry")), guards[weapon].parry, $"{hero.id}, {weapon}");
            }
    }

    [Test]
    public void EveryHero_MovesAndDodgesInEveryDirection()
    {
        var ways = new[]
        {
            (0f, 1f, "Running_A", "Dodge_Forward"), (0f, -1f, "Walking_Backwards", "Dodge_Backward"),
            (-1f, 0f, "Running_Strafe_Left", "Dodge_Left"), (1f, 0f, "Running_Strafe_Right", "Dodge_Right")
        };
        foreach (Hero hero in Hero.All)
            foreach (var (x, z, run, dodge) in ways)
            {
                Take(hero.id, hero.weapons[0]);
                CollectionAssert.Contains(Seen(a =>
                {
                    a.SetFloat("MoveX", x);
                    a.SetFloat("MoveZ", z);
                    a.SetBool("IsRunning", true);
                }), run, hero.id);
                CollectionAssert.Contains(Seen(a =>
                {
                    a.SetFloat("DashX", x);
                    a.SetFloat("DashZ", z);
                    a.SetTrigger("Dash");
                }), dodge, hero.id);
            }
    }

    [Test]
    public void EveryHero_PicksUpTalksAndCelebrates()
    {
        foreach (Hero hero in Hero.All)
        {
            Take(hero.id, hero.weapons[0]);
            CollectionAssert.Contains(Seen(a => a.SetTrigger("PickUp"), 1.5f), "PickUp", hero.id);
            CollectionAssert.Contains(Seen(a => a.SetTrigger("Interact"), 1.5f), "Interact", hero.id);
            CollectionAssert.Contains(Seen(a => a.SetBool("Victory", true)), "Cheer", hero.id);
            CollectionAssert.Contains(Seen(a => a.SetBool("Victory", false), 0.6f), "Idle", hero.id);
        }
    }

    [Test]
    public void Bow_IsDrawnThenReleasedWhenTheArrowLeaves()
    {
        foreach (var (act, release) in new (Action<Animator>, float)[]
                 {
                     (a => { a.SetInteger("AttackIndex", 4); a.SetTrigger("Attack"); }, 0.3f),
                     (a => a.SetTrigger("Skill"), 0.25f)
                 })
        {
            Take(Hero.Archer, "Arc");
            Assert.IsFalse(rig.IsDrawingBow);
            act(rig.animator);
            float last = 0f;
            for (float t = 0.01f; t < 0.8f; t += 0.01f)
            {
                rig.animator.Update(0.01f);
                if (rig.IsDrawingBow)
                    last = t;
            }
            Assert.AreEqual(release, last, 0.04f, "la corde se détend quand la flèche part");
        }
    }

    [Test]
    public void FasterWeapon_PlaysAFasterGesture()
    {
        float Length(float speed)
        {
            Take(Hero.Knight, "Épée");
            rig.animator.SetFloat("AttackSpeed", speed);
            rig.animator.SetInteger("AttackIndex", 1);
            rig.animator.SetTrigger("Attack");
            float end = 0f;
            for (float t = 0f; t < 1.5f; t += 0.01f)
            {
                rig.animator.Update(0.01f);
                if (rig.animator.GetCurrentAnimatorStateInfo(1).IsName("Attaque1"))
                    end = t;
            }
            return end;
        }
        Assert.Less(Length(2f), Length(1f) * 0.65f);
    }
}
