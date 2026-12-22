using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DialogueZone : MonoBehaviour
{
    [Header("Dialogue à lancer")]
    public DialogueData dialogueData;

    private bool triggered = false;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        bool isPlayer = other.GetComponent<PlayerController>() != null || other.GetComponent<DualAnimPlayerController>() != null;
        if (isPlayer && dialogueData != null)
        {
            DialogueSystem dialogueSystem = FindAnyObjectByType<DialogueSystem>();
            if (dialogueSystem != null && !dialogueSystem.IsInDialogue)
            {
                triggered = true;
                dialogueSystem.StartDialogueFromData(dialogueData, OnDialogueEnd);
            }
        }
    }

    private void OnDialogueEnd()
    {
        gameObject.SetActive(false);
    }
}

