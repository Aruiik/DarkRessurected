using System;
using UnityEngine;
using System.Collections;

public enum ExperienceRewardModel
{
    FixedPerKill,
    RandomRangePerKill,
    EnemyHealthScaled
}

public class PlayerManager : CharacterManager 
{
    private static ExperienceProgressionModel sessionExperienceProgressionModel = ExperienceProgressionModel.Linear;

    public static ExperienceProgressionModel SessionExperienceProgressionModel => sessionExperienceProgressionModel;

    public static void SetSessionExperienceProgressionModel(ExperienceProgressionModel model)
    {
        sessionExperienceProgressionModel = model;
    }

    public static void ResetSessionExperienceProgressionModel()
    {
        sessionExperienceProgressionModel = ExperienceProgressionModel.Linear;
    }

    [Header("Debug menu")]
    [SerializeField] bool respawnCharacter = false;
    [SerializeField] private ExperienceRewardModel experienceRewardModel = ExperienceRewardModel.FixedPerKill;
    [SerializeField, Min(1)] private int fixedExperiencePerKill = 100;
    [SerializeField, Min(1)] private int randomExperienceMinimum = 75;
    [SerializeField, Min(1)] private int randomExperienceMaximum = 125;
    [SerializeField, Min(0f)] private float experiencePerEnemyHealth = 1f;
    
    [HideInInspector] public PlayerAnimatorManager playerAnimatorManager;
    [HideInInspector] public PlayerLocomotionManager playerLocomotionManager;
    [HideInInspector] public PlayerStatsManager playerStatsManager;
    [HideInInspector] public PlayerCombatManager playerCombatManager;
    private PlayerUIHudManager playerUIHudManager;

    protected override void Awake()
    {
        base.Awake();

        playerLocomotionManager = GetComponent<PlayerLocomotionManager>();
        playerAnimatorManager = GetComponent<PlayerAnimatorManager>();
        playerStatsManager = GetComponent<PlayerStatsManager>();
        playerCombatManager = GetComponent<PlayerCombatManager>();
        if (playerStatsManager != null)
            playerStatsManager.SetExperienceProgressionModel(sessionExperienceProgressionModel);
    }

    private void Start()
    {
        OnAsignCamera();
    }

    protected override void Update()
    {
        base.Update();
        // UPDATE DO ZAJMOWANIA SIĘ MOVEMENTEM
        playerLocomotionManager.HandleAllMovement();

        // UPDATE DO SPRAWDZANIA CZY MOŻNA REGENEROWAĆ STAMINĘ
        playerStatsManager.RegenerateStamina();

        DebugMenu();
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();

        PlayerCamera.Instance.HandleAllCameraActions();
    }

    public override IEnumerator ProcessDeathEvent(bool manuallySelectDeathAnimation = false)
    {
        if (character is PlayerManager player)
        {
            PlayerUIManager.Instance.playerUiPopUpManager.SendYouDiedPopUp();
        }

        yield return base.ProcessDeathEvent(manuallySelectDeathAnimation);
    }

    public void OnAsignCamera()
    {
        PlayerCamera.Instance.player = this;
        PlayerInputManager.Instance.player = this;
        playerUIHudManager = PlayerUIManager.Instance.playerUIHudManager;
        playerStatsManager.CurrentStaminaChanged -= playerUIHudManager.SetNewStaminaValue;
        playerStatsManager.CurrentStaminaChanged += playerUIHudManager.SetNewStaminaValue;
        playerStatsManager.CurrentHealthChanged -= playerUIHudManager.SetNewHealthValue;
        playerStatsManager.CurrentHealthChanged += playerUIHudManager.SetNewHealthValue;
        playerUIHudManager.BindPlayerStats(playerStatsManager);
        playerStatsManager.InitializeStats();
        playerUIHudManager.SetMaxStaminaValue(playerStatsManager.maxStamina);
        playerUIHudManager.SetMaxHealthValue(playerStatsManager.maxHealth);
    }

    public void AwardEnemyExperience(EnemyStatsManager defeatedEnemy)
    {
        if (defeatedEnemy == null || playerStatsManager == null) return;

        int reward;
        switch (experienceRewardModel)
        {
            case ExperienceRewardModel.RandomRangePerKill:
                int minimum = Mathf.Max(1, Mathf.Min(randomExperienceMinimum, randomExperienceMaximum));
                int maximum = Mathf.Max(minimum, Mathf.Max(randomExperienceMinimum, randomExperienceMaximum));
                reward = UnityEngine.Random.Range(minimum, maximum + 1);
                break;
            case ExperienceRewardModel.EnemyHealthScaled:
                reward = Mathf.Max(1, Mathf.RoundToInt(defeatedEnemy.MaxHealth * experiencePerEnemyHealth));
                break;
            default:
                reward = Mathf.Max(1, fixedExperiencePerKill);
                break;
        }

        playerStatsManager.GainExperience(reward);
    }
    

    private void OnDestroy()
    {
        if (playerUIHudManager != null)
            playerStatsManager.CurrentStaminaChanged -= playerUIHudManager.SetNewStaminaValue;
    }

    public override void ReviveCharacter()
    {
        base.ReviveCharacter();

        if (character is PlayerManager player)
        {
            player.playerStatsManager.SetCurrentHealth(player.playerStatsManager.maxHealth);
            player.playerStatsManager.SetCurrentStamina(player.playerStatsManager.maxStamina);

            playerAnimatorManager.PlayTargetActionAnimation("Empty", false);
        }
    }

    private void DebugMenu()
    {
        if (respawnCharacter)
        {
            respawnCharacter = false;
            ReviveCharacter();
        }
    }
    
}
