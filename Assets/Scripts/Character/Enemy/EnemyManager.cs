using System.Collections;
using UnityEngine;

public class EnemyManager : CharacterManager
{
    [HideInInspector] public EnemyStatsManager enemyStatsManager;
    [Header("AI")]
    [SerializeField, Min(0.5f)] private float detectionRadius = 12f;
    [SerializeField, Min(0.5f)] private float attackRange = 1.7f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 2.8f;
    [SerializeField, Min(1f)] private float turnSpeed = 540f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.6f;
    [SerializeField, Min(0f)] private float attackWindup = 0.42f;
    [SerializeField, Min(0.05f)] private float attackActiveTime = 0.18f;
    [SerializeField, Min(0f)] private float attackDamage = 12f;
    [SerializeField, Min(0f)] private float weaponHitboxPadding = 0.08f;
    [SerializeField] private Vector3 swingHitboxCenter = new Vector3(0f, 1f, 0.75f);
    [SerializeField] private Vector3 swingHitboxSize = new Vector3(1.2f, 1.4f, 2f);
    [SerializeField] private LayerMask attackLayers = ~0;

    private int combatLayerIndex = -1;
    private int fullBodyCombatLayerIndex = -1;
    private int actionOverrideLayerIndex = -1;
    private PlayerManager target;
    private Renderer weaponRenderer;
    private BoxCollider weaponHitbox;
    private BoxCollider swingHitbox;
    private float nextTargetSearchTime;
    private float nextAttackTime;
    private float verticalVelocity;
    private bool attackRunning;
    private static readonly int HorizontalParameter = Animator.StringToHash("Horizontal");
    private static readonly int VerticalParameter = Animator.StringToHash("Vertical");
    private static readonly int IsAttackingParameter = Animator.StringToHash("IsAttacking");

    protected override void Awake()
    {
        base.Awake();
        enemyStatsManager = GetComponent<EnemyStatsManager>();
        if (animator != null)
        {
            combatLayerIndex = animator.GetLayerIndex("Combat");
            fullBodyCombatLayerIndex = animator.GetLayerIndex("Combat Full Body");
            actionOverrideLayerIndex = animator.GetLayerIndex("Action Override");
            if (combatLayerIndex >= 0) animator.SetLayerWeight(combatLayerIndex, 1f);
            if (fullBodyCombatLayerIndex >= 0) animator.SetLayerWeight(fullBodyCombatLayerIndex, 0f);
        }
        FindWeapon();
        CreateSwingHitbox();
        nextTargetSearchTime = Time.time;
    }

    protected override void Update()
    {
        base.Update();
        if (Time.timeScale <= 0f || isDead || characterController == null || !characterController.enabled) return;

        if (Time.time >= nextTargetSearchTime)
        {
            nextTargetSearchTime = Time.time + 0.25f;
            FindPlayerTarget();
        }

        ApplyGravity();
        if (target == null || target.isDead)
        {
            target = null;
            SetMovementAnimation(0f);
            MoveCharacter(Vector3.zero);
            return;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        if (distance > detectionRadius * 1.5f)
        {
            target = null;
            SetMovementAnimation(0f);
            MoveCharacter(Vector3.zero);
            return;
        }

        if (toTarget.sqrMagnitude > 0.001f)
        {
            Quaternion faceTarget = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, faceTarget, turnSpeed * Time.deltaTime);
        }

        if (attackRunning)
        {
            SetMovementAnimation(0f);
            MoveCharacter(Vector3.zero);
            return;
        }

        if (distance > attackRange)
        {
            SetMovementAnimation(1f);
            MoveCharacter(toTarget.normalized * moveSpeed);
            return;
        }

        SetMovementAnimation(0f);
        MoveCharacter(Vector3.zero);
        if (Time.time >= nextAttackTime)
            StartCoroutine(PerformAttack(target));
    }

    private void FindPlayerTarget()
    {
        if (target != null && !target.isDead &&
            Vector3.Distance(transform.position, target.transform.position) <= detectionRadius * 1.5f)
            return;

        target = null;
        PlayerManager[] players = FindObjectsByType<PlayerManager>(FindObjectsSortMode.None);
        float closestDistanceSquared = detectionRadius * detectionRadius;
        foreach (PlayerManager candidate in players)
        {
            if (candidate == null || candidate.isDead) continue;
            float distanceSquared = (candidate.transform.position - transform.position).sqrMagnitude;
            if (distanceSquared > closestDistanceSquared) continue;
            closestDistanceSquared = distanceSquared;
            target = candidate;
        }
    }

    private void ApplyGravity()
    {
        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += Physics.gravity.y * Time.deltaTime;
    }

