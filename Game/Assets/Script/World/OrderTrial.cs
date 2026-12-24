using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>Stress : six choses à faire en même temps, numérotées. Il n'y a qu'à les prendre dans l'ordre, une à la fois.</summary>
public class OrderTrial : Trial
{
    private const int Count = 6;
    private const float Length = 30f, Penalty = 4f, Reach = 1.2f, Ring = 5.2f;

    private readonly TextMeshPro[] labels = new TextMeshPro[Count];
    private readonly MeshRenderer[] marks = new MeshRenderer[Count];
    private int[] places;
    private int next, standing = -1;
    private float left = Length;

    public override string Objective => $"Une chose à la fois, dans l'ordre : {next} sur {Count}     {Mathf.CeilToInt(left)} s";
    protected override string Thought => "Six choses à faire. J'en ai fait une. Puis une autre.";

    /// <summary>Place du prochain numéro.</summary>
    public Vector3 Next => Spot(System.Array.IndexOf(places, Mathf.Min(next, Count - 1)));

    private Vector3 Spot(int place) => On(place * 360f / Count, Ring);

    private void Awake() => places = Enumerable.Range(0, Count).OrderBy(_ => Random.value).ToArray();

    protected override IEnumerator Play()
    {
        for (int i = 0; i < Count; i++)
        {
            marks[i] = DangerZone.Disc(transform, 1f, Tint, 0.55f);
            marks[i].transform.position = Spot(i) + Vector3.up * 0.15f;
            labels[i] = new GameObject("Numéro").AddComponent<TextMeshPro>();
            labels[i].transform.SetParent(transform, false);
            labels[i].transform.position = Spot(i) + Vector3.up * 1.6f;
            labels[i].font = UITheme.Get.font;
            labels[i].fontSize = 9f;
            labels[i].alignment = TextAlignmentOptions.Center;
            labels[i].rectTransform.sizeDelta = new Vector2(3f, 2f);
            labels[i].text = (places[i] + 1).ToString();
        }

        while (next < Count)
        {
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                Lose("Tout est arrivé en même temps. On respire, et on recommence.");
                yield break;
            }
            int here = -1;
            for (int i = 0; i < Count; i++)
            {
                if (HeroDistance(Spot(i)) < Reach)
                    here = i;
                // Les autres trépignent pour attirer le regard.
                labels[i].transform.localScale = Vector3.one * (places[i] == next ? 1.2f : 1f + 0.15f * Mathf.Sin(Time.time * 9f + i * 2f));
                if (Camera.main != null)
                    labels[i].transform.rotation = Camera.main.transform.rotation;
            }
            if (here != standing && here >= 0 && places[here] >= next)
                Touch(here);
            standing = here;
            yield return null;
        }
        Win();
    }

    private void Touch(int place)
    {
        bool good = places[place] == next;
        Chime(good);
        Effects.Burst(Spot(place) + Vector3.up, good ? Effects.Gold : Tint, 1.2f, 20);
        if (!good)
        {
            left -= Penalty;
            return;
        }
        next++;
        labels[place].text = "";
        marks[place].enabled = false;
    }
}
