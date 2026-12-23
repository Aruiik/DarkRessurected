using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerCombatManager : MonoBehaviour
{
    [Header("Light attack")]
    [SerializeField] private float damage = 15f;
    [SerializeField] private float staminaCost = 8f;
    [SerializeField] private float windup = 0.45f;
    [SerializeField] private float activeTime = 0.18f;
    [SerializeField] private float hitRadius = 0.8f;
    [SerializeField] private float hitDistance = 1.15f;
    [SerializeField, Min(0.01f)] private float weaponHitRadius = 0.12f;
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private float comboInputWindow = 0.45f;
    [SerializeField] private float attackAnimationSpeed = 1.5f;
    [SerializeField, Range(1, 3)] private int maxComboAttacks = 3;

    private PlayerManager player;
    private Transform weaponTransform;
    private Renderer weaponRenderer;
    private int weaponIdleLayerIndex = -1;
    private int fullBodyAttackLayerIndex = -1;
    private int comboIndex;
    private bool comboQueued;
    private bool comboRunning;
    private float comboWindowEndsAt;
    private static readonly int ComboIndexParameter = Animator.StringToHash("ComboIndex");

    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        FindWeapon();
        ResolveCombatLayer();
    }

    private void FindWeapon()
    {
        Transform hand = FindChild(player != null ? player.transform : transform, "Finger_02_R");
        weaponTransform = hand != null ? FindChild(hand, "MedievalSword") : null;
        if (weaponTransform == null)
            weaponTransform = FindChild(player != null ? player.transform : transform, "MedievalSword");
        if (weaponTransform == null) return;

        int characterLayer = player != null ? player.gameObject.layer : LayerMask.NameToLayer("Character");
        if (characterLayer >= 0)
            SetLayerRecursively(weaponTransform, characterLayer);

        weaponRenderer = weaponTransform.GetComponentInChildren<Renderer>(true);
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            SetLayerRecursively(child, layer);
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }

    private bool TryGetWeaponCapsule(out Vector3 start, out Vector3 end)
    {
        start = end = Vector3.zero;
        if (weaponRenderer == null)
            FindWeapon();
        if (weaponRenderer == null) return false;

        Bounds worldBounds = weaponRenderer.bounds;
        Vector3 size = worldBounds.size;
        int longAxis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
        Vector3 axis = longAxis == 0 ? Vector3.right : longAxis == 1 ? Vector3.up : Vector3.forward;
        float halfLength = Mathf.Max(0.05f, size[longAxis] * 0.48f);
        start = worldBounds.center - axis * halfLength;
        end = worldBounds.center + axis * halfLength;
        return true;
    }

    private void ResolveCombatLayer()
    {
        if (player == null || player.animator == null)
            return;

        if (weaponIdleLayerIndex < 0)
            weaponIdleLayerIndex = player.animator.GetLayerIndex("Combat");
        if (fullBodyAttackLayerIndex < 0)
            fullBodyAttackLayerIndex = player.animator.GetLayerIndex("Combat Full Body");
    }

    private void Update()
    {
        ResolveCombatLayer();
        if (weaponIdleLayerIndex < 0 || fullBodyAttackLayerIndex < 0 || player == null || player.animator == null)
            return;

        bool isMoving = PlayerInputManager.Instance != null && PlayerInputManager.Instance.moveAmount > 0.01f;
        bool canShowArmedIdle = !isMoving && !player.isPerformingAction && !player.isJumping;
        player.animator.SetLayerWeight(weaponIdleLayerIndex, canShowArmedIdle ? 1f : 0f);
        player.animator.SetLayerWeight(fullBodyAttackLayerIndex, comboRunning ? 1f : 0f);
    }

    public void AttemptLightAttack()
    {
        ResolveCombatLayer();
        if (player == null || player.isDead || player.isJumping ||
            weaponIdleLayerIndex < 0 || fullBodyAttackLayerIndex < 0) return;

        if (comboRunning)
        {
            bool insideComboWindow = Time.time >= comboWindowEndsAt - comboInputWindow &&
                                     Time.time <= comboWindowEndsAt;
            if (comboIndex < maxComboAttacks && !comboQueued && insideComboWindow &&
                player.playerStatsManager.currentStamina >= staminaCost)
            {
                player.playerStatsManager.DrainStamina(staminaCost);
                comboQueued = true;
            }
            return;
        }

        if (player.isPerformingAction || player.playerStatsManager.currentStamina < staminaCost) return;

        player.playerStatsManager.DrainStamina(staminaCost);
        comboRunning = true;
        comboIndex = 1;
        comboQueued = false;
        player.isPerformingAction = true;
        player.canRotate = true;
        player.canMove = false;
        player.applyRootMotion = true;
        player.animator.SetLayerWeight(weaponIdleLayerIndex, 0f);
        player.animator.SetLayerWeight(fullBodyAttackLayerIndex, 1f);
        StartCoroutine(PerformCombo());
    }

    private IEnumerator PerformCombo()
    {
        while (true)
        {
            comboQueued = false;
            float animationDuration = GetAttackAnimationDuration(comboIndex);
            comboWindowEndsAt = Time.time + animationDuration;
            player.animator.SetInteger(ComboIndexParameter, comboIndex);
            player.animator.CrossFadeInFixedTime($"Combat Full Body.Attack_0{comboIndex}", 0.16f, fullBodyAttackLayerIndex);

            yield return new WaitForSeconds(windup);
            float elapsed = 0f;
            var damaged = new HashSet<CharacterManager>();
            bool hasPreviousWeaponPose = TryGetWeaponCapsule(out Vector3 previousStart, out Vector3 previousEnd);
            while (elapsed < activeTime)
            {
                if (TryGetWeaponCapsule(out Vector3 weaponStart, out Vector3 weaponEnd))
                {
                    int hitCountBeforeWeaponScan = damaged.Count;
                    ProcessWeaponOverlap(weaponStart, weaponEnd, damaged);
                    ProcessWeaponBoundsOverlap(damaged);
                    if (hasPreviousWeaponPose)
                    {
                        ProcessWeaponOverlap(previousStart, weaponStart, damaged);
                        ProcessWeaponOverlap(previousEnd, weaponEnd, damaged);
                    }
                    previousStart = weaponStart;
                    previousEnd = weaponEnd;
                    hasPreviousWeaponPose = true;

                    if (damaged.Count == hitCountBeforeWeaponScan)
                        ProcessForwardSafetyOverlap(damaged);
                }
                else
                {
                    ProcessForwardSafetyOverlap(damaged);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(Mathf.Max(0f, animationDuration - windup - activeTime));

            if (!comboQueued || comboIndex >= maxComboAttacks)
                break;

            comboIndex++;
        }

        player.animator.SetInteger(ComboIndexParameter, 0);
        player.animator.SetLayerWeight(fullBodyAttackLayerIndex, 0f);
        player.applyRootMotion = false;
        comboRunning = false;
        comboQueued = false;
        player.isPerformingAction = false;
        player.canRotate = true;
        player.canMove = true;
    }

    private void ProcessWeaponOverlap(Vector3 start, Vector3 end, HashSet<CharacterManager> damaged)
    {
        foreach (Collider hit in Physics.OverlapCapsule(start, end, weaponHitRadius, hitLayers, QueryTriggerInteraction.Ignore))
            TryDamageTarget(hit, damaged);
    }

    private void ProcessWeaponBoundsOverlap(HashSet<CharacterManager> damaged)
    {
        if (weaponRenderer == null) return;
        Bounds bounds = weaponRenderer.bounds;
        Vector3 halfExtents = bounds.extents + Vector3.one * weaponHitRadius;
        foreach (Collider hit in Physics.OverlapBox(bounds.center, halfExtents, Quaternion.identity, hitLayers, QueryTriggerInteraction.Ignore))
            TryDamageTarget(hit, damaged);
    }

    private void ProcessForwardSafetyOverlap(HashSet<CharacterManager> damaged)
    {
        Vector3 center = transform.position + Vector3.up + transform.forward * hitDistance;
        foreach (Collider hit in Physics.OverlapSphere(center, hitRadius, hitLayers, QueryTriggerInteraction.Ignore))
            TryDamageTarget(hit, damaged);
    }

    private void TryDamageTarget(Collider hit, HashSet<CharacterManager> damaged)
    {
        CharacterManager target = hit.GetComponentInParent<CharacterManager>();
        if (target == null || target == player || target.isDead || !damaged.Add(target)) return;

        TakeDamageEffect effect = Instantiate(WorldCharacterEffectsManager.instance.takeDamageEffect);
        effect.physicalDamage = player.playerStatsManager.GetStrengthDamage(damage);
        effect.characterCausingDamage = player;
        target.characterEffectsManager.ProcessInstantEffect(effect);
        Destroy(effect);
    }

    private float GetAttackAnimationDuration(int index)
    {
        string expectedClipName = $"OneHand_Up_Attack_{index}";
        foreach (AnimationClip clip in player.animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == expectedClipName)
                return clip.length / Mathf.Max(0.01f, attackAnimationSpeed);
        }

        return windup + activeTime;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        if (weaponRenderer == null)
            FindWeapon();
        if (TryGetWeaponCapsule(out Vector3 start, out Vector3 end))
        {
            Gizmos.DrawLine(start, end);
            Gizmos.DrawWireSphere(start, weaponHitRadius);
            Gizmos.DrawWireSphere(end, weaponHitRadius);
            return;
        }

        Gizmos.DrawWireSphere(transform.position + Vector3.up + transform.forward * hitDistance, hitRadius);
    }
}
