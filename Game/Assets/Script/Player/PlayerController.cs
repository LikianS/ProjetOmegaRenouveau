using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Cinemachine;
using System;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    public CharacterController characterController;
    public Transform cameraTarget;
    public CinemachineFreeLook freeLookCamera;

    [Header("Movement Settings")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float rotationSpeed = 10f;
    public float dashDistance = 5f;
    public float dashDuration = 0.3f;
    public float dashCooldown = 1f;
    public float gravity = 9.8f;
    public float slopeLimit = 45f;

    [Header("Attack Settings")]
    public float attackDuration = 0.5f;
    public float attackCooldown = 0.5f;

    [Header("Enemy Lock")]
    public float lockRange = 10f;
    public LayerMask enemyLayer;
    public Transform currentTarget;

    public PlayerStats playerStats;
    private Vector2 moveInput;
    private bool isSprinting;
    private bool isDashing;
    private bool canDash = true;
    private bool canAttack = true;
    private bool isLockedOn;

    private Vector3 moveDirection;
    private float dashCooldownTimer;
    private float attackCooldownTimer;
    private float verticalVelocity;
    private Transform mainCameraTransform;
    public bool inDialogueMode = false;
    private bool isParrying = false;
    private float parryWindow = 0.2f;
    private float parryStartTime;

    /// <summary>Durée d'étourdissement d'un ennemi dont le coup est paré.</summary>
    public const float ParryStunDuration = 2f;

    /// <summary>Répit après une blessure, pour qu'un groupe ne tue pas en un instant.</summary>
    private const float HurtInvulnerability = 0.6f;
    private float lastHurtTime = float.NegativeInfinity;

    private const float ArrowDelay = 0.2f;
    private LockMarker lockMarker;

    private bool isAttacking = false;
    private AudioSource audioSource;
    public AudioClip attackSound;
    private Collectible interactableItem;

    private float footstepTimer = 0f;
    private float footstepInterval = 0.4f;


    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
        // Fallback if no main camera is tagged in the scene
        mainCameraTransform = (Camera.main != null) ? Camera.main.transform : transform;
        audioSource = GetComponent<AudioSource>();

    }

    private void Update()
    {
        if (playerStats.CurrentHealth <= 0)
        {
            Die();
            return;
        }
        if (inDialogueMode)
        {
            moveInput = Vector2.zero;
            isSprinting = false;
            animator.SetBool("IsRunning", false);
            animator.SetBool("IsSprinting", false);
            return;
        }

        bool isMoving = moveInput.magnitude > 0.1f;

        if (isMoving)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                if (isSprinting)
                {
                    SoundManager.Instance.PlayPlayerRun();
                    footstepInterval = 0.25f; 
                }
                else
                {
                    SoundManager.Instance.PlayPlayerWalk();
                    footstepInterval = 0.5f; 
                }
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            footstepTimer = 0f;
        }

        HandleCooldowns();
        UpdateLock();
        HandleMovement();
    }
    public void PlayAttackSound()
    {
        if (audioSource != null && attackSound != null)
        {
            audioSource.PlayOneShot(attackSound);
        }
    }
    public void ResetAttack()
    {
        isAttacking = false;
    }

    public void SetDialogueMode(bool isInDialogue)
    {
        inDialogueMode = isInDialogue;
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

    private void HandleCooldowns()
    {
        if (!canDash)
        {
            dashCooldownTimer -= Time.deltaTime;
            if (dashCooldownTimer <= 0)
            {
                canDash = true;
            }
        }

        if (!canAttack)
        {
            attackCooldownTimer -= Time.deltaTime;
            if (attackCooldownTimer <= 0)
            {
                canAttack = true;
            }
        }
    }

    private void HandleMovement()
    {
        if (isDashing)
            return;

        if (characterController.isGrounded)
        {
            verticalVelocity = -0.5f;
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        Vector3 forward = mainCameraTransform.forward;
        Vector3 right = mainCameraTransform.right;

        forward.y = 0;
        right.y = 0;
        forward.Normalize();
        right.Normalize();

        moveDirection = forward * moveInput.y + right * moveInput.x;

        bool moving = moveDirection.magnitude > 0.1f;
        if (moving)
            moveDirection.Normalize();

        Vector3 lookDirection = moving ? moveDirection : Vector3.zero;
        if (isLockedOn)
        {
            lookDirection = currentTarget.position - transform.position;
            lookDirection.y = 0;
        }
        if (lookDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        float currentSpeed = isSprinting ? runSpeed * playerStats.SpeedMultiplier : walkSpeed * playerStats.SpeedMultiplier;

        Vector3 horizontalMovement = moveDirection * currentSpeed;

        Vector3 verticalMovement = new Vector3(0, verticalVelocity, 0);

        characterController.Move((horizontalMovement + verticalMovement) * Time.deltaTime);

        if (isSprinting && moveDirection.magnitude > 0.1f)
        {
            playerStats.UseStamina(playerStats.runningStaminaCost * Time.deltaTime);
            if (playerStats.CurrentStamina <= 0)
            {
                isSprinting = false;
                animator.SetBool("IsSprinting", isSprinting);
            }
        }
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = inDialogueMode ? Vector2.zero : context.ReadValue<Vector2>();
        animator.SetBool("IsRunning", moveInput != Vector2.zero);
    }

    public void OnRun(InputAction.CallbackContext context)
    {
        isSprinting = !inDialogueMode && context.performed && playerStats.CurrentStamina > 0;
        animator.SetBool("IsSprinting", isSprinting);
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        if (context.performed && canDash && playerStats.CurrentStamina >= playerStats.dashStaminaCost)
        {
            SoundManager.Instance.PlayPlayerDash();
            StartCoroutine(DashCoroutine());
        }
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (!inDialogueMode && context.performed && canAttack && playerStats.CurrentStamina >= playerStats.AttackCost)
        {
            HandleAttack();
        }
    }

    private void HandleAttack()
    {
        if (isAttacking)
            return;

        isAttacking = true;
        canAttack = false;

        playerStats.UseStamina(playerStats.AttackCost);

        int randomAttackIndex = UnityEngine.Random.Range(1, 4);
        SoundManager.Instance.PlayPlayerAttack();

        animator.SetInteger("AttackIndex", randomAttackIndex);
        animator.SetTrigger("Attack");

        attackCooldownTimer = attackCooldown / playerStats.AttackSpeedMultiplier;

        if (playerStats.equippedWeapon.IsRanged)
            Invoke(nameof(ShootArrow), ArrowDelay);
    }

    private void ShootArrow()
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f + transform.forward * 0.6f;
        Vector3 direction = transform.forward;
        if (isLockedOn && currentTarget != null)
            direction = currentTarget.position + Vector3.up - origin;
        Arrow.Shoot(origin, direction, playerStats.equippedWeapon.range, playerStats, transform.position);
    }

    public void OnLock(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ToggleLock();
        }
    }

    private IEnumerator DashCoroutine()
    {
        isDashing = true;
        canDash = false;
        dashCooldownTimer = dashCooldown / playerStats.SpeedMultiplier;

        playerStats.UseStamina(playerStats.dashStaminaCost);

        Vector3 dashDirection = moveDirection.magnitude > 0.1f ? moveDirection : transform.forward;

        float dashDistanceWithStats = dashDistance * playerStats.SpeedMultiplier;

        float startTime = Time.time;

        while (Time.time < startTime + dashDuration)
        {
            characterController.Move(dashDirection * dashDistanceWithStats * Time.deltaTime / dashDuration);
            yield return null;
        }

        isDashing = false;
    }

    private void ToggleLock()
    {
        if (!isLockedOn)
        {
            SetTarget(FindTarget(true));
        }
        else
        {
            SetTarget(null);
        }
    }

    /// <summary>Ennemi vivant à portée le plus proche du centre de l'écran.</summary>
    private Transform FindTarget(bool onlyVisible)
    {
        float best = Mathf.Infinity;
        Transform closest = null;
        foreach (var hitCollider in Physics.OverlapSphere(transform.position, lockRange, enemyLayer))
        {
            Transform enemy = LivingEnemy(hitCollider);
            if (enemy == null)
                continue;

            Vector3 viewportPoint = Camera.main.WorldToViewportPoint(enemy.position);
            if (onlyVisible && viewportPoint.z <= 0)
                continue;

            float distance = onlyVisible
                ? Vector2.Distance(new Vector2(0.5f, 0.5f), viewportPoint)
                : Vector3.Distance(transform.position, enemy.position);
            if (distance < best)
            {
                best = distance;
                closest = enemy;
            }
        }
        return closest;
    }

    private static Transform LivingEnemy(Component part)
    {
        var melee = part.GetComponentInParent<MeleeEnemyController>();
        if (melee != null)
            return melee.IsDead ? null : melee.transform;
        var enemy = part.GetComponentInParent<EnemyController>();
        return enemy != null && !enemy.IsDead ? enemy.transform : null;
    }

    private void SetTarget(Transform target)
    {
        currentTarget = target;
        isLockedOn = target != null;
        if (lockMarker == null && isLockedOn)
            lockMarker = LockMarker.Create();
        if (lockMarker != null)
            lockMarker.Follow(target);
    }

    /// <summary>Passe à l'ennemi suivant quand la cible meurt ou s'éloigne, et garde la caméra derrière le joueur.</summary>
    private void UpdateLock()
    {
        if (!isLockedOn)
            return;

        if (currentTarget == null || LivingEnemy(currentTarget) == null
            || Vector3.Distance(transform.position, currentTarget.position) > lockRange * 1.5f)
            SetTarget(FindTarget(false));

        if (!isLockedOn || freeLookCamera == null)
            return;

        Vector3 toTarget = currentTarget.position - transform.position;
        float yaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        // Dans ce mode de caméra, l'axe X est un écart ajouté à chaque image, pas un angle absolu.
        float offset = Mathf.DeltaAngle(mainCameraTransform.eulerAngles.y, yaw);
        if (freeLookCamera.m_BindingMode == CinemachineTransposer.BindingMode.SimpleFollowWithWorldUp)
            freeLookCamera.m_XAxis.Value += offset * 5f * Time.deltaTime;
        else
            freeLookCamera.m_XAxis.Value = Mathf.LerpAngle(freeLookCamera.m_XAxis.Value, yaw, 5f * Time.deltaTime);
    }

    private void OnDisable()
    {
        SetTarget(null);
    }

    /// <summary>Inflige des dégâts, sauf si la garde est levée. Renvoie vrai si le coup est paré au bon moment.</summary>
    public bool TakeDamage(int damage)
    {
        if (playerStats.IsDead)
            return false;

        if (isParrying)
        {
            SoundManager.Instance.PlayPlayerParry();
            if (Time.time - parryStartTime > parryWindow)
                return false;
            animator.SetTrigger("Parry");
            return true;
        }

        if (Time.time - lastHurtTime < HurtInvulnerability)
            return false;
        lastHurtTime = Time.time;

        playerStats.TakeDamage(damage);

        if (playerStats.CurrentHealth > 0)
        {
            SoundManager.Instance.PlayPlayerHurt();
            animator.SetTrigger("GetHit");
        }

        GetComponent<HitFeedback>().PlayHitFeedback();
        return false;
    }

    private void Die()
    { 
        if (animator != null)
        {
            animator.SetTrigger("IsDead");
        }
        SoundManager.Instance.PlayPlayerDeath();
        GameProgress.CurrentDungeon = null; // le donjon n'est pas validé
        ScreenFader.FadeAndLoadScene("House Interior", 1f);
        this.enabled = false;
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (inDialogueMode)
        {
            return;
        }

        if (context.performed)
        {
            if (interactableItem != null)
            {
                interactableItem.Collect(playerStats);
                interactableItem = null;
            }
            Collider[] hitColliders = Physics.OverlapSphere(transform.position, 2f); 
            foreach (var hitCollider in hitColliders)
            {
                WeaponPickup weaponPickup = hitCollider.GetComponent<WeaponPickup>();
                if (weaponPickup != null)
                {
                    playerStats.EquipWeapon(weaponPickup.weaponStats);
                    Destroy(weaponPickup.gameObject); 
                    break;
                }
            }
        }
    }

    public void OnParry(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            isParrying = true;
            parryStartTime = Time.time;
            animator.SetBool("IsBlocking", true);
        }
        else if (context.canceled)
        {
            animator.SetBool("IsBlocking", false);
            isParrying = false;
        }
    }

    public void OnPause(InputAction.CallbackContext context)
    {
        if (context.performed)
            PauseMenuManager.Open();
    }

    public void SetInteractableItem(Collectible item)
    {
        interactableItem = item;
    }

    public void ClearInteractableItem(Collectible item)
    {
        if (interactableItem == item)
        {
            interactableItem = null;
        }
    }
}