    private void MoveCharacter(Vector3 horizontalVelocity)
    {
        characterController.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        isGrounded = characterController.isGrounded;
    }

    private void SetMovementAnimation(float forward)
    {
        if (animator == null) return;
        animator.SetFloat(HorizontalParameter, 0f, 0.12f, Time.deltaTime);
        animator.SetFloat(VerticalParameter, forward, 0.12f, Time.deltaTime);
    }

    private IEnumerator PerformAttack(PlayerManager attackedPlayer)
    {
        attackRunning = true;
        nextAttackTime = Time.time + attackCooldown;
        isPerformingAction = true;
        canMove = false;
        canRotate = true;
        if (animator != null)
        {
            animator.SetBool(IsAttackingParameter, true);
            if (fullBodyCombatLayerIndex >= 0)
            {
                animator.SetLayerWeight(fullBodyCombatLayerIndex, 1f);
                animator.CrossFadeInFixedTime("Combat Full Body.Attack_01", 0.08f, fullBodyCombatLayerIndex);
            }
            else
            {
                animator.CrossFadeInFixedTime("Attack_01", 0.08f);
            }
        }

        yield return new WaitForSeconds(attackWindup);
        if (isDead)
        {
            if (weaponHitbox != null) weaponHitbox.enabled = false;
            if (swingHitbox != null) swingHitbox.enabled = false;
            attackRunning = false;
            yield break;
        }

        if (weaponHitbox != null)
            weaponHitbox.enabled = true;
        if (swingHitbox != null)
            swingHitbox.enabled = true;
        bool dealtDamage = false;
        float activeTimer = 0f;
        while (activeTimer < attackActiveTime && !dealtDamage && attackedPlayer != null && !attackedPlayer.isDead)
        {
            dealtDamage = TryHitPlayer(attackedPlayer);
            activeTimer += Time.deltaTime;
            yield return null;
        }
        if (weaponHitbox != null)
            weaponHitbox.enabled = false;
        if (swingHitbox != null)
            swingHitbox.enabled = false;

        if (isDead)
        {
            attackRunning = false;
            yield break;
        }

        float recoveryTime = Mathf.Max(0.15f, GetAttackAnimationDuration() - attackWindup - attackActiveTime);
        yield return new WaitForSeconds(recoveryTime);
        if (isDead)
        {
            attackRunning = false;
            yield break;
        }

        if (animator != null)
        {
            animator.SetBool(IsAttackingParameter, false);
            if (fullBodyCombatLayerIndex >= 0)
                animator.SetLayerWeight(fullBodyCombatLayerIndex, 0f);
        }
        isPerformingAction = false;
        canMove = true;
        canRotate = true;
        attackRunning = false;
    }

    private bool TryHitPlayer(PlayerManager attackedPlayer)
    {
        if (isDead || attackedPlayer == null || attackedPlayer.isDead)
            return false;

        if (weaponHitbox != null && weaponHitbox.enabled && OverlapHitsPlayer(weaponHitbox, attackedPlayer, weaponHitboxPadding))
            return true;
        return swingHitbox != null && swingHitbox.enabled && OverlapHitsPlayer(swingHitbox, attackedPlayer, 0.12f);
    }

    private bool OverlapHitsPlayer(BoxCollider hitbox, PlayerManager attackedPlayer, float padding)
    {
        Physics.SyncTransforms();
        Bounds bounds = hitbox.bounds;
        Collider[] hits = Physics.OverlapBox(bounds.center,
            bounds.extents + Vector3.one * padding,
            Quaternion.identity, attackLayers, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            PlayerManager hitPlayer = hit.GetComponentInParent<PlayerManager>();
            if (hitPlayer == attackedPlayer)
                return ApplyDamageToPlayer(hitPlayer);
        }
        return false;
    }

    private bool ApplyDamageToPlayer(PlayerManager hitPlayer)
    {
        if (hitPlayer == null || hitPlayer.isDead || hitPlayer.playerStatsManager == null) return false;

        if (hitPlayer.characterEffectsManager == null || WorldCharacterEffectsManager.instance == null ||
            WorldCharacterEffectsManager.instance.takeDamageEffect == null)
        {
            int damageToApply = Mathf.Max(1, Mathf.RoundToInt(attackDamage));
            hitPlayer.playerStatsManager.SetCurrentHealth(hitPlayer.playerStatsManager.currentHealth - damageToApply);
            return true;
        }

        TakeDamageEffect effect = Instantiate(WorldCharacterEffectsManager.instance.takeDamageEffect);
        effect.physicalDamage = attackDamage;
        effect.characterCausingDamage = this;
        hitPlayer.characterEffectsManager.ProcessInstantEffect(effect);
        Destroy(effect);
        return true;
    }

