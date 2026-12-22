using UnityEngine;

public class PlayerInteractionArmor: MonoBehaviour
{
    public ArmorSlot currentArmorSlot;
    public PuzzleManager currentPuzzleManager;

    private bool promptShown;

    void Update()
    {
        UpdatePrompt();
        if (Time.timeScale == 0f || currentPuzzleManager == null)
            return;

        bool changeWeapon = GameInput.PuzzlePrimaryPressed;
        bool changeCrest = GameInput.PuzzleSecondaryPressed;
        if (!changeWeapon && !changeCrest)
            return;

        if (currentArmorSlot != null)
        {
            if (changeWeapon) currentArmorSlot.NextWeapon();
            if (changeCrest) currentArmorSlot.NextCrest();
        }
        currentPuzzleManager.CheckSolution();
    }

    private void UpdatePrompt()
    {
        InteractionManager ui = InteractionManager.Instance;
        bool show = currentPuzzleManager != null && currentArmorSlot != null;
        if (ui == null || (!show && !promptShown))
            return;

        promptShown = show;
        if (show)
        {
            ui.ShowInteraction($"{GameInput.PuzzlePrimaryLabel} : arme\n{GameInput.PuzzleSecondaryLabel} : blason");
            ui.PositionInteractionUI(transform.position + Vector3.up * 1.5f);
        }
        else
        {
            ui.HideInteraction();
        }
    }
}
