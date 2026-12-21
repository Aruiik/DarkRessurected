using UnityEngine;

[CreateAssetMenu(menuName = "Character Effects/Instant Effects/Take Damage")]
public class TakeDamageEffect : InstantCharacterEffect
{
    [Header("Character Causing Damage")]
    public CharacterManager characterCausingDamage;

    [Header("Damage Amount")]
    public float physicalDamage = 0;

    [Header("Final Damage")]
    private int finalDamage = 0;

    [Header("Animation")]
    public bool playDamageAnimation = true;
    public bool manuallySelectDamageAnimation = false;
    public string damageAnimation;

    [Header("Poise")]
    public float poiseDamage = 0;
    public bool poiseIsBroken = false;

    [Header("Sound FX")]
    public bool WillPlayDamageSFX = true;
    public AudioClip damageSFX;

    [Header("Direction Damage Taken From")]
    public float angleHitFromn;
    public Vector3 contanctPoint;


    public override void ProcessEffect(CharacterManager character)
    {
        base.ProcessEffect(character);

        if (character.isDead)
            return;

        CalculateDamage(character);
    }

    private void CalculateDamage(CharacterManager character)
    {
        if(character is PlayerManager player)
        {
            if (characterCausingDamage != null)
            {
                
            }
            finalDamage = Mathf.RoundToInt(physicalDamage);

            if (finalDamage <= 0)
            {
                finalDamage = 1;
            }

            player.playerStatsManager.SetCurrentHealth(player.playerStatsManager.currentHealth - finalDamage);
        }
        else if (character is EnemyManager enemy)
        {
            finalDamage = Mathf.Max(1, Mathf.RoundToInt(physicalDamage));
            enemy.enemyStatsManager.TakeDamage(finalDamage, characterCausingDamage as PlayerManager);
        }

    }
}
