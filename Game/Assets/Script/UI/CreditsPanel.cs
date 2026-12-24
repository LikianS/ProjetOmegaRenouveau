using UnityEngine;
using UnityEngine.UI;

/// <summary>Écran des crédits. Plusieurs licences exigent ces mentions : voir LICENCES.md avant d'en retirer une.</summary>
public class CreditsPanel : MonoBehaviour
{
    /// <summary>Titre, puis contenu, de chaque rubrique.</summary>
    public static readonly string[,] Sections =
    {
        {
            "Musiques",
            "« Peaceful Village », Stefan Grossmann, CC BY 4.0, volume modifié\n" +
            "« Desperation Sets In », Marty Opsahl / MegaPixel Music, CC BY 3.0\n" +
            "<size=20>soundcloud.com/megapixelmusic</size>\n" +
            "« Sous la pierre », composée pour le jeu"
        },
        {
            "Sons",
            "« Menu Selection Click » et « Picked Coin Echo 2 », NenadSimic, CC BY 3.0\n" +
            "Voix du héros : VoiceBosch"
        },
        {
            "Personnages, décors et police",
            "Héros et habitants d'après KayKit Adventurers, Kay Lousberg, CC0\n" +
            "Décors et créatures : packs de l'Unity Asset Store\n" +
            "MedievalSharp, Wojciech Kalinowski, SIL Open Font License 1.1"
        },
        {
            "Licences",
            "<size=20>creativecommons.org/licenses/by/4.0     creativecommons.org/licenses/by/3.0\n" +
            "openfontlicense.org</size>"
        },
    };

    private static CreditsPanel instance;
    private static int closedFrame = -1;
    private int openedFrame;

    /// <summary>Vrai aussi pendant l'image de fermeture : la touche qui ferme ne doit pas agir sur le menu.</summary>
    public static bool IsOpen => instance != null || closedFrame == Time.frameCount;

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
        instance = UIKit.Canvas("CreditsPanel", 500).gameObject.AddComponent<CreditsPanel>();
        instance.Build();
    }

    private void Build()
    {
        openedFrame = Time.frameCount;
        Image shade = UIKit.Image(transform, "Shade", null, new Color(0.03f, 0.03f, 0.05f, 0.88f));
        UIKit.Stretch(shade);
        UIKit.Clickable(shade, Close);

        Image sheet = UIKit.Image(transform, "Sheet", UITheme.Get.panel, Color.white);
        UIKit.Place(sheet, Vector2.one * 0.5f, Vector2.zero, new Vector2(1160f, 900f));
        var top = new Vector2(0.5f, 1f);
        UIKit.Place(UIKit.Text(sheet.transform, "Title", "Crédits", 52f, UITheme.RedInk), top, new Vector2(0f, -95f), new Vector2(600f, 70f));

        float y = -145f;
        for (int i = 0; i < Sections.GetLength(0); i++)
        {
            UIKit.Place(UIKit.Text(sheet.transform, "Heading", Sections[i, 0], 32f, UITheme.RedInk), top, new Vector2(0f, y - 22f), new Vector2(960f, 44f));
            var body = UIKit.Text(sheet.transform, "Body", Sections[i, 1], 27f, UITheme.Ink);
            float height = body.GetPreferredValues(Sections[i, 1], 980f, 0f).y;
            UIKit.Place(body, top, new Vector2(0f, y - 48f - height * 0.5f), new Vector2(980f, height));
            y -= height + 70f;
        }
        UIKit.Place(UIKit.Text(sheet.transform, "Help", "Échap / B ou clic : retour", 24f, UITheme.PaleInk),
            new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(640f, 40f));
    }

    private void Update()
    {
        if (Time.frameCount != openedFrame && (GameInput.CancelPressed || GameInput.SubmitPressed))
            Close();
    }

    private void Close()
    {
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
