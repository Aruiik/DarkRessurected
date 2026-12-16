using System;
using UnityEngine;
using System.Collections;

public class PlayerManager : CharacterManager 
{
    [Header("Debug menu")]
    [SerializeField] bool respawnCharacter = false;
    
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
        playerStatsManager.InitializeStats();
        playerUIHudManager.SetMaxStaminaValue(playerStatsManager.maxStamina);
        playerUIHudManager.SetMaxHealthValue(playerStatsManager.maxHealth);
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
