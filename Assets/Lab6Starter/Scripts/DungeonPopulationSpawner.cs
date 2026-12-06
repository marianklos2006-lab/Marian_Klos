using System.Collections.Generic;
using UnityEngine;

/// <summary>Розміщує монети та противників на згенерованих прохідних клітинах.</summary>
[DefaultExecutionOrder(100)]
public class DungeonPopulationSpawner : MonoBehaviour
{
    [SerializeField] private ProceduralDungeonGenerator dungeon;
    [SerializeField] private Transform player;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private GameObject coinPrefab;
    [SerializeField, Min(0)] private int enemyCount = 7;
    [SerializeField, Min(0)] private int coinCount = 34;
    [SerializeField, Min(1)] private int enemyMinDistance = 13;

    private readonly HashSet<Vector2Int> occupiedCells = new HashSet<Vector2Int>();

    public void Configure(ProceduralDungeonGenerator generator, Transform playerTransform,
        GameObject enemy, GameObject coin, int enemies, int coins)
    {
        dungeon = generator;
        player = playerTransform;
        enemyPrefab = enemy;
        coinPrefab = coin;
        enemyCount = enemies;
        coinCount = coins;
    }

    private void Start()
    {
        if (dungeon == null || player == null || dungeon.Walkable == null)
        {
            Debug.LogError("DungeonPopulationSpawner: не налаштовані Dungeon або Player.", this);
            return;
        }

        occupiedCells.Clear();
        Vector2Int playerCell = dungeon.WorldToCell(player.position);

        // Збереження з попередньої версії гри могло містити координати старої платформи.
        // Перевіряємо, чи відновлена позиція потрапила на підлогу нового підземелля.
        if (!dungeon.IsWalkable(playerCell))
        {
            playerCell = dungeon.StartCell;
            player.position = dungeon.CellToWorld(playerCell);
            Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
            if (playerBody != null)
                playerBody.linearVelocity = Vector2.zero;

            ProgressionManager progression = FindAnyObjectByType<ProgressionManager>();
            if (progression != null && progression.Data != null)
            {
                progression.Data.playerX = player.position.x;
                progression.Data.playerY = player.position.y;
                progression.Data.hasSavedPosition = true;
                progression.SaveNow();
            }
        }

        occupiedCells.Add(playerCell);

        SpawnCoins(playerCell);
        SpawnEnemies(playerCell);
    }

    private void SpawnCoins(Vector2Int playerCell)
    {
        if (coinPrefab == null)
            return;

        int created = 0;
        int attempts = 0;
        while (created < coinCount && attempts < coinCount * 40)
        {
            attempts++;
            Vector2Int cell = dungeon.GetRandomWalkableCellAwayFrom(playerCell, 4);
            if (!occupiedCells.Add(cell))
                continue;

            Instantiate(coinPrefab, dungeon.CellToWorld(cell), Quaternion.identity, transform);
            created++;
        }
    }

    private void SpawnEnemies(Vector2Int playerCell)
    {
        if (enemyPrefab == null)
            return;

        int created = 0;
        int attempts = 0;
        while (created < enemyCount && attempts < enemyCount * 80)
        {
            attempts++;
            Vector2Int cell = dungeon.GetRandomWalkableCellAwayFrom(playerCell, enemyMinDistance);
            if (!occupiedCells.Add(cell))
                continue;

            GameObject enemy = Instantiate(enemyPrefab, dungeon.CellToWorld(cell), Quaternion.identity, transform);
            EnemyAI ai = enemy.GetComponent<EnemyAI>();
            if (ai != null)
                ai.Initialize(dungeon, player);
            created++;
        }

        Debug.Log($"На рівні створено противників: {created}.");
    }
}
