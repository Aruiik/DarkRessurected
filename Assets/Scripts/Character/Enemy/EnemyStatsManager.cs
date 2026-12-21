using System;
using UnityEngine;

public class EnemyStatsManager : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;

    private EnemyManager enemy;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public event Action<int, int> HealthChanged;

    private void Awake()
    {
        enemy = GetComponent<EnemyManager>();
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth <= 0 ? maxHealth : currentHealth, 0, maxHealth);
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
