using System;
using UnityEngine;
using UnityEngine.Serialization;

public enum PlayerAttribute
{
    Endurance,
    Vitality,
    Strength
}

public enum ExperienceProgressionModel
{
    Linear,
    Exponential
}

public class PlayerStatsManager : CharacterStatsManager
{
    public const int MaxLevel = 20;
    public const int MaxAttributeValue = 40;

    [Header("Player Stats")]
    public int endurance = 1;
    [FormerlySerializedAs("vigor")]
    public int vitality = 1;
    public int strength = 1;

    [Header("Level and Experience")]
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(0)] private int currentExperience;
    [SerializeField] private ExperienceProgressionModel experienceProgressionModel = ExperienceProgressionModel.Linear;
    [SerializeField, Min(0)] private int availableAttributePoints;

    [field: SerializeField] public int currentHealth { get; private set; }
    public int maxHealth { get; private set; }    
    [field: SerializeField] public int currentStamina { get; private set; }
    public int maxStamina { get; private set; }
    
    public event Action<int, int> CurrentStaminaChanged;
    public event Action<int, int> CurrentHealthChanged;
    public event Action ProgressionChanged;

    public int Level => level;
    public bool IsAtMaxLevel => level >= MaxLevel;
    public int CurrentExperience => currentExperience;
    public int ExperienceToNextLevel => experienceProgressionModel switch
    {
        ExperienceProgressionModel.Exponential => Mathf.Max(1, Mathf.CeilToInt(200f * Mathf.Pow(1.17f, level - 1))),
        _ => Mathf.Max(1, 100 * level + 100)
    };
    public int AvailableAttributePoints => availableAttributePoints;
    public bool CanIncreaseAttribute(PlayerAttribute attribute) => attribute switch
    {
        PlayerAttribute.Endurance => endurance < MaxAttributeValue,
        PlayerAttribute.Vitality => vitality < MaxAttributeValue,
        PlayerAttribute.Strength => strength < MaxAttributeValue,
        _ => false
    };
    private float staminaChangeRemainder;
    private float healthChangeRemainder;
    private int lastHealthValue;

    private void OnValidate()
    {
        if (!Application.isPlaying || maxHealth <= 0 || currentHealth == lastHealthValue)
            return;

        int oldValue = lastHealthValue;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        lastHealthValue = currentHealth;

        CurrentHealthChanged?.Invoke(oldValue, currentHealth);
        CheckHP(oldValue, currentHealth);
        ResetStaminaRegenTimer(oldValue, currentHealth);
    }

    [ContextMenu("Set Health to 0")]
    private void SetHealthToZeroForTesting()
    {
        SetCurrentHealth(0);
    }

    public void InitializeStats()
    {
        endurance = Mathf.Clamp(endurance, 1, MaxAttributeValue);
        vitality = Mathf.Clamp(vitality, 1, MaxAttributeValue);
        strength = Mathf.Clamp(strength, 1, MaxAttributeValue);
        level = Mathf.Clamp(level, 1, MaxLevel);
        if (IsAtMaxLevel)
            currentExperience = 0;
        maxStamina = CalculateStaminaBasedOnEnduranceLevel(endurance);
        maxHealth = CalculateHealthBasedOnVitalityLevel(vitality);
        SetCurrentStamina(maxStamina);
        SetCurrentHealth(maxHealth);
        ProgressionChanged?.Invoke();
    }

    public void GainExperience(int amount)
    {
        if (amount <= 0 || IsAtMaxLevel) return;

        currentExperience += amount;
        while (level < MaxLevel && currentExperience >= ExperienceToNextLevel)
        {
            currentExperience -= ExperienceToNextLevel;
            level++;
            availableAttributePoints++;
        }

        if (IsAtMaxLevel)
            currentExperience = 0;

        ProgressionChanged?.Invoke();
    }

    public void SetExperienceProgressionModel(ExperienceProgressionModel model)
    {
        experienceProgressionModel = model;
        ProgressionChanged?.Invoke();
    }

    public bool SpendAttributePoint(PlayerAttribute attribute)
    {
        if (availableAttributePoints <= 0 || !CanIncreaseAttribute(attribute)) return false;

        switch (attribute)
        {
            case PlayerAttribute.Endurance:
                endurance++;
                break;
            case PlayerAttribute.Vitality:
                vitality++;
                break;
            case PlayerAttribute.Strength:
                strength++;
                break;
            default:
                return false;
        }

        availableAttributePoints--;
        int previousMaxStamina = maxStamina;
        int previousMaxHealth = maxHealth;
        maxStamina = CalculateStaminaBasedOnEnduranceLevel(endurance);
        maxHealth = CalculateHealthBasedOnVitalityLevel(vitality);
        SetCurrentStamina(currentStamina + maxStamina - previousMaxStamina);
        SetCurrentHealth(currentHealth + maxHealth - previousMaxHealth);
        ProgressionChanged?.Invoke();
        return true;
    }

    public float GetStrengthDamage(float baseDamage)
    {
        return baseDamage * (1f + Mathf.Max(0, strength - 1) * 0.1f);
    }

    public void CheckHP(int oldValue, int newValue)
    {
        if (character != null && newValue <= 0 && !character.isDead)
        {
            StartCoroutine(character.ProcessDeathEvent());
        }
    }

    public void SetCurrentStamina(int newValue)
    {
        newValue = Mathf.Clamp(newValue, 0, maxStamina);
        int oldValue = currentStamina;
        if (oldValue == newValue)
            return;

        currentStamina = newValue;
        if (currentStamina == 0)
            staminaChangeRemainder = 0f;

        CurrentStaminaChanged?.Invoke(oldValue, newValue);
        print(currentStamina);
        ResetStaminaRegenTimer(oldValue, newValue);
    }

    public void SetCurrentHealth(int newValue)
    {
        newValue = Mathf.Clamp(newValue, 0, maxHealth);
        int oldValue = currentHealth;
        if (oldValue == newValue)
            return;

        currentHealth = newValue;
        lastHealthValue = newValue;
        if (currentHealth == 0)
            healthChangeRemainder = 0f;

        CurrentHealthChanged?.Invoke(oldValue, newValue);
        CheckHP(oldValue, newValue);

        print(currentHealth);
        ResetStaminaRegenTimer(oldValue, newValue);
    }

    public void DrainStamina(float amount)
    {
        if (amount <= 0f || currentStamina <= 0)
            return;

        staminaChangeRemainder += amount;
        int wholeStaminaToDrain = Mathf.FloorToInt(staminaChangeRemainder);
        if (wholeStaminaToDrain <= 0)
            return;

        staminaChangeRemainder -= wholeStaminaToDrain;
        SetCurrentStamina(currentStamina - wholeStaminaToDrain);
    }
}
