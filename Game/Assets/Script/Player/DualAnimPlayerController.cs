using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public class DualAnimPlayerController : MonoBehaviour
{
    [Header("Références")]
    public Animator animator;
    public PlayerStats playerStats;
    public float moveSpeed = 3f;
    public string idleAnimNormal = "Idle";
    public string walkAnimNormal = "Walk";
    public string idleAnimAlt = "Idle_Alt";
    public string walkAnimAlt = "Walk_Alt";

    private CharacterController characterController;
    private Vector2 moveInput;
    private bool useAltAnim = false;
    private bool isWalking = false;

    private Collectible interactableCollectible;
    private AchievementPickup interactablePickup;
    private Teleporter interactableTeleporter;
    private HomeSpot interactableSpot;

    [Header("Détection d'interaction")]
    public float interactDistance = 2f;
    public float interactSphereRadius = 0.5f;

    [Header("Changement d'animation par collectibles")]
    public int collectibleAnimSwitchThreshold = 5;

    public int collectiblesRestants;

    /// <summary>Les succès du Refuge donnent la force de ranger ici.</summary>
    private string NoStrength(AchievementPickup item) =>
        $"Je n'en ai pas la force\n<size=75%>Force : {playerStats.baseStats.achievement} (il en faut {item.achievementCost})</size>";

    private static bool OnThePhone => HomeLife.Instance != null && HomeLife.Instance.Talking;

    private const float PhoneReach = 2.5f;

    private bool promptShown;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        Vector3 move = new Vector3(moveInput.x, 0, moveInput.y);
        if (move.magnitude > 0.1f)
        {
            isWalking = true;
            characterController.Move(move.normalized * moveSpeed * Time.deltaTime);
            if (move != Vector3.zero)
                transform.forward = move.normalized;
        }
        else
        {
            isWalking = false;
        }

        collectiblesRestants = AchievementPickup.Remaining;

        bool shouldUseAlt = collectiblesRestants <= collectibleAnimSwitchThreshold;
        if (shouldUseAlt != useAltAnim)
        {
            useAltAnim = shouldUseAlt;
        }

        if (animator != null)
        {
            string state = useAltAnim
                ? (isWalking ? walkAnimAlt : idleAnimAlt)
                : (isWalking ? walkAnimNormal : idleAnimNormal);

            if (!animator.GetCurrentAnimatorStateInfo(0).IsName(state))
                animator.Play(state);
        }
        DetectInteractableInFront();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    public void OnPause(InputAction.CallbackContext context)
    {
        if (context.performed)
            PauseMenuManager.Open();
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (OnThePhone)
            {
                HomeLife.Instance.NextLine();
                return;
            }
            if (interactableCollectible != null)
            {
                interactableCollectible.Collect(playerStats);
                interactableCollectible = null;
                InteractionManager.Instance?.HideInteraction();
                return;
            }
            if (interactablePickup != null)
            {
                int cost = interactablePickup.achievementCost;
                if (playerStats.baseStats.achievement >= cost)
                {
                    playerStats.AddAchievement(-cost);
                    Vector3 place = interactablePickup.transform.position;
                    interactablePickup.Collect();
                    HomeLife.Instance.OnTidied(place);
                    if (GameManager.Instance != null)
                        GameManager.Instance.SaveGame();
                    interactablePickup = null;
                    InteractionManager.Instance?.HideInteraction();
                }
                else
                {
                    InteractionManager.Instance?.ShowInteraction(NoStrength(interactablePickup));
                }
                return;
            }
            if (interactableSpot != null)
            {
                interactableSpot.Use();
                return;
            }
            if (interactableTeleporter != null)
            {
                if (!string.IsNullOrEmpty(interactableTeleporter.sceneName))
                {
                    ScreenFader.FadeAndLoadScene(interactableTeleporter.sceneName, 1f);
                }
                else
                {
                    InteractionManager.Instance?.ShowInteraction("Aucune scène cible définie !");
                }
                interactableTeleporter = null;
                return;
            }
        }
    }

    /// <summary>Objet visé devant soi, ou à défaut le plus proche de ceux que l'on touche déjà.</summary>
    private Collider FindTarget()
    {
        // Un téléphone qui sonne passe avant le bureau : on ne repart pas au Refuge en voulant décrocher.
        if (FamilyCall.Ringing && HomeLife.Instance != null)
        {
            Collider phone = HomeLife.Instance.Phone;
            if (Vector3.Distance(phone.ClosestPoint(transform.position), transform.position) < PhoneReach)
                return phone;
        }

        Vector3 chest = transform.position + Vector3.up * 0.5f;
        if (Physics.SphereCast(chest, interactSphereRadius, transform.forward, out RaycastHit hit, interactDistance)
            && IsInteractable(hit.collider))
            return hit.collider;

        // Un SphereCast ignore les objets dans lesquels il commence : ceux contre lesquels on est collé.
        Vector3 near = chest + transform.forward * 0.4f;
        return Physics.OverlapSphere(near, interactSphereRadius + 0.2f)
            .Where(IsInteractable)
            .OrderBy(c => (c.bounds.ClosestPoint(near) - near).sqrMagnitude)
            .FirstOrDefault();
    }

    private static bool IsInteractable(Collider item) =>
        item.GetComponent<Collectible>() != null || item.GetComponent<AchievementPickup>() != null
        || item.GetComponent<Teleporter>() != null || item.GetComponentInParent<HomeSpot>() != null;

    private void DetectInteractableInFront()
    {
        interactableCollectible = null;
        interactablePickup = null;
        interactableTeleporter = null;
        interactableSpot = null;

        if (ShopManager.IsOpen)
            return;

        Collider target = OnThePhone ? null : FindTarget();
        if (target != null)
        {
            var collectible = target.GetComponent<Collectible>();
            if (collectible != null)
            {
                interactableCollectible = collectible;
                InteractionManager.Instance?.ShowInteraction($"Appuyer sur {GameInput.InteractLabel} pour ramasser {collectible.Label}");
                promptShown = true;
                InteractionManager.Instance?.PositionInteractionUI(collectible.transform.position + Vector3.up * 1.5f);
                return;
            }
            var pickup = target.GetComponent<AchievementPickup>();
            if (pickup != null)
            {
                interactablePickup = pickup;
                if (playerStats.baseStats.achievement >= pickup.achievementCost)
                {
                    InteractionManager.Instance?.ShowInteraction(
                        $"Appuyer sur {GameInput.InteractLabel} pour ranger\n<size=75%>Force : {playerStats.baseStats.achievement} (il en faut {pickup.achievementCost})</size>");
                }
                else
                {
                    InteractionManager.Instance?.ShowInteraction(NoStrength(pickup));
                }
                promptShown = true;
                InteractionManager.Instance?.PositionInteractionUI(pickup.transform.position + Vector3.up * 1.5f);
                return;
            }
            var spot = target.GetComponentInParent<HomeSpot>();
            if (spot != null)
            {
                interactableSpot = spot;
                InteractionManager.Instance?.ShowInteraction($"Appuyer sur {GameInput.InteractLabel} pour {spot.Action}");
                promptShown = true;
                InteractionManager.Instance?.PositionInteractionUI(target.bounds.center + Vector3.up);
                return;
            }
            var teleporter = target.GetComponent<Teleporter>();
            if (teleporter != null)
            {
                interactableTeleporter = teleporter;
                InteractionManager.Instance?.ShowInteraction(
                    $"Appuyer sur {GameInput.InteractLabel} pour rejoindre {teleporter.destination}");
                promptShown = true;
                InteractionManager.Instance?.PositionInteractionUI(teleporter.transform.position + Vector3.up * 1.5f);
                return;
            }
        }
        if (promptShown)
        {
            promptShown = false;
            InteractionManager.Instance?.HideInteraction();
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        Vector3 direction = transform.forward;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(origin, interactSphereRadius);

        Gizmos.DrawWireSphere(origin + direction * interactDistance, interactSphereRadius);

        int segments = 16;
        for (int i = 0; i < segments; i++)
        {
            float angle1 = (i / (float)segments) * Mathf.PI * 2f;
            float angle2 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
            Vector3 offset1 = new Vector3(Mathf.Cos(angle1), 0, Mathf.Sin(angle1)) * interactSphereRadius;
            Vector3 offset2 = new Vector3(Mathf.Cos(angle2), 0, Mathf.Sin(angle2)) * interactSphereRadius;

            Vector3 start1 = origin + offset1;
            Vector3 end1 = origin + direction * interactDistance + offset1;
            Vector3 start2 = origin + offset2;
            Vector3 end2 = origin + direction * interactDistance + offset2;

            Gizmos.DrawLine(start1, end1);
            Gizmos.DrawLine(start1, start2);
            Gizmos.DrawLine(end1, end2);
        }
    }
#endif

    public void SetDialogueMode(bool isInDialogue)
    {
        if (isInDialogue)
        {
            moveInput = Vector2.zero;
            characterController.enabled = false;
        }
        else
        {
            characterController.enabled = true;
        }
    }
}
