using System;
using System.Collections.Generic;

[Serializable]
public class UpgradeLevelEntry
{
    public string upgradeId;
    public int level;
}

/// <summary>Серіалізовані дані прогресу. JsonUtility підтримує звичайні поля та List.</summary>
[Serializable]
public class SaveData
{
    public int coins;
    public int totalCoinsCollected;
    public int playerLevel = 1;
    public float playerX;
    public float playerY;
    public bool hasSavedPosition;
    public float currentHealth;
    public long lastSaveUtcTicks;
    public List<UpgradeLevelEntry> upgrades = new List<UpgradeLevelEntry>();
}
