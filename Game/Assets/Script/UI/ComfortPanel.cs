using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Écran des réglages de confort : difficulté, caméra, tremblements, image. Au clavier, à la manette ou à la souris.</summary>
public class ComfortPanel : MonoBehaviour
{
    private class Row
    {
        public string title, help;
        public Func<string> value;
        public Action<int> change;
        public Image plate;
        public TextMeshProUGUI titleText, valueText;
    }

    private static ComfortPanel instance;
    private static int closedFrame = -1;

    /// <summary>Vrai aussi pendant l'image de fermeture : la touche qui ferme ne doit pas agir sur le menu.</summary>
    public static bool IsOpen => instance != null || closedFrame == Time.frameCount;

    private readonly List<Row> rows = new List<Row>();
    private TextMeshProUGUI help;
    private int selected, openedFrame;
    private float nextMove;
    private bool real;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        closedFrame = -1;
    }

    public static void Open()
    {
        if (instance != null)
            return;
        instance = UIKit.Canvas("ComfortPanel", 500).gameObject.AddComponent<ComfortPanel>();
        instance.Build();
    }

    private void Build()
    {
        openedFrame = Time.frameCount;
        real = RealStyle.Active;
        rows.Add(new Row
        {
            title = "Combats", value = () => Comfort.Easy ? "Histoire" : "Normal",
            change = _ => Comfort.Set(!Comfort.Easy, Comfort.Look, Comfort.Inverted, Comfort.Shakes),
            help = "Histoire : les coups font deux fois moins mal"
        });
        rows.Add(new Row
        {
            title = "Vitesse de la caméra", value = () => $"{Mathf.RoundToInt(Comfort.Look * 100f)} %",
            change = way => Comfort.Set(Comfort.Easy, Comfort.Look + way * Comfort.LookStep, Comfort.Inverted, Comfort.Shakes),
            help = "À la souris comme au stick"
        });
        rows.Add(new Row
        {
            title = "Caméra inversée", value = () => Comfort.Inverted ? "Oui" : "Non",
            change = _ => Comfort.Set(Comfort.Easy, Comfort.Look, !Comfort.Inverted, Comfort.Shakes),
            help = "Pousser vers le haut fait regarder vers le bas"
        });
        rows.Add(new Row
        {
            title = "Tremblements", value = () => Comfort.Shakes ? "Oui" : "Non",
            change = _ => Comfort.Set(Comfort.Easy, Comfort.Look, Comfort.Inverted, !Comfort.Shakes),
            help = "L'image tremble quand un coup porte"
        });
        rows.Add(new Row
        {
            title = "Image", value = () => Comfort.Images[Comfort.Image],
            change = way => Comfort.SetImage((Comfort.Image + way + Comfort.Images.Length) % Comfort.Images.Length),
            help = "Légère : plus fluide sur un ordinateur modeste ou sur batterie"
        });

        Image shade = UIKit.Image(transform, "Shade", null, new Color(0.03f, 0.03f, 0.05f, real ? 0.55f : 0.82f));
        UIKit.Stretch(shade);
        UIKit.Clickable(shade, Close);
        Image sheet = UIKit.Image(transform, "Sheet", UITheme.Get.panel, Color.white);
        UIKit.Place(sheet, Vector2.one * 0.5f, Vector2.zero, new Vector2(1080f, 850f));
        sheet.raycastTarget = true; // un clic à côté d'une ligne ne ferme pas l'écran
        var top = new Vector2(0.5f, 1f);
        UIKit.Place(UIKit.Text(sheet.transform, "Title", "Confort", 52f, UITheme.RedInk), top, new Vector2(0f, -105f), new Vector2(600f, 70f));

        for (int i = 0; i < rows.Count; i++)
            AddRow(sheet, i, -210f - i * 88f);
        help = UIKit.Text(sheet.transform, "Help", "", 26f, UITheme.PaleInk);
        UIKit.Place(help, new Vector2(0.5f, 0f), new Vector2(0f, 178f), new Vector2(880f, 40f));
        UIKit.Place(UIKit.Text(sheet.transform, "Keys", $"Gauche / droite : changer     {GameInput.CancelLabel} : retour", 24f, UITheme.PaleInk),
            new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(880f, 40f));
        if (real)
            RealStyle.Apply(gameObject);
        Refresh();
    }

    private void AddRow(Image sheet, int index, float y)
    {
        Row row = rows[index];
        row.plate = UIKit.Image(sheet.transform, "Row" + index, UITheme.Get.plank, Color.white);
        UIKit.Place(row.plate, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(860f, 74f));
        UIKit.Clickable(row.plate, () => { selected = index; Change(1); });
        row.titleText = UIKit.Text(row.plate.transform, "Title", row.title, 30f, UITheme.Cream, TextAlignmentOptions.Left);
        UIKit.Place(row.titleText, new Vector2(0f, 0.5f), new Vector2(240f, 0f), new Vector2(400f, 50f));
        row.valueText = UIKit.Text(row.plate.transform, "Value", "", 30f, UITheme.Gold);
        UIKit.Place(row.valueText, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(180f, 50f));
        AddArrow(row, index, "<", -1, -285f);
        AddArrow(row, index, ">", 1, -55f);
    }

    private void AddArrow(Row row, int index, string sign, int way, float x)
    {
        Image zone = UIKit.Image(row.plate.transform, sign, null, Color.clear);
        UIKit.Place(zone, new Vector2(1f, 0.5f), new Vector2(x, 0f), new Vector2(60f, 70f));
        UIKit.Clickable(zone, () => { selected = index; Change(way); });
        UIKit.Stretch(UIKit.Text(zone.transform, "Sign", sign, 34f, UITheme.Cream));
    }

    private void Change(int way)
    {
        rows[selected].change(way);
        SoundManager.Instance?.PlayUIMove();
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == selected;
            Row row = rows[i];
            row.valueText.text = row.value();
            row.plate.transform.localScale = Vector3.one * (on && !real ? 1.04f : 1f);
            row.plate.color = real ? (on ? RealStyle.Ink : Color.clear) : on ? Color.white : new Color(0.72f, 0.72f, 0.72f);
            foreach (TMP_Text label in row.plate.GetComponentsInChildren<TMP_Text>())
                label.color = real ? (on ? Color.white : RealStyle.Ink) : on || label == row.valueText ? UITheme.Gold : UITheme.Cream;
        }
        help.text = rows[selected].help;
    }

    private void Update()
    {
        GameInput.ReleaseSelectedButton();
        if (Time.frameCount == openedFrame)
            return;
        if (GameInput.CancelPressed)
        {
            Close();
            return;
        }
        int vertical = GameInput.MenuVertical;
        if (vertical == 0)
            nextMove = 0f;
        else if (Time.unscaledTime >= nextMove)
        {
            nextMove = Time.unscaledTime + 0.25f;
            selected = (selected - vertical + rows.Count) % rows.Count;
            SoundManager.Instance?.PlayUIMove();
            Refresh();
        }
        if (GameInput.LeftPressed)
            Change(-1);
        else if (GameInput.RightPressed || GameInput.SubmitPressed)
            Change(1);
    }

    private void Close()
    {
        if (instance != this)
            return;
        PlayerPrefs.Save();
        SoundManager.Instance?.PlayUIClose();
        closedFrame = Time.frameCount;
        instance = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
