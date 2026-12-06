using System;
using System.IO;
using UnityEngine;

/// <summary>Завантажує та зберігає прогрес у JSON у persistentDataPath.</summary>
[DefaultExecutionOrder(-1000)]
public class SaveManager : MonoBehaviour
{
    private const string SaveFileName = "pixel_adventure_save.json";

    public SaveData Data { get; private set; }
    public string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    private void Awake()
    {
        Load();
    }

    public void Load()
    {
        if (!File.Exists(SavePath))
        {
            Data = new SaveData();
            return;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            Data = JsonUtility.FromJson<SaveData>(json);
            if (Data == null)
                Data = new SaveData();
            if (Data.upgrades == null)
                Data.upgrades = new System.Collections.Generic.List<UpgradeLevelEntry>();
        }
        catch (Exception exception)
        {
            Debug.LogError("Не вдалося прочитати файл збереження: " + exception.Message);
            Data = new SaveData();
        }
    }

    public void Save(SaveData data)
    {
        if (data == null)
            return;

        Data = data;
        Data.lastSaveUtcTicks = DateTime.UtcNow.Ticks;

        try
        {
            string json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(SavePath, json);
            Debug.Log("Гру збережено: " + SavePath);
        }
        catch (Exception exception)
        {
            Debug.LogError("Не вдалося зберегти гру: " + exception.Message);
        }
    }

    public void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (Exception exception)
        {
            Debug.LogError("Не вдалося видалити збереження: " + exception.Message);
        }
        Data = new SaveData();
    }
}
