using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Convertit le déplacement de la souris (pixels par image) en vitesse, comme un stick.
/// Sans la division par deltaTime, la sensibilité dépendrait du nombre d'images par seconde.
/// La caméra reste immobile tant que le curseur est libre (menus, dialogues, boutique).
/// </summary>
#if UNITY_EDITOR
[UnityEditor.InitializeOnLoad]
#endif
public class MouseLookProcessor : InputProcessor<Vector2>
{
    public float x = 1f;
    public float y = 1f;

#if UNITY_EDITOR
    static MouseLookProcessor() => Register();
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register()
    {
        InputSystem.RegisterProcessor<MouseLookProcessor>("MouseLook");
    }

    public override Vector2 Process(Vector2 value, InputControl control)
    {
        if (Cursor.lockState != CursorLockMode.Locked || Time.deltaTime <= 0f)
            return Vector2.zero;
        return new Vector2(value.x * x, value.y * y) / Time.deltaTime;
    }
}