    private void FindWeapon()
    {
        Transform hand = FindChild(transform, "Finger_02_R");
        Transform sword = hand != null ? FindChild(hand, "MedievalSword") : FindChild(transform, "MedievalSword");
        if (sword == null)
        {
            Debug.LogWarning("Enemy melee hitbox could not find MedievalSword under Finger_02_R.", this);
            return;
        }

        weaponRenderer = sword.GetComponentInChildren<Renderer>(true);
        if (weaponRenderer == null)
        {
            Debug.LogWarning("Enemy MedievalSword has no Renderer to size its melee hitbox.", this);
            return;
        }

        weaponHitbox = sword.GetComponent<BoxCollider>();
        if (weaponHitbox == null)
            weaponHitbox = sword.gameObject.AddComponent<BoxCollider>();
        weaponHitbox.isTrigger = true;
        ConfigureWeaponHitbox(sword);
        weaponHitbox.enabled = false;
    }

    private void ConfigureWeaponHitbox(Transform sword)
    {
        Bounds localBounds;
        MeshFilter meshFilter = weaponRenderer.GetComponent<MeshFilter>();
        SkinnedMeshRenderer skinnedRenderer = weaponRenderer as SkinnedMeshRenderer;
        if (meshFilter != null && meshFilter.sharedMesh != null)
            localBounds = meshFilter.sharedMesh.bounds;
        else if (skinnedRenderer != null)
            localBounds = skinnedRenderer.localBounds;
        else
            localBounds = new Bounds(Vector3.zero, Vector3.one * 0.3f);

        Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 localCorner = localBounds.center + Vector3.Scale(localBounds.extents, new Vector3(
                (corner & 1) == 0 ? -1f : 1f,
                (corner & 2) == 0 ? -1f : 1f,
                (corner & 4) == 0 ? -1f : 1f));
            Vector3 pointInSwordSpace = sword.InverseTransformPoint(weaponRenderer.transform.TransformPoint(localCorner));
            min = Vector3.Min(min, pointInSwordSpace);
            max = Vector3.Max(max, pointInSwordSpace);
        }

        weaponHitbox.center = (min + max) * 0.5f;
        weaponHitbox.size = Vector3.Max(max - min, Vector3.one * 0.05f);
    }

    private void CreateSwingHitbox()
    {
        GameObject hitboxObject = new GameObject("Enemy Swing Hitbox");
        hitboxObject.layer = gameObject.layer;
        hitboxObject.transform.SetParent(transform, false);
        hitboxObject.transform.localPosition = swingHitboxCenter;
        hitboxObject.transform.localRotation = Quaternion.identity;
        hitboxObject.transform.localScale = Vector3.one;

        swingHitbox = hitboxObject.AddComponent<BoxCollider>();
        swingHitbox.isTrigger = true;
        swingHitbox.size = Vector3.Max(swingHitboxSize, Vector3.one * 0.1f);
        swingHitbox.enabled = false;
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }

    private float GetAttackAnimationDuration()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name.Contains("Attack_1"))
                    return clip.length / 1.5f;
        }
        return 0.9f;
    }

    public void Die(PlayerManager playerWhoDefeated = null)
    {
        if (isDead) return;

        isDead = true;
        target = null;
        if (weaponHitbox != null) weaponHitbox.enabled = false;
        if (swingHitbox != null) swingHitbox.enabled = false;
        if (playerWhoDefeated != null && enemyStatsManager != null)
            playerWhoDefeated.AwardEnemyExperience(enemyStatsManager);

        isPerformingAction = true;
        canMove = false;
        canRotate = false;
        if (characterController != null) characterController.enabled = false;
        if (animator != null)
        {
            if (combatLayerIndex >= 0) animator.SetLayerWeight(combatLayerIndex, 0f);
            if (fullBodyCombatLayerIndex >= 0) animator.SetLayerWeight(fullBodyCombatLayerIndex, 0f);
            if (actionOverrideLayerIndex >= 0 && animator.HasState(actionOverrideLayerIndex, Animator.StringToHash("Death_01")))
                animator.CrossFadeInFixedTime("Death_01", 0.12f, actionOverrideLayerIndex);
            else
                animator.CrossFadeInFixedTime("Death_01", 0.12f);
        }
        StartCoroutine(RemoveAfterDeath());
    }

    private IEnumerator RemoveAfterDeath()
    {
        yield return new WaitForSeconds(5f);
        Destroy(gameObject);
    }
}
