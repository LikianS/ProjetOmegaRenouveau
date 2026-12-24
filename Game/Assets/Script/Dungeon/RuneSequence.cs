using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Énigme de mémoire : les runes s'allument dans un ordre qu'il faut refaire en marchant dessus.</summary>
public class RuneSequence : RoomGoal
{
    private const float ShowTime = 0.6f, PauseTime = 0.25f;

    public RunePlate[] plates;
    [Tooltip("Nombre de runes à retenir à chaque manche")]
    public int[] rounds = { 3, 4, 5 };
    [Tooltip("Gardien réveillé par une erreur")]
    public GameObject enemyPrefab;
    public Transform enemySpot;

    private readonly List<int> sequence = new List<int>();
    private GameObject enemy;
    private RunePlate lastPlate;
    private int round;
    private int step;
    private bool listening;

    /// <summary>Prochaine rune attendue, ou -1 pendant la démonstration.</summary>
    public int Expected => listening ? sequence[step] : -1;

    public override string Objective => listening
        ? $"Manche {round + 1} sur {rounds.Length} : refais la séquence ({step} sur {sequence.Count})"
        : $"Manche {round + 1} sur {rounds.Length} : observe les runes";

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        NewRound();
    }

    private void NewRound()
    {
        sequence.Clear();
        for (int i = 0; i < rounds[round]; i++)
        {
            // Jamais deux fois la même de suite : il faudrait en descendre pour y remonter.
            int next = Random.Range(0, plates.Length - 1);
            if (i > 0 && next >= sequence[i - 1])
                next++;
            sequence.Add(next);
        }
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        listening = false;
        step = 0;
        yield return new WaitForSeconds(1f);
        foreach (int rune in sequence)
        {
            plates[rune].Light(ShowTime);
            SoundManager.Instance?.PlayUIMove();
            yield return new WaitForSeconds(ShowTime + PauseTime);
        }
        lastPlate = null;
        listening = true;
    }

    public void Step(RunePlate plate)
    {
        // Le joueur a deux colliders : un même pas arrive deux fois.
        if (!listening || IsDone || plate == lastPlate)
            return;
        lastPlate = plate;

        if (plates[sequence[step]] != plate)
        {
            Fail(plate);
            return;
        }

        plate.Light(0.4f);
        SoundManager.Instance?.PlayUIClick();
        if (++step < sequence.Count)
            return;

        listening = false;
        Effects.Ring(transform.position + Vector3.up * 0.2f, Effects.Gold, 6f);
        if (++round < rounds.Length)
        {
            NewRound();
            return;
        }
        round = rounds.Length - 1;
        Complete();
    }

    private void Fail(RunePlate plate)
    {
        SoundManager.Instance?.PlayShopRefuse();
        Effects.Burst(plate.transform.position + Vector3.up * 0.3f, Effects.Fire, 2f);
        if (enemy == null || Combat.LivingEnemy(enemy.transform) == null)
            enemy = Instantiate(enemyPrefab, enemySpot.position, enemySpot.rotation);
        StartCoroutine(Show());
    }
}
