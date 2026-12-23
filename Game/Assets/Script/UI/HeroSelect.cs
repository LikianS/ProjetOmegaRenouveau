using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Écran de choix de la classe : une carte par héros, avec son modèle animé.</summary>
public class HeroSelect : MonoBehaviour
{
    private const float CardWidth = 480f, CardHeight = 800f;

    /// <summary>Les modèles posent loin sous le monde, hors de vue de la caméra du jeu.</summary>
    private static readonly Vector3 Stage = new Vector3(0f, -400f, 0f);

    private static HeroSelect instance;
    private static int closedFrame = -1;

    /// <summary>Vrai aussi pendant l'image de fermeture : la touche qui valide ne doit pas agir sur le menu.</summary>
    public static bool IsOpen => instance != null || closedFrame == Time.frameCount;

    private readonly Image[] cards = new Image[Hero.All.Length];
    private readonly HeroRig[] models = new HeroRig[Hero.All.Length];
    private readonly RenderTexture[] views = new RenderTexture[Hero.All.Length];
    private GameObject stage;
    private Action onChosen;
    private bool canCancel;
    private int current;
    private int openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        closedFrame = -1;
    }

    public static void Open(bool canCancel, Action onChosen)
    {
        if (instance != null)
            return;
        instance = UIKit.Canvas("HeroSelect", 500).gameObject.AddComponent<HeroSelect>();
        instance.canCancel = canCancel;
        instance.onChosen = onChosen;
        instance.Build();
    }

    private void Build()
    {
        openedFrame = Time.frameCount;
        Image shade = UIKit.Image(transform, "Shade", null, new Color(0.03f, 0.03f, 0.05f, 0.88f));
        UIKit.Stretch(shade);
        shade.raycastTarget = true;

        UIKit.Place(UIKit.Outlined(transform, "Title", "Choisis ton héros", 64f, UITheme.Gold),
            new Vector2(0.5f, 1f), new Vector2(0f, -65f), new Vector2(1200f, 90f));
        string help = "Flèches : choisir     Entrée / A : valider" + (canCancel ? "     Échap / B : retour" : "");
        UIKit.Place(UIKit.Text(transform, "Help", help, 28f, UITheme.Muted),
            new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(1400f, 50f));

        stage = new GameObject("HeroStage");
        for (int i = 0; i < Hero.All.Length; i++)
            BuildCard(i);
        current = Array.IndexOf(Hero.All, Hero.Current);
        Refresh();
    }

    private void BuildCard(int index)
    {
        Hero hero = Hero.All[index];
        Image card = cards[index] = UIKit.Image(transform, hero.id, UITheme.Get.panel, Color.white);
        UIKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2((index - 1) * (CardWidth + 40f), -10f), new Vector2(CardWidth, CardHeight));
        UIKit.Clickable(card, () =>
        {
            if (current == index)
                Choose();
            else
                Move(index - current);
        });

        var view = new GameObject("Model", typeof(RectTransform)).AddComponent<RawImage>();
        view.transform.SetParent(card.transform, false);
        view.texture = views[index] = new RenderTexture(512, 512, 24) { antiAliasing = 4 };
        view.raycastTarget = false;
        UIKit.Place(view, new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(390f, 390f));
        PoseModel(index);

        AddText(card, hero.id, 46f, UITheme.RedInk, -430f, 60f);
        AddText(card, hero.description, 24f, UITheme.Ink, -505f, 80f);
        AddText(card, hero.perk, 23f, new Color(0.2f, 0.36f, 0.1f), -577f, 60f);
        AddText(card, $"<color=#8F330F>{hero.skillName}</color> ({GameInput.SkillLabel})\n<size=22>{hero.skillDescription}</size>",
            28f, UITheme.Ink, -655f, 90f);
        AddText(card, "Armes : " + string.Join(", ", hero.weapons), 23f, UITheme.PaleInk, -735f, 40f);
    }

    private static void AddText(Image card, string text, float size, Color color, float y, float height)
    {
        UIKit.Place(UIKit.Text(card.transform, "Text", text, size, color),
            new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(CardWidth - 110f, height));
    }

    private void PoseModel(int index)
    {
        Vector3 spot = Stage + Vector3.right * index * 20f;
        HeroRig model = models[index] = Instantiate(Resources.Load<HeroRig>("Heroes/" + Hero.All[index].id), stage.transform);
        model.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, 160f, 0f));
        model.Hold(Hero.All[index].weapons[0], true);

        var eye = new GameObject("Camera").AddComponent<Camera>();
        eye.transform.SetParent(stage.transform);
        eye.transform.position = spot + new Vector3(0f, 1.45f, -6f);
        eye.transform.rotation = Quaternion.Euler(2f, 0f, 0f);
        eye.fieldOfView = 28f;
        eye.farClipPlane = 15f;
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color(0.3f, 0.19f, 0.1f);
        eye.targetTexture = views[index];

        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(stage.transform);
        lamp.transform.position = spot + new Vector3(-2f, 3f, -3f);
        lamp.range = 12f;
        lamp.intensity = 12f;
        lamp.color = new Color(1f, 0.93f, 0.82f);
    }

    private void Update()
    {
        if (Time.frameCount == openedFrame)
            return;

        if (GameInput.LeftPressed)
            Move(-1);
        else if (GameInput.RightPressed)
            Move(1);
        else if (GameInput.SubmitPressed)
            Choose();
        else if (canCancel && GameInput.CancelPressed)
            Close();
    }

    private void Move(int step)
    {
        current = (current + step + Hero.All.Length) % Hero.All.Length;
        SoundManager.Instance.PlayUIMove();
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            bool on = i == current;
            cards[i].transform.localScale = Vector3.one * (on ? 1.05f : 0.94f);
            cards[i].color = on ? Color.white : new Color(0.74f, 0.7f, 0.68f);
        }
        models[current].animator.SetInteger("AttackIndex", current == 0 ? 2 : 4);
        models[current].animator.SetTrigger("Attack");
    }

    private void Choose()
    {
        SoundManager.Instance.PlayUIClick();
        var stats = FindAnyObjectByType<PlayerStats>();
        if (stats != null)
            stats.ChooseHero(Hero.All[current].id);
        else
            GameProgress.Data.heroClass = Hero.All[current].id;
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
        Close();
        onChosen?.Invoke();
    }

    private void Close()
    {
        closedFrame = Time.frameCount;
        instance = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
        Destroy(stage);
        foreach (RenderTexture view in views.Where(v => v != null))
            view.Release();
    }
}
