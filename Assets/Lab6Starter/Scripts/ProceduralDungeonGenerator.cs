using System;
using UnityEngine;
using UnityEngine.Tilemaps;

[DefaultExecutionOrder(-200)]
public class ProceduralDungeonGenerator : MonoBehaviour
{
    [Header("Tilemap")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap wallTilemap;
    [SerializeField] private TileBase floorTile;
    [SerializeField] private TileBase wallTile;

    [Header("Параметри генерації")]
    [SerializeField, Min(24)] private int width = 76;
    [SerializeField, Min(24)] private int height = 48;
    [SerializeField, Range(0.12f, 0.65f)] private float floorRatio = 0.30f;
    [SerializeField, Range(0, 3)] private int carveRadius = 1;
    [SerializeField] private int seed = 20260606;

    [Header("Гравець")]
    [SerializeField] private Transform player;

    private bool[,] walkable;
    private System.Random random;
    private int floorCount;

    public int Width => width;
    public int Height => height;
    public int Seed => seed;
    public Vector2Int StartCell => new Vector2Int(width / 2, height / 2);
    public int FloorCount => floorCount;
    public bool[,] Walkable => walkable;

    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    private void Start()
    {
        GenerateDungeon();
    }

    public void Configure(Grid gridReference, Tilemap floorMap, Tilemap wallMap,
        TileBase floor, TileBase wall, Transform playerTransform)
    {
        grid = gridReference;
        floorTilemap = floorMap;
        wallTilemap = wallMap;
        floorTile = floor;
        wallTile = wall;
        player = playerTransform;
    }

    public void GenerateDungeon()
    {
        if (grid == null || floorTilemap == null || wallTilemap == null || floorTile == null || wallTile == null)
        {
            Debug.LogError("ProceduralDungeonGenerator: признач Grid, обидва Tilemap та Floor/Wall Tile.", this);
            return;
        }

        width = Mathf.Max(24, width);
        height = Mathf.Max(24, height);
        random = new System.Random(seed);
        walkable = new bool[width, height];
        floorCount = 0;

        floorTilemap.ClearAllTiles();
        wallTilemap.ClearAllTiles();

        // Drunkard's Walk: починаємо з повністю заповненої стінами карти.
        Vector2Int current = StartCell;
        CarveBrush(current);

        int innerArea = (width - 4) * (height - 4);
        int targetFloor = Mathf.Clamp(Mathf.RoundToInt(innerArea * floorRatio), 80, innerArea);
        int attempts = 0;
        int maximumAttempts = targetFloor * 160;

        while (floorCount < targetFloor && attempts < maximumAttempts)
        {
            Vector2Int direction = Directions[random.Next(Directions.Length)];
            current += direction;
            current.x = Mathf.Clamp(current.x, 2, width - 3);
            current.y = Mathf.Clamp(current.y, 2, height - 3);
            CarveBrush(current);
            attempts++;
        }

        PaintTilemaps();

        if (player != null)
        {
            player.position = CellToWorld(StartCell);
            Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
            if (playerBody != null)
                playerBody.linearVelocity = Vector2.zero;
        }

        Debug.Log($"Підземелля згенеровано: {width}x{height}, підлога {floorCount} клітин, seed={seed}.", this);
    }

    private void CarveBrush(Vector2Int center)
    {
        for (int dx = -carveRadius; dx <= carveRadius; dx++)
        {
            for (int dy = -carveRadius; dy <= carveRadius; dy++)
            {
                int x = center.x + dx;
                int y = center.y + dy;
                // Зовнішній контур завжди залишається стіною.
                if (x < 1 || y < 1 || x >= width - 1 || y >= height - 1)
                    continue;

                if (!walkable[x, y])
                {
                    walkable[x, y] = true;
                    floorCount++;
                }
            }
        }
    }

    private void PaintTilemaps()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int tilePosition = new Vector3Int(x - width / 2, y - height / 2, 0);
                if (walkable[x, y])
                    floorTilemap.SetTile(tilePosition, floorTile);
                else
                    wallTilemap.SetTile(tilePosition, wallTile);
            }
        }
    }

    public bool IsWalkable(Vector2Int cell)
    {
        return walkable != null && cell.x >= 0 && cell.y >= 0 &&
               cell.x < width && cell.y < height && walkable[cell.x, cell.y];
    }

    public Vector3 CellToWorld(Vector2Int cell)
    {
        Vector3Int tileCell = new Vector3Int(cell.x - width / 2, cell.y - height / 2, 0);
        return grid != null ? grid.GetCellCenterWorld(tileCell) : new Vector3(cell.x, cell.y, 0f);
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        Vector3Int tileCell = floorTilemap.WorldToCell(worldPosition);
        return new Vector2Int(tileCell.x + width / 2, tileCell.y + height / 2);
    }

    public Vector2Int GetRandomWalkableCell()
    {
        if (walkable == null || floorCount == 0)
            return StartCell;

        for (int i = 0; i < 3000; i++)
        {
            Vector2Int candidate = new Vector2Int(random.Next(1, width - 1), random.Next(1, height - 1));
            if (IsWalkable(candidate))
                return candidate;
        }

        // Резервний лінійний пошук, щоб не повернути стіну.
        for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
                if (walkable[x, y])
                    return new Vector2Int(x, y);

        return StartCell;
    }

    public Vector2Int GetRandomWalkableCellAwayFrom(Vector2Int origin, int minManhattanDistance)
    {
        for (int i = 0; i < 5000; i++)
        {
            Vector2Int candidate = GetRandomWalkableCell();
            int distance = Mathf.Abs(candidate.x - origin.x) + Mathf.Abs(candidate.y - origin.y);
            if (distance >= minManhattanDistance)
                return candidate;
        }
        return GetRandomWalkableCell();
    }
}
