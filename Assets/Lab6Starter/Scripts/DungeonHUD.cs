using UnityEngine;
using UnityEngine.UI;

/// <summary>Невеликий інформаційний підпис для процедурного рівня.</summary>
public class DungeonHUD : MonoBehaviour
{
    [SerializeField] private Text statusText;
    [SerializeField] private ProceduralDungeonGenerator dungeon;
    [SerializeField] private int enemyCount = 7;

    private void Start()
    {
        Refresh();
    }

    public void Configure(Text label, ProceduralDungeonGenerator generator, int enemies)
    {
        statusText = label;
        dungeon = generator;
        enemyCount = enemies;
    }

    private void Refresh()
    {
        if (statusText != null && dungeon != null)
            statusText.text = $"ПІДЗЕМЕЛЛЯ  •  ВОРОГИ: {enemyCount}  •  SEED: {dungeon.Seed}";
    }
}
