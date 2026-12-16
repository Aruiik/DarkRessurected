using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;

public class CharacterManager : MonoBehaviour
{

    public CharacterController characterController;
    public CharacterManager character;
    [HideInInspector] public Animator animator;
    [HideInInspector] public CharacterEffectsManager characterEffectsManager;
    [HideInInspector] public CharacterAnimatorManager characterAnimatorManager;

    [Header("Flags")]
    public bool isPerformingAction = false;
    public bool isGrounded = true;
    public bool isJumping = false;
    public bool applyRootMotion = false;
    public bool canRotate = true;
    public bool canMove = true;

    [Header("Status")]
    public bool isDead = false;
    internal object playerStatsManager;

    protected virtual void Awake()
    {
        DontDestroyOnLoad(gameObject);

        characterController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        characterEffectsManager = GetComponent<CharacterEffectsManager>();
        character = GetComponent<CharacterManager>();
        characterAnimatorManager = GetComponent<CharacterAnimatorManager>();

    }

    protected virtual void Update()
    {
         animator.SetBool("isGrounded", isGrounded);
    }

    protected virtual void LateUpdate()
    {
        
    }

    public virtual IEnumerator ProcessDeathEvent(bool manuallySelectDeathAnimation = false)
    {
        if (character is PlayerManager player)
        {
            player.playerStatsManager.SetCurrentHealth(0);
            player.playerStatsManager.SetCurrentStamina(0);
            isDead = true;

            // JAK SIĘ ZŁOŻYMY W POWIETRZU TO JAKAŚ ANIMACJA DO ŚMIERCI W POWIETRZU

            if (!manuallySelectDeathAnimation)
            {
                characterAnimatorManager.PlayTargetActionAnimation("Death_01", true);
            }            
        }

        yield return new WaitForSeconds(5f);

        // TU OBSŁUGIWANIE DOSTAWANIA EXP PRZEZ GRACZA GDYBY UBILI JAKIEGOŚ PRZECIWNIKA
        // I POTEM WYŁĄCZENIE MODELU POSTACI I PRZEŁĄCZENIE NA EKRAN ŚMIERCI
    }

    public virtual void ReviveCharacter()
    {
        
    }
}
