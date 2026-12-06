using System;
using UnityEngine;

/// <summary>
/// Керує валютою, рівнями та постійними покращеннями персонажа.
/// Налаштування покращень надходять із ScriptableObject-ресурсів.
/// </summary>
public class ProgressionManager : MonoBehaviour
{
    [Header("Базові дані персонажа")]
    [SerializeField] private CharacterData characterData;
    [SerializeField] private Character character;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("ScriptableObject-покращення")]
    [SerializeField] private PassiveUpgradeData moveSpeedUpgrade;
    [SerializeField] private PassiveUpgradeData jumpForceUpgrade;
    [SerializeField] private PassiveUpgradeData maxHealthUpgrade;
    [SerializeField] private PassiveUpgradeData passiveIncomeUpgrade;

    [Header("Пасивний дохід")]
    [SerializeField, Min(0)] private float maxOfflineHours = 8f;

    private SaveManager saveManager;
    private float passiveIncomeTimer;

    public event Action OnProgressChanged;
    public SaveData Data { get; private set; }
    public int Coins => Data != null ? Data.coins : 0;
    public int PlayerLevel => Data != null ? Mathf.Max(1, Data.playerLevel) : 1;
    public int MaxHealth
    {
        get
        {
            if (characterData == null)
                return 100;
            float bonus = maxHealthUpgrade != null
                ? GetLevel(maxHealthUpgrade) * maxHealthUpgrade.valuePerLevel
                : 0f;
            return characterData.maxHealth + Mathf.RoundToInt(bonus);
        }
    }
    public int PassiveCoinsPerMinute => passiveIncomeUpgrade != null
        ? Mathf.RoundToInt(GetLevel(passiveIncomeUpgrade) * passiveIncomeUpgrade.valuePerLevel)
        : 0;

    public PassiveUpgradeData MoveSpeedUpgrade => moveSpeedUpgrade;
    public PassiveUpgradeData JumpForceUpgrade => jumpForceUpgrade;
    public PassiveUpgradeData MaxHealthUpgrade => maxHealthUpgrade;
    public PassiveUpgradeData PassiveIncomeUpgrade => passiveIncomeUpgrade;

    private void Awake()
    {
        saveManager = GetComponent<SaveManager>();
        if (saveManager == null)
            saveManager = gameObject.AddComponent<SaveManager>();

        Data = saveManager.Data;
        if (Data == null)
            Data = new SaveData();
        if (Data.upgrades == null)
            Data.upgrades = new System.Collections.Generic.List<UpgradeLevelEntry>();

        if (playerMovement == null)
            playerMovement = FindObjectOfType<PlayerMovement>();
        if (character == null && playerMovement != null)
            character = playerMovement.GetComponent<Character>();
    }

    private void Start()
    {
        RestorePlayerPosition();
        ApplyCharacterStats();
        GrantOfflineIncome();
        UpdatePlayerLevel();
        SaveNow();
        NotifyChanged();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || PassiveCoinsPerMinute <= 0)
            return;

        passiveIncomeTimer += Time.deltaTime;
        if (passiveIncomeTimer >= 60f)
        {
            int elapsedMinutes = Mathf.FloorToInt(passiveIncomeTimer / 60f);
            passiveIncomeTimer -= elapsedMinutes * 60f;
            AddCoins(PassiveCoinsPerMinute * elapsedMinutes, false);
            SaveNow();
        }
    }

    public int GetLevel(PassiveUpgradeData upgrade)
    {
        if (upgrade == null || Data == null || Data.upgrades == null)
            return 0;

        for (int i = 0; i < Data.upgrades.Count; i++)
        {
            if (Data.upgrades[i] != null && Data.upgrades[i].upgradeId == upgrade.upgradeId)
                return Data.upgrades[i].level;
        }
        return 0;
    }

    public int GetNextUpgradeCost(PassiveUpgradeData upgrade)
    {
        return upgrade == null ? 0 : upgrade.GetCost(GetLevel(upgrade));
    }

    public bool CanPurchase(PassiveUpgradeData upgrade)
    {
        if (upgrade == null)
            return false;
        int level = GetLevel(upgrade);
        return level < upgrade.maxLevel && Coins >= GetNextUpgradeCost(upgrade);
    }

    public bool TryPurchase(PassiveUpgradeData upgrade)
    {
        if (!CanPurchase(upgrade))
            return false;

        int currentLevel = GetLevel(upgrade);
        int cost = GetNextUpgradeCost(upgrade);
        Data.coins -= cost;

        UpgradeLevelEntry entry = FindOrCreateEntry(upgrade.upgradeId);
        entry.level = currentLevel + 1;

        UpdatePlayerLevel();
        ApplyCharacterStats();
        SaveNow();
        NotifyChanged();
        return true;
    }

    private UpgradeLevelEntry FindOrCreateEntry(string id)
    {
        for (int i = 0; i < Data.upgrades.Count; i++)
        {
            if (Data.upgrades[i] != null && Data.upgrades[i].upgradeId == id)
                return Data.upgrades[i];
        }

        UpgradeLevelEntry newEntry = new UpgradeLevelEntry { upgradeId = id, level = 0 };
        Data.upgrades.Add(newEntry);
        return newEntry;
    }

    public void AddCoins(int amount, bool countAsCollected = true)
    {
        if (amount <= 0)
            return;

        Data.coins += amount;
        if (countAsCollected)
            Data.totalCoinsCollected += amount;

        SaveNow();
        NotifyChanged();
    }

    private void GrantOfflineIncome()
    {
        if (Data.lastSaveUtcTicks <= 0 || PassiveCoinsPerMinute <= 0)
            return;

        long elapsedTicks = Math.Max(0L, DateTime.UtcNow.Ticks - Data.lastSaveUtcTicks);
        double elapsedSeconds = TimeSpan.FromTicks(elapsedTicks).TotalSeconds;
        elapsedSeconds = Math.Min(elapsedSeconds, maxOfflineHours * 3600f);
        int earned = Mathf.FloorToInt(PassiveCoinsPerMinute * (float)(elapsedSeconds / 60.0));

        if (earned > 0)
        {
            Data.coins += earned;
            Debug.Log("Пасивний дохід за час поза грою: " + earned + " монет.");
        }
    }

    private void RestorePlayerPosition()
    {
        if (playerMovement == null || !Data.hasSavedPosition)
            return;

        playerMovement.transform.position = new Vector3(Data.playerX, Data.playerY, 0f);
    }

    private void ApplyCharacterStats()
    {
        if (characterData == null)
        {
            Debug.LogWarning("ProgressionManager: не призначено CharacterData.");
            return;
        }

        if (playerMovement != null)
        {
            float speed = characterData.movementSpeed;
            float jump = characterData.jumpForce;

            if (moveSpeedUpgrade != null)
                speed += GetLevel(moveSpeedUpgrade) * moveSpeedUpgrade.valuePerLevel;
            if (jumpForceUpgrade != null)
                jump += GetLevel(jumpForceUpgrade) * jumpForceUpgrade.valuePerLevel;

            playerMovement.SetMovementStats(speed, jump);
        }

        int healthBonus = maxHealthUpgrade != null
            ? Mathf.RoundToInt(GetLevel(maxHealthUpgrade) * maxHealthUpgrade.valuePerLevel)
            : 0;
        if (character != null)
        {
            character.Configure(characterData, healthBonus, Mathf.RoundToInt(Data.currentHealth));
            Data.currentHealth = character.CurrentHealth;
        }
        else if (Data.currentHealth <= 0f)
        {
            Data.currentHealth = MaxHealth;
        }
        else
        {
            Data.currentHealth = Mathf.Min(Data.currentHealth, MaxHealth);
        }
    }

    private void UpdatePlayerLevel()
    {
        int totalUpgradeLevels = 0;
        for (int i = 0; i < Data.upgrades.Count; i++)
        {
            if (Data.upgrades[i] != null)
                totalUpgradeLevels += Mathf.Max(0, Data.upgrades[i].level);
        }
        Data.playerLevel = 1 + totalUpgradeLevels;
    }

    public void SaveNow()
    {
        if (Data == null)
            return;

        if (playerMovement != null)
        {
            Vector3 position = playerMovement.transform.position;
            Data.playerX = position.x;
            Data.playerY = position.y;
            Data.hasSavedPosition = true;
        }
        if (character != null)
            Data.currentHealth = character.CurrentHealth;

        if (saveManager != null)
            saveManager.Save(Data);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveNow();
    }

    private void OnApplicationQuit()
    {
        SaveNow();
    }

    private void NotifyChanged()
    {
        OnProgressChanged?.Invoke();
    }
}
