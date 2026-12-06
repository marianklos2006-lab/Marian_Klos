using UnityEngine;

/// <summary>
/// Базові характеристики персонажа. Дані зберігаються в окремому .asset-файлі
/// та можуть використовуватися різними об'єктами без дублювання налаштувань.
/// </summary>
[CreateAssetMenu(fileName = "NewCharacter", menuName = "Game Data/Character")]
public class CharacterData : ScriptableObject
{
    public string characterName = "Мандрівник";
    [Min(1)] public int maxHealth = 100;
    [Min(0.1f)] public float movementSpeed = 6.5f;
    [Min(0.1f)] public float jumpForce = 12f;
    [Min(0)] public int attackDamage = 10;
    [Min(0)] public int defense = 5;
}
