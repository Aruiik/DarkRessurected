# Diagram klas systemu progresji postaci

Diagram przedstawia wyłącznie system progresji postaci: przyznawanie doświadczenia, awans poziomu, wydawanie punktów atrybutów, przeliczanie zasobów oraz prezentację danych w menu postaci.

```mermaid
classDiagram
    direction TB

    class PlayerManager {
        -experienceRewardModel: ExperienceRewardModel
        -fixedExperiencePerKill: int
        -randomExperienceMinimum: int
        -randomExperienceMaximum: int
        -experiencePerEnemyHealth: float
        +AwardEnemyExperience(defeatedEnemy)
        +SetSessionExperienceProgressionModel(model)$
        +ResetSessionExperienceProgressionModel()$
    }

    class PlayerStatsManager {
        +endurance: int
        +vitality: int
        +strength: int
        -level: int
        -currentExperience: int
        -experienceProgressionModel: ExperienceProgressionModel
        -availableAttributePoints: int
        +Level: int
        +CurrentExperience: int
        +ExperienceToNextLevel: int
        +AvailableAttributePoints: int
        +GainExperience(amount)
        +SetExperienceProgressionModel(model)
        +SpendAttributePoint(attribute) bool
        +GetStrengthDamage(baseDamage) float
        +InitializeStats()
        +SetCurrentHealth(value)
        +SetCurrentStamina(value)
    }

    class CharacterStatsManager {
        <<base>>
        +CalculateStaminaBasedOnEnduranceLevel(endurance) int
        +CalculateHealthBasedOnVitalityLevel(vitality) int
        +RegenerateStamina()
    }

    class PlayerProgressionUI {
        -stats: PlayerStatsManager
        +Bind(playerStats)
        +CloseMenu()
        -Refresh()
        -ToggleMenu()
    }

    class ExperienceProgressionModel {
        <<enumeration>>
        Linear
        Exponential
    }

    class ExperienceRewardModel {
        <<enumeration>>
        FixedPerKill
        RandomRangePerKill
        EnemyHealthScaled
    }

    class PlayerAttribute {
        <<enumeration>>
        Endurance
        Vitality
        Strength
    }

    CharacterStatsManager <|-- PlayerStatsManager
    PlayerManager --> PlayerStatsManager : przekazuje zdobyte XP
    PlayerManager ..> ExperienceRewardModel : wybiera ilość XP za pokonanie
    PlayerStatsManager ..> ExperienceProgressionModel : oblicza próg następnego poziomu
    PlayerStatsManager ..> PlayerAttribute : wydaje punkt atrybutu
    PlayerProgressionUI --> PlayerStatsManager : wyświetla dane i wydaje punkty
```

## Reguły progresji

- `PlayerManager` oblicza nagrodę XP na podstawie wybranego modelu: stałej wartości, losowego zakresu albo maksymalnego HP przeciwnika.
- `PlayerStatsManager` przechowuje poziom, bieżące XP, atrybuty i liczbę dostępnych punktów. Po przekroczeniu progu XP zwiększa poziom i dodaje jeden punkt atrybutu.
- Liniowy próg XP wynosi `100 × poziom + 100`. Wykładniczy próg wynosi `200 × 1.17^(poziom − 1)`.
- Endurance zwiększa maksymalną staminę, Vitality zwiększa maksymalne HP, a Strength skaluje obrażenia gracza.
- `PlayerProgressionUI` pokazuje poziom, XP, zasoby, atrybuty i dostępne punkty. Przyciski atrybutów wywołują `SpendAttributePoint`.
