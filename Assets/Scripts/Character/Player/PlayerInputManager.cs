using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System;
using UnityEngine.InputSystem;

public class PlayerInputManager : MonoBehaviour
{
    public static PlayerInputManager Instance;
    public PlayerManager player;
    PlayerControls playerControls;
    InputAction attackAction;

    [Header("Movement Input")]
    [SerializeField] Vector2 movementInput;
    public float verticalInput;
    public float horizontalInput;
    public float moveAmount;

    [Header("Camera Input")]
    [SerializeField] Vector2 cameraInput;    
    public float cameraVerticalInput;
    public float cameraHorizontalInput;

    [Header("Player Action Input")]
    [SerializeField] bool dodgeInput = false;
    [SerializeField] bool sprintInput = false;
    [SerializeField] bool jumpInput = false;
    public bool SprintInput => sprintInput;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);

        SceneManager.activeSceneChanged += OnSceneChange;

        Instance.enabled = false;
    }

    private void OnSceneChange(Scene oldScene, Scene newScene)
    {
        if (newScene.buildIndex == WorldSaveGameManager.Instance.GetWorldSceneIndex())
        {
            Instance.enabled = true;
        }
        else
        {
            Instance.enabled = false;
        }
    }
    
    private void OnEnable()
    {
        if (playerControls == null)
        {
            playerControls = new PlayerControls();
            // LPM: niezależna akcja, dzięki czemu nie trzeba regenerować wrappera Input System.
            attackAction = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            attackAction.performed += _ => attackInput = true;

            playerControls.PlayerMovement.Movement.performed += i => movementInput = i.ReadValue<Vector2>();
            playerControls.PlayerCamera.Movement.performed += i => cameraInput = i.ReadValue<Vector2>();
            playerControls.PlayerActions.Dodge.performed += i => dodgeInput = true;
            playerControls.PlayerActions.Jump.performed += i => jumpInput = true;

            // JAK TRZYMA SIĘ PRZYCISK TO BOOL SIĘ AKTYWUJE A JAK PUSZCZA SIĘ PRZYCISK TO BOOL SIĘ ZMIENIA NA FALSE
            playerControls.PlayerActions.Sprint.performed += i => sprintInput = true;
            playerControls.PlayerActions.Sprint.canceled += i => sprintInput = false;
        }

        playerControls.Enable();
        attackAction?.Enable();
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneChange;
        attackAction?.Dispose();
    }


    private void Update()
    {
        HandleAllInputs();
    }

    private void HandleAllInputs()
    {
        if (PlayerUIManager.Instance != null && PlayerUIManager.Instance.playerUIHudManager != null &&
            PlayerUIManager.Instance.playerUIHudManager.IsAnyMenuOpen)
        {
            movementInput = Vector2.zero;
            cameraInput = Vector2.zero;
            sprintInput = false;
            dodgeInput = false;
            jumpInput = false;
            attackInput = false;
            HandleCameraMovementInput();
            HandlePlayerMovementInput();
            return;
        }

        HandleCameraMovementInput();
        HandlePlayerMovementInput();
        HandleDodgeInput();
        HandleJumpInput();
        HandleAttackInput();
    }

    // MOVEMEMNT
    private void HandlePlayerMovementInput()
    {
        verticalInput = movementInput.y;
        horizontalInput = movementInput.x;

        moveAmount = Mathf.Clamp01(Mathf.Abs(verticalInput) + Mathf.Abs(horizontalInput));

        if (moveAmount <= 0.5 && moveAmount > 0)
        {
            moveAmount = 0.5f;
        }
        else if(moveAmount > 0.5 && moveAmount <= 1)
        {
            moveAmount = 1f;
        }

        if (player == null)
            return;

        // PODAJEMY 0 DO FUNKCJI BO POSTAĆ NIE JEST ZABLOKOWANA NA WIDOKU NA PRZECIWNIKU
        bool isSprinting = SprintInput
            && moveAmount >= 0.5f
            && !player.isPerformingAction
            && player.playerStatsManager.currentStamina > 0;
        player.playerAnimatorManager.UpdateAnimatorVaMovementParameters(0, moveAmount, isSprinting);
    }

    private void HandleCameraMovementInput()
    {
        cameraVerticalInput = cameraInput.y;
        cameraHorizontalInput = cameraInput.x;
    }

    // ACTIONS
    private void HandleDodgeInput()
    {
        if (dodgeInput)
        {
            dodgeInput = false;
            // FUNKCJA 
            player.playerLocomotionManager.AttemptToPerformDodge();
        }
    }

    private void HandleJumpInput()
    {
        if (jumpInput)
        {
            jumpInput = false;

            // JEŚLI MAMY OTWARTE OKIENKO UI TO NIE RÓB NIC

            //SKOK
            player.playerLocomotionManager.AttemptToPerformJump();
        }
        
    }

    private bool attackInput;
    private void HandleAttackInput()
    {
        if (!attackInput) return;
        attackInput = false;
        if (player != null && player.playerCombatManager != null)
            player.playerCombatManager.AttemptLightAttack();
    }

}
