using UnityEngine;

public class PlayerUIHudManager : MonoBehaviour
{
    [SerializeField] public UI_StatBar healthBar;
    [SerializeField] public UI_StatBar staminaBar;
    private PlayerProgressionUI progressionUI;
    private EnemySpawnMenuUI enemySpawnMenuUI;
    private PauseMenuUI pauseMenuUI;
    public bool IsAnyMenuOpen =>
        (progressionUI != null && progressionUI.IsOpen) ||
        (enemySpawnMenuUI != null && enemySpawnMenuUI.IsOpen) ||
        (pauseMenuUI != null && pauseMenuUI.IsOpen);

    private void Awake()
    {
        progressionUI = GetComponent<PlayerProgressionUI>();
        if (progressionUI == null)
            progressionUI = gameObject.AddComponent<PlayerProgressionUI>();

        enemySpawnMenuUI = GetComponent<EnemySpawnMenuUI>();
        if (enemySpawnMenuUI == null)
            enemySpawnMenuUI = gameObject.AddComponent<EnemySpawnMenuUI>();

        pauseMenuUI = GetComponent<PauseMenuUI>();
        if (pauseMenuUI == null)
            pauseMenuUI = gameObject.AddComponent<PauseMenuUI>();
    }

    public void BindPlayerStats(PlayerStatsManager stats)
    {
        if (progressionUI != null)
            progressionUI.Bind(stats);
        if (enemySpawnMenuUI != null)
            enemySpawnMenuUI.SetAvailable(stats != null);
    }

    public void RefreshHUD()
    {
        healthBar.gameObject.SetActive(false);
        staminaBar.gameObject.SetActive(false);
        healthBar.gameObject.SetActive(true);
        staminaBar.gameObject.SetActive(true);
    }

    public void SetNewHealthValue(int oldValue, int newValue)
    {
        healthBar.SetStat(newValue);
    }

    public void SetMaxHealthValue(int maxHealth)
    {
        healthBar.SetMaxStat(maxHealth);
    }  

    public void SetNewStaminaValue(int oldValue, int newValue)
    {
        staminaBar.SetStat(newValue);
    }

    public void SetMaxStaminaValue(int maxStamina)
    {
        staminaBar.SetMaxStat(maxStamina);
    }


}
