using System;
using UnityEngine;

public class EnemyStatsManager : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;
    [SerializeField, Range(0f, 1f)] private float healthIncreasePerPlayerLevel = 0.1f;

    private EnemyManager enemy;
    private int baseMaxHealth;
    private bool scaledForPlayerLevel;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public event Action<int, int> HealthChanged;

    private void Awake()
    {
        enemy = GetComponent<EnemyManager>();
        maxHealth = Mathf.Max(1, maxHealth);
        baseMaxHealth = maxHealth;
        currentHealth = Mathf.Clamp(currentHealth <= 0 ? maxHealth : currentHealth, 0, maxHealth);
    }

    private void Start()
    {
        ApplyPlayerLevelScaling();
    }

    public void ApplyPlayerLevelScaling()
    {
        if (scaledForPlayerLevel)
            return;

        PlayerManager player = FindFirstObjectByType<PlayerManager>();
        if (player == null || player.playerStatsManager == null)
            return;

        int levelsAboveFirst = Mathf.Max(0, player.playerStatsManager.Level - 1);
        float healthMultiplier = 1f + levelsAboveFirst * healthIncreasePerPlayerLevel;
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(baseMaxHealth * healthMultiplier));
        currentHealth = maxHealth;
        scaledForPlayerLevel = true;
    }

    public void TakeDamage(float damage, PlayerManager playerWhoDefeated = null)
    {
        if (enemy == null || enemy.isDead || damage <= 0f) return;

        int oldHealth = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, Mathf.RoundToInt(damage)));
        if (oldHealth == currentHealth) return;

        HealthChanged?.Invoke(oldHealth, currentHealth);
        if (currentHealth == 0)
            enemy.Die(playerWhoDefeated);
    }
}
