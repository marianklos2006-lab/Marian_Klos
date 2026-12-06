using UnityEngine;

public enum PassiveUpgradeType
{
    MoveSpeed,
    JumpForce,
    MaxHealth,
    PassiveIncome
}

/// <summary>
/// Конфігурація одного постійного покращення. Створюється як ScriptableObject.
/// </summary>
[CreateAssetMenu(fileName = "NewPassiveUpgrade", menuName = "Game Data/Passive Upgrade")]
public class PassiveUpgradeData : ScriptableObject
{
    public string upgradeId = "upgrade_id";
    public string displayName = "Покращення";
    [TextArea(2, 4)] public string description;
    public PassiveUpgradeType upgradeType;
    [Min(1)] public int baseCost = 10;
    [Min(1f)] public float costMultiplier = 1.5f;
    [Min(1)] public int maxLevel = 5;
    [Min(0.1f)] public float valuePerLevel = 1f;

    public int GetCost(int currentLevel)
    {
        return Mathf.Max(1, Mathf.CeilToInt(baseCost * Mathf.Pow(costMultiplier, currentLevel)));
    }
}
