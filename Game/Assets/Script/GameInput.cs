using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Lecture directe des entrées clavier + manette, sans jamais supposer qu'une manette est branchée.
/// Les touches sont désignées par leur position : Key.W correspond à Z sur un clavier AZERTY.
/// </summary>
public static class GameInput
{
    public static bool SubmitPressed => Pad(p => p.buttonSouth) || Pressed(Key.Enter) || Pressed(Key.NumpadEnter);
    /// <summary>Agir sur ce qui est tout près.</summary>
    public static bool InteractPressed => Pad(p => p.buttonSouth) || Pressed(Key.E);
    public static bool CancelPressed => Pad(p => p.buttonEast) || Pressed(Key.Escape);

    /// <summary>Gâchette gauche, ou A (AZERTY) / Q (QWERTY).</summary>
    public static bool PuzzlePrimaryPressed => Pad(p => p.leftTrigger) || Pressed(Key.Q);

    /// <summary>Gâchette droite, ou R.</summary>
    public static bool PuzzleSecondaryPressed => Pad(p => p.rightTrigger) || Pressed(Key.R);

    /// <summary>Compétence de la classe : gâchette haute gauche, ou C.</summary>
    public static bool SkillPressed => Pad(p => p.leftShoulder) || Pressed(Key.C);
    /// <summary>Changer d'arme.</summary>
    public static bool SwapPressed => Pad(p => p.rightShoulder) || Pressed(Key.X);
    public static string SwapLabel => Gamepad.current != null ? "RB" : "X";

    public static string SkillLabel => Gamepad.current != null ? "LB" : "C";

    /// <summary>Rentrer chez soi, à maintenir : Select, ou H.</summary>
    public static bool HomeHeld => Gamepad.current != null && Gamepad.current.selectButton.isPressed || Held(Key.H);
    public static string HomeLabel => Gamepad.current != null ? "Select" : "H";

    /// <summary>Grande carte : clic du stick droit, ou la lettre M où qu'elle soit sur ce clavier.</summary>
    public static bool MapPressed => Pad(p => p.rightStickButton)
        || Keyboard.current != null && (Keyboard.current.FindKeyOnCurrentKeyboardLayout("m") ?? Keyboard.current[Key.M]).wasPressedThisFrame;
    public static string MapLabel => Gamepad.current != null ? "Clic stick droit" : "M";
    public static string CancelLabel => Gamepad.current != null ? "B" : "Échap";

    public static bool LeftPressed => Pad(p => p.dpad.left) || Pad(p => p.leftStick.left) || Pressed(Key.LeftArrow) || Pressed(Key.A);
    public static bool RightPressed => Pad(p => p.dpad.right) || Pad(p => p.leftStick.right) || Pressed(Key.RightArrow) || Pressed(Key.D);

    public static bool PagePreviousPressed => Pad(p => p.leftTrigger) || Pressed(Key.LeftArrow);
    public static bool PageNextPressed => Pad(p => p.rightTrigger) || Pressed(Key.RightArrow);

    public static bool AngerPressed => Pad(p => p.dpad.up) || Pressed(Key.Digit1);
    public static bool SadnessPressed => Pad(p => p.dpad.down) || Pressed(Key.Digit2);
    public static bool JoyPressed => Pad(p => p.dpad.right) || Pressed(Key.Digit3);
    /// <summary>Touche de l'aura de cette émotion.</summary>
    public static string EmotionLabel(Emotion emotion)
    {
        switch (emotion)
        {
            case Emotion.Colere: return Gamepad.current != null ? "Croix haut" : "1";
            case Emotion.Tristesse: return Gamepad.current != null ? "Croix bas" : "2";
            case Emotion.Joie: return Gamepad.current != null ? "Croix droite" : "3";
            default: return Gamepad.current != null ? "Croix gauche" : "4";
        }
    }

    public static bool StressPressed => Pad(p => p.dpad.left) || Pressed(Key.Digit4);

    /// <summary>Navigation verticale des menus : 1 vers le haut, -1 vers le bas, 0 sinon.</summary>
    public static int MenuVertical
    {
        get
        {
            float y = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue().y : 0f;
            if (y > 0.5f || Held(Key.UpArrow) || Held(Key.W)) return 1;
            if (y < -0.5f || Held(Key.DownArrow) || Held(Key.S)) return -1;
            return 0;
        }
    }

    public static string InteractLabel => Gamepad.current != null ? "A" : "E";

    public static string PuzzlePrimaryLabel => Gamepad.current != null ? "LT" : KeyLabel(Key.Q);
    public static string PuzzleSecondaryLabel => Gamepad.current != null ? "RT" : KeyLabel(Key.R);

    /// <summary>Remplace les repères comme {attaque} par la touche du clavier ou de la manette.</summary>
    public static string InsertControls(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
            return text;

        bool pad = Gamepad.current != null;
        return text
            .Replace("{attaque}", pad ? "A" : "Clic gauche")
            .Replace("{parade}", pad ? "B" : "Clic droit")
            .Replace("{dash}", pad ? "X" : "Espace")
            .Replace("{stats}", pad ? "Y" : "Tab")
            .Replace("{competence}", SkillLabel)
            .Replace("{arme}", SwapLabel)
            .Replace("{verrou}", pad ? "RT" : "F")
            .Replace("{course}", pad ? "Clic du joystick gauche" : "Maj gauche");
    }

    /// <summary>Lettre gravée sur la touche, selon la disposition du clavier (A en AZERTY pour Key.Q).</summary>
    private static string KeyLabel(Key key)
    {
        return Keyboard.current != null ? Keyboard.current[key].displayName.ToUpper() : key.ToString();
    }

    /// <summary>
    /// Renvoie le PlayerInput du joueur. L'UI de statistiques en possède un autre,
    /// qu'une recherche générique pourrait renvoyer à sa place.
    /// </summary>
    public static PlayerInput FindPlayerInput()
    {
        var player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null && player.TryGetComponent(out PlayerInput input)) return input;

        var dual = Object.FindAnyObjectByType<DualAnimPlayerController>();
        if (dual != null && dual.TryGetComponent(out input)) return input;

        return Object.FindAnyObjectByType<PlayerInput>();
    }

    /// <summary>
    /// Les menus gèrent eux-mêmes la validation : un bouton resté sélectionné
    /// serait déclenché une seconde fois par l'EventSystem.
    /// </summary>
    public static void ReleaseSelectedButton()
    {
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (events != null && events.currentSelectedGameObject != null
            && events.currentSelectedGameObject.GetComponent<UnityEngine.UI.Button>() != null)
            events.SetSelectedGameObject(null);
    }

    private static bool Pad(System.Func<Gamepad, ButtonControl> control)
    {
        return Gamepad.current != null && control(Gamepad.current).wasPressedThisFrame;
    }

    private static bool Pressed(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }

    private static bool Held(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].isPressed;
    }
}
