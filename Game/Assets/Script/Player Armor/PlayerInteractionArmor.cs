using UnityEngine;

public class PlayerInteractionArmor: MonoBehaviour
{
    public ArmorSlot currentArmorSlot;
    public PuzzleManager currentPuzzleManager;

    void Update()
    {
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
}
