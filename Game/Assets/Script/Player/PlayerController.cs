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

    /// <summary>L'esquive traverse les pièges sans dommage.</summary>
    public bool IsDashing => isDashing;
    private bool canDash = true;
    private bool canAttack = true;
    private bool isLockedOn;

    /// <summary>Un appui donné un peu trop tôt n'est pas perdu : il part dès que le geste en cours le permet.</summary>
    private const float Patience = 0.35f;
    private float attackAsked = float.NegativeInfinity, dashAsked = float.NegativeInfinity, skillAsked = float.NegativeInfinity;

    // Le héros s'élance et s'arrête en un clin d'œil, sans à-coup.
    private const float Impetus = 45f;
    private Vector3 stride;

    // Sans verrouillage, un coup se tourne de lui-même vers l'ennemi presque en face.
    private const float MeleeAssist = 60f, ShotAssist = 10f;

    private const float HitPause = 0.05f, KillPause = 0.09f;
    private float pauseEnd;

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

    private const float NextHitDelay = 0.15f;
    private const float ThrustRadius = 0.7f;
    private const float MaxGestureSpeed = 2f;
    private const float WhirlwindRadius = 3f;
    private const float FrostRadius = 5f;
    private const float FrostStun = 2.5f;
    private float skillReadyTime;
    private float stunReadyTime;
    private LockMarker lockMarker;

    // Une flaque ou un sol qui colle : part de sa vitesse, et jusqu'à quand.
    private float slowness = 1f, slowUntil;

    /// <summary>Ralentit le héros pendant ce temps.</summary>
    public void Slow(float share, float seconds)
    {
        slowness = share;
        slowUntil = Time.time + seconds;
    }

    /// <summary>Repose le héros, sans l'élan de sa chute.</summary>
    public void Land() => verticalVelocity = 0f;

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
        if (GetComponent<SafeGround>() == null)
            gameObject.AddComponent<SafeGround>();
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
                    SoundManager.Instance?.PlayPlayerRun();
                    footstepInterval = 0.25f; 
                }
                else
                {
                    SoundManager.Instance?.PlayPlayerWalk();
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
        HonourRequests();
        if (pauseEnd > 0f && Time.unscaledTime >= pauseEnd)
            ResumeGesture();
        if (GameInput.SwapPressed && Time.timeScale > 0f)
            SwapWeapon();

        if (GameInput.SkillPressed && Time.timeScale > 0f)
            skillAsked = Time.time;
        if (Time.time - skillAsked <= Patience && UseSkill())
            skillAsked = float.NegativeInfinity;
    }

    /// <summary>Exécute les appuis mémorisés dès que c'est possible.</summary>
    private void HonourRequests()
    {
        if (Time.time - dashAsked <= Patience && CanDash)
            Dash();
        if (Time.time - attackAsked <= AttackPatience && CanAttack)
            HandleAttack();
    }

    /// <summary>Un appui donné dès que le coup a porté reste valable, au rythme de l'arme : une arme lente l'attend plus longtemps.</summary>
    private float AttackPatience => Mathf.Max(Patience, 0.75f * attackCooldown / playerStats.AttackSpeedMultiplier);

    private void ForgetRequests() => attackAsked = dashAsked = skillAsked = float.NegativeInfinity;

    /// <summary>Suspend un instant le geste du héros quand son coup porte : on sent l'impact, sans arrêter le jeu.</summary>
    private void PauseGesture(float duration)
    {
        if (animator == null)
            return;
        animator.speed = 0.05f;
        pauseEnd = Time.unscaledTime + duration;
    }

    private void ResumeGesture()
    {
        pauseEnd = 0f;
        if (animator != null)
            animator.speed = 1f;
    }

    public void PlayAttackSound()
    {
        if (audioSource != null && attackSound != null)
        {
            audioSource.PlayOneShot(attackSound);
        }
    }
    public void SetDialogueMode(bool isInDialogue)
    {
        if (isInDialogue && !inDialogueMode)
            animator.SetTrigger("Interact");
        inDialogueMode = isInDialogue;
        if (isInDialogue)
        {
            moveInput = Vector2.zero;
            stride = Vector3.zero;
            ForgetRequests();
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
        // Un stick à peine poussé fait marcher plus doucement.
        float push = Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(0.1f, 0.9f, moveDirection.magnitude));
        if (moving)
            moveDirection.Normalize();

        Vector3 lookDirection = moving ? moveDirection : Vector3.zero;
        if (isLockedOn && currentTarget != null)
        {
            lookDirection = currentTarget.position - transform.position;
            lookDirection.y = 0;
        }
        if (lookDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Face à une cible verrouillée, on se déplace de côté ou à reculons.
        Vector3 step = isLockedOn && moving ? transform.InverseTransformDirection(moveDirection) : Vector3.forward;
        animator.SetFloat("MoveX", step.x, 0.08f, Time.deltaTime);
        animator.SetFloat("MoveZ", step.z, 0.08f, Time.deltaTime);

        float currentSpeed = isSprinting ? runSpeed * playerStats.SpeedMultiplier : walkSpeed * playerStats.SpeedMultiplier;
        if (Time.time < slowUntil)
            currentSpeed *= slowness;

        stride = Vector3.MoveTowards(stride, moving ? moveDirection * (currentSpeed * push) : Vector3.zero, Impetus * Time.deltaTime);

        Vector3 verticalMovement = new Vector3(0, verticalVelocity, 0);

        characterController.Move((stride + verticalMovement) * Time.deltaTime);

        if (isSprinting && moveDirection.magnitude > 0.1f)
        {
            playerStats.UseStamina(playerStats.runningStaminaCost * Boons.RunCost * Time.deltaTime);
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

    private float DashCost => playerStats.dashStaminaCost * Favors.DashCost;

    public void OnDash(InputAction.CallbackContext context)
    {
        if (!context.performed || inDialogueMode || !enabled)
            return;
        dashAsked = Time.time;
        if (CanDash)
            Dash();
    }

    private bool CanDash => canDash && !isDashing && playerStats.CurrentStamina >= DashCost;

    private void Dash()
    {
        dashAsked = float.NegativeInfinity;
        ResumeGesture();
        SoundManager.Instance?.PlayPlayerDash();
        Vector3 way = moveDirection.magnitude > 0.1f ? transform.InverseTransformDirection(moveDirection) : Vector3.forward;
        animator.SetFloat("DashX", way.x);
        animator.SetFloat("DashZ", way.z);
        animator.SetTrigger("Dash");
        StartCoroutine(DashCoroutine());
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (!context.performed || inDialogueMode || !enabled)
            return;
        attackAsked = Time.time;
        if (CanAttack)
            HandleAttack();
    }

    private bool CanAttack => canAttack && !isAttacking && playerStats.CurrentStamina >= playerStats.AttackCost;

    private void HandleAttack()
    {
        attackAsked = float.NegativeInfinity;
        isAttacking = true;
        canAttack = false;
        FaceNearestFoe();

        WeaponStats weapon = playerStats.equippedWeapon;
        playerStats.UseStamina(playerStats.AttackCost);
        SoundManager.Instance?.PlayPlayerAttack();

        attackCooldownTimer = attackCooldown / playerStats.AttackSpeedMultiplier;
        WeaponKind kind = WeaponKind.Of(weapon.weaponName);
        animator.SetInteger("AttackIndex", kind.attacks[UnityEngine.Random.Range(0, kind.attacks.Length)]);
        animator.SetFloat("AttackSpeed", GestureSpeed);
        animator.SetTrigger("Attack");
        StartCoroutine(Strike(weapon, kind));
    }

    /// <summary>Se tourne vers l'ennemi le plus en face, s'il est à portée. Le verrouillage, lui, décide seul.</summary>
    private void FaceNearestFoe()
    {
        if (isLockedOn)
            return;
        WeaponStats weapon = playerStats.equippedWeapon;
        float reach = weapon.IsRanged ? weapon.range : weapon.range + 1.5f, best = weapon.IsRanged ? ShotAssist : MeleeAssist;
        Vector3 facing = moveDirection.sqrMagnitude > 0.01f ? moveDirection : transform.forward, chosen = Vector3.zero;
        foreach (Collider part in Physics.OverlapSphere(transform.position, reach, enemyLayer))
        {
            Transform enemy = Combat.LivingEnemy(part);
            if (enemy == null)
                continue;
            Vector3 way = enemy.position - transform.position;
            way.y = 0f;
            float turn = Vector3.Angle(facing, way);
            if (turn >= best || way.sqrMagnitude < 0.01f)
                continue;
            best = turn;
            chosen = way;
        }
        if (chosen != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(chosen);
    }

    /// <summary>Une arme plus rapide accélère le geste ; une arme lente garde un geste normal et fait seulement attendre plus.</summary>
    private float GestureSpeed => Mathf.Clamp(playerStats.AttackSpeedMultiplier, 1f, MaxGestureSpeed);

    /// <summary>Étourdissement que l'arme inflige maintenant : il faut ensuite attendre pour recommencer.</summary>
    private float TakeStun(WeaponKind weapon)
    {
        if (weapon.stun <= 0f || Time.time < stunReadyTime)
            return 0f;
        stunReadyTime = Time.time + WeaponKind.StunDelay;
        return weapon.stun;
    }

    /// <summary>Le coup porte quand l'animation atteint l'ennemi, pas dès l'appui.</summary>
    private IEnumerator Strike(WeaponStats weapon, WeaponKind kind)
    {
        float speed = GestureSpeed;
        float spent = kind.delay;
        yield return new WaitForSeconds(kind.delay / speed);
        if (weapon.IsRanged)
        {
            Shoot(AimDirection());
        }
        else
        {
            for (int i = 0; i < kind.hits; i++)
            {
                if (i > 0)
                {
                    spent += NextHitDelay;
                    yield return new WaitForSeconds(NextHitDelay / speed);
                }
                Swing(weapon, kind);
            }
        }
        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - spent) / speed);
        isAttacking = false;
    }

    private void Swing(WeaponStats weapon, WeaponKind kind)
    {
        // L'étourdissement n'est consommé que si le coup porte.
        float stun = Time.time >= stunReadyTime ? kind.stun : 0f;
        int hits;
        if (kind.thrust)
        {
            hits = Combat.HurtLine(transform.position + transform.forward * 0.5f, transform.position + transform.forward * weapon.range,
                ThrustRadius, playerStats.RollDamage, transform.position, kind.push, stun);
        }
        else
        {
            Vector3 center = transform.position + transform.forward * (weapon.range * 0.5f);
            hits = Combat.HurtArea(center, weapon.range * 0.6f + 0.3f, playerStats.RollDamage, transform.position, kind.push, stun);
        }
        if (hits == 0)
            return;

        PauseGesture(HitPause);
        CameraShake.Kick(0.15f, 0.1f);
        if (stun > 0f)
            stunReadyTime = Time.time + WeaponKind.StunDelay;
        playerStats.RestoreStamina(kind.energy * hits);
        Color color = stun > 0f ? Effects.Gold : kind.energy > 0f ? Effects.Soul : Effects.Steel;
        Effects.Burst(transform.position + transform.forward * (weapon.range * 0.7f), color, 0.8f, 10);
    }

    private Vector3 ShotOrigin => transform.position + Vector3.up * 0.3f + transform.forward * 0.6f;

    private Vector3 AimDirection()
    {
        return isLockedOn && currentTarget != null
            ? currentTarget.position + Vector3.up - ShotOrigin
            : transform.forward;
    }

    private void Shoot(Vector3 direction, float share = 1f)
    {
        float stun = TakeStun(WeaponKind.Of(playerStats.equippedWeapon.weaponName));
        Arrow.Shoot(ShotOrigin, direction, playerStats.equippedWeapon, playerStats, transform.position, stun, share);
    }

    /// <summary>Prend en main l'arme suivante parmi celles que le héros possède.</summary>
    public void SwapWeapon()
    {
        if (isAttacking || inDialogueMode || isParrying)
            return;
        List<string> mine = playerStats.UsableWeapons;
        if (mine.Count < 2)
            return;
        int next = (mine.IndexOf(playerStats.equippedWeapon.weaponName) + 1) % mine.Count;
        playerStats.EquipWeapon(playerStats.GetWeaponByName(mine[next]));
        SoundManager.Instance?.PlayUIMove();
    }

    /// <summary>Attente restante avant la prochaine compétence, de 1 (vient de servir) à 0 (prête).</summary>
    public float SkillWait => Mathf.Clamp01((skillReadyTime - Time.time) / SkillCooldown);

    private static float SkillCooldown => Hero.Current.skillCooldown * (Story.HasGift(Emotion.Stress) ? 0.75f : 1f) * Favors.SkillDelay;

    /// <summary>Lance la compétence de la classe si elle est prête et que l'endurance suffit.</summary>
    public bool UseSkill()
    {
        Hero hero = Hero.Current;
        if (isAttacking || Time.time < skillReadyTime || playerStats.CurrentStamina < hero.skillCost)
            return false;

        isAttacking = true;
        skillReadyTime = Time.time + SkillCooldown;
        playerStats.UseStamina(hero.skillCost);
        SoundManager.Instance?.PlayPlayerAttack();
        animator.SetTrigger("Skill");
        StartCoroutine(SkillRoutine(hero.skill));
        return true;
    }

    private IEnumerator SkillRoutine(Hero.Skill skill)
    {
        yield return new WaitForSeconds(0.25f);
        Vector3 feet = transform.position + Vector3.down * 0.8f;
        switch (skill)
        {
            case Hero.Skill.Whirlwind:
                for (int i = 0; i < 2; i++)
                {
                    Combat.HurtArea(transform.position, WhirlwindRadius, playerStats.RollDamage, transform.position, 2f);
                    Effects.Ring(feet, Effects.Steel, WhirlwindRadius);
                    yield return new WaitForSeconds(0.35f);
                }
                break;

            case Hero.Skill.Volley:
                Vector3 aim = AimDirection();
                for (int i = -2; i <= 2; i++)
                    Shoot(Quaternion.Euler(0f, i * 9f, 0f) * aim, WeaponKind.Of(playerStats.equippedWeapon.weaponName).volleyShare);
                break;

            case Hero.Skill.FrostNova:
                Combat.HurtArea(transform.position, FrostRadius, playerStats.RollDamage, transform.position, 1f, FrostStun);
                Effects.Ring(feet, Effects.Frost, FrostRadius);
                break;
        }
        yield return new WaitForSeconds(0.3f);
        isAttacking = false;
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

        playerStats.UseStamina(DashCost);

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
            Transform enemy = Combat.LivingEnemy(hitCollider);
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

        if (currentTarget == null || Combat.LivingEnemy(currentTarget) == null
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
        StopAllCoroutines();
        isAttacking = isDashing = false;
        stride = Vector3.zero;
        ForgetRequests();
        ResumeGesture();
    }

    /// <summary>
    /// Inflige des dégâts, sauf si la garde est levée. Renvoie vrai si le coup est paré au bon moment.
    /// Une garde ordinaire n'arrête que la moitié d'une attaque de zone.
    /// </summary>
    public bool TakeDamage(int damage, bool area = false)
    {
        if (playerStats.IsDead)
            return false;

        if (isParrying)
        {
            SoundManager.Instance?.PlayPlayerParry();
            if (Time.time - parryStartTime <= parryWindow)
            {
                animator.SetTrigger("Parry");
                Effects.Burst(transform.position + transform.forward * 0.8f + Vector3.up * 0.3f, Effects.Gold, 1.2f, 22);
                Effects.Ring(transform.position + Vector3.down * 0.8f, Effects.Gold, 2f);
                CameraShake.Kick(0.35f, 0.15f);
                PauseGesture(KillPause);
                GameProgress.Data.blowsParried++;
                Favors.Refresh();
                return true;
            }
            Effects.Burst(transform.position + transform.forward * 0.7f, Effects.Steel, 0.6f, 8);
            if (!area)
                return false;
            damage /= 2;
        }

        if (Time.time - lastHurtTime < HurtInvulnerability)
            return false;
        lastHurtTime = Time.time;

        playerStats.TakeDamage(Mathf.RoundToInt(damage * (1f - Hero.Current.armor) * Favors.Harm * Comfort.Harm));

        if (playerStats.CurrentHealth > 0)
        {
            SoundManager.Instance?.PlayPlayerHurt();
            animator.SetTrigger("GetHit");
        }

        if (TryGetComponent(out HitFeedback feedback))
            feedback.PlayHitFeedback();
        return false;
    }

    /// <summary>Le héros lève les bras face à la caméra, même quand le temps du jeu est arrêté.</summary>
    public void Celebrate(bool on)
    {
        animator.updateMode = on ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
        animator.SetBool("Victory", on);
        Vector3 toCamera = mainCameraTransform.position - transform.position;
        toCamera.y = 0f;
        if (on && toCamera.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(toCamera);
    }

    private void Die()
    { 
        ResumeGesture();
        if (animator != null)
        {
            animator.SetTrigger("IsDead");
        }
        SoundManager.Instance?.PlayPlayerDeath();
        GameProgress.CurrentDungeon = null; // le donjon n'est pas validé
        GameFlow.FallBack();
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
                animator.SetTrigger("PickUp");
                interactableItem.Collect(playerStats);
                interactableItem = null;
            }
            Collider[] hitColliders = Physics.OverlapSphere(transform.position, 2f); 
            foreach (var hitCollider in hitColliders)
            {
                WeaponPickup weaponPickup = hitCollider.GetComponent<WeaponPickup>();
                if (weaponPickup != null)
                {
                    animator.SetTrigger("PickUp");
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