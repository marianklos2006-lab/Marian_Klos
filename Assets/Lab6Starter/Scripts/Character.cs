using UnityEngine;

/// <summary>
/// Компонент характеристик персонажа. Отримує базові значення з CharacterData.asset.
/// Інші системи можуть викликати TakeDamage та Heal.
/// </summary>
public class Character : MonoBehaviour
{
    [SerializeField] private CharacterData characterData;

    private int maxHealth;
    private int currentHealth;

    public CharacterData Data => characterData;
    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public int AttackDamage => characterData != null ? characterData.attackDamage : 0;
    public int Defense => characterData != null ? characterData.defense : 0;

    private void Awake()
    {
        if (characterData == null)
        {
            Debug.LogWarning("Character: признач CharacterData в Inspector або через ProgressionManager.");
            maxHealth = 100;
            currentHealth = maxHealth;
            return;
        }

        maxHealth = characterData.maxHealth;
        currentHealth = maxHealth;
    }

    public void Configure(CharacterData data, int healthBonus, int savedHealth)
    {
        if (data != null)
            characterData = data;

        maxHealth = (characterData != null ? characterData.maxHealth : 100) + Mathf.Max(0, healthBonus);
        currentHealth = savedHealth > 0 ? Mathf.Min(savedHealth, maxHealth) : maxHealth;
    }

    public void TakeDamage(int damage)
    {
        int actualDamage = Mathf.Max(0, damage - Defense);
        currentHealth = Mathf.Max(0, currentHealth - actualDamage);
    }

    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.Max(0, amount));
    }
}
