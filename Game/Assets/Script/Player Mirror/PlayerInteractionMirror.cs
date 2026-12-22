using UnityEngine;

public class PlayerInteractionMirror : MonoBehaviour
{
    public Transform holdPoint;
    private GameObject heldMirror;
    private bool promptShown;

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (GameInput.PuzzlePrimaryPressed)
        {
            if (heldMirror == null)
            {
                TryPickMirror();
            }
            else
            {
                heldMirror.GetComponent<MirrorPlacer>().TryPlace();
                heldMirror = null;
            }
        }

        if (heldMirror != null && GameInput.PuzzleSecondaryPressed)
        {
            heldMirror.GetComponent<MirrorPlacer>().Rotate();
        }

        UpdatePrompt();
    }

    private void UpdatePrompt()
    {
        InteractionManager ui = InteractionManager.Instance;
        string prompt = heldMirror != null
            ? $"{GameInput.PuzzlePrimaryLabel} : poser le miroir\n{GameInput.PuzzleSecondaryLabel} : tourner"
            : FindMirror() != null ? $"{GameInput.PuzzlePrimaryLabel} : prendre le miroir" : null;
        if (ui == null || (prompt == null && !promptShown))
            return;

        promptShown = prompt != null;
        if (promptShown)
        {
            ui.ShowInteraction(prompt);
            ui.PositionInteractionUI(transform.position + Vector3.up * 1.5f);
        }
        else
        {
            ui.HideInteraction();
        }
    }

    private MirrorPlacer FindMirror()
    {
        foreach (Collider hit in Physics.OverlapSphere(transform.position, 1.5f))
        {
            if (hit.TryGetComponent(out MirrorPlacer mirror))
                return mirror;
        }
        return null;
    }

    void TryPickMirror()
    {
        MirrorPlacer mirror = FindMirror();
        if (mirror == null)
            return;
        heldMirror = mirror.gameObject;
        mirror.PickUp(holdPoint);
    }
}
