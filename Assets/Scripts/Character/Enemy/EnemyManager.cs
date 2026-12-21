using System.Collections;
using UnityEngine;

public class EnemyManager : CharacterManager
{
    [HideInInspector] public EnemyStatsManager enemyStatsManager;
    private int combatLayerIndex = -1;
    private int fullBodyCombatLayerIndex = -1;
    private int actionOverrideLayerIndex = -1;

    protected override void Awake()
    {
        base.Awake();
        enemyStatsManager = GetComponent<EnemyStatsManager>();
        if (animator != null)
        {
            combatLayerIndex = animator.GetLayerIndex("Combat");
            fullBodyCombatLayerIndex = animator.GetLayerIndex("Combat Full Body");
            actionOverrideLayerIndex = animator.GetLayerIndex("Action Override");
        }
    }

    public void Die(PlayerManager playerWhoDefeated = null)
    {
        if (isDead) return;

        isDead = true;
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
