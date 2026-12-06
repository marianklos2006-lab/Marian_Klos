using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ШІ противника: патрулювання, виявлення гравця, пошук останньої відомої позиції
/// та переслідування за маршрутом, який будується алгоритмом A*.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class EnemyAI : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, Search }

    [Header("ШІ")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 2.4f;
    [SerializeField, Min(1f)] private float detectionRadius = 10f;
    [SerializeField] private LayerMask obstacleMask = 1;
    [SerializeField, Min(0.1f)] private float repathInterval = 0.35f;
    [SerializeField, Min(0.1f)] private float searchDuration = 3.5f;
    [SerializeField, Min(0.1f)] private float patrolPause = 0.7f;

    [Header("Атака")]
    [SerializeField, Min(0.1f)] private float attackDistance = 0.78f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.1f;
    [SerializeField, Min(1)] private int attackDamage = 10;

    private ProceduralDungeonGenerator dungeon;
    private Transform player;
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Character playerCharacter;
    private ProgressionManager progression;

    private EnemyState state = EnemyState.Patrol;
    private List<Vector2Int> path = new List<Vector2Int>();
    private int pathIndex;
    private Vector2Int targetCell;
    private Vector2Int lastKnownPlayerCell;
    private float nextRepathTime;
    private float searchTimer;
    private float patrolWaitTimer;
    private float nextAttackTime;
    private bool hasPatrolTarget;

    public EnemyState State => state;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    public void Initialize(ProceduralDungeonGenerator dungeonGenerator, Transform playerTransform)
    {
        dungeon = dungeonGenerator;
        player = playerTransform;
        playerCharacter = player != null ? player.GetComponent<Character>() : null;
        progression = FindAnyObjectByType<ProgressionManager>();
        ChoosePatrolTarget();
    }

    private void Update()
    {
        if (dungeon == null || player == null || dungeon.Walkable == null || Time.timeScale == 0f)
            return;

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        bool playerDetected = distanceToPlayer <= detectionRadius && HasLineOfSight();

        if (playerDetected)
        {
            state = EnemyState.Chase;
            lastKnownPlayerCell = dungeon.WorldToCell(player.position);
            targetCell = lastKnownPlayerCell;
            searchTimer = 0f;
            hasPatrolTarget = false;
        }
        else if (state == EnemyState.Chase)
        {
            state = EnemyState.Search;
            searchTimer = 0f;
            targetCell = lastKnownPlayerCell;
            nextRepathTime = 0f;
        }
        else if (state == EnemyState.Search)
        {
            searchTimer += Time.deltaTime;
            if (searchTimer >= searchDuration || ReachedCell(lastKnownPlayerCell))
            {
                state = EnemyState.Patrol;
                hasPatrolTarget = false;
                path.Clear();
            }
        }

        if (state == EnemyState.Patrol)
        {
            if (!hasPatrolTarget || (pathIndex >= path.Count && patrolWaitTimer <= 0f))
            {
                if (patrolWaitTimer > 0f)
                    patrolWaitTimer -= Time.deltaTime;
                else
                    ChoosePatrolTarget();
            }
        }

        if (Time.time >= nextRepathTime)
        {
            if (state == EnemyState.Chase)
                RecalculatePath(dungeon.WorldToCell(player.position));
            else if (state == EnemyState.Search || (state == EnemyState.Patrol && hasPatrolTarget))
                RecalculatePath(targetCell);

            nextRepathTime = Time.time + repathInterval;
        }

        TryAttack(distanceToPlayer);
        UpdateFacing();
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f || path == null || pathIndex >= path.Count)
            return;

        Vector2 targetPosition = dungeon.CellToWorld(path[pathIndex]);
        Vector2 delta = targetPosition - body.position;
        if (delta.sqrMagnitude <= 0.035f * 0.035f)
        {
            pathIndex++;
            if (pathIndex >= path.Count && state == EnemyState.Patrol)
                patrolWaitTimer = patrolPause;
            return;
        }

        Vector2 nextPosition = Vector2.MoveTowards(body.position, targetPosition,
            moveSpeed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);
    }

    private bool HasLineOfSight()
    {
        // Стіни Tilemap знаходяться на Default layer; Player та вороги — на Ignore Raycast.
        RaycastHit2D hit = Physics2D.Linecast(transform.position, player.position, obstacleMask);
        return hit.collider == null;
    }

    private void RecalculatePath(Vector2Int destination)
    {
        Vector2Int start = dungeon.WorldToCell(transform.position);
        if (!dungeon.IsWalkable(start))
            start = FindNearestWalkable(start);
        if (!dungeon.IsWalkable(destination))
            destination = FindNearestWalkable(destination);

        path = AStarPathfinder.FindPath(dungeon.Walkable, start, destination);
        pathIndex = path.Count > 1 ? 1 : path.Count;
    }

    private Vector2Int FindNearestWalkable(Vector2Int origin)
    {
        if (dungeon.IsWalkable(origin))
            return origin;

        for (int radius = 1; radius < Mathf.Max(dungeon.Width, dungeon.Height); radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    Vector2Int test = origin + new Vector2Int(x, y);
                    if (dungeon.IsWalkable(test))
                        return test;
                }
            }
        }
        return dungeon.StartCell;
    }

    private void ChoosePatrolTarget()
    {
        if (dungeon == null)
            return;

        Vector2Int current = dungeon.WorldToCell(transform.position);
        targetCell = dungeon.GetRandomWalkableCellAwayFrom(current, 5);
        hasPatrolTarget = true;
        nextRepathTime = 0f;
    }

    private bool ReachedCell(Vector2Int cell)
    {
        return Vector2.Distance(transform.position, dungeon.CellToWorld(cell)) < 0.25f;
    }

    private void TryAttack(float distanceToPlayer)
    {
        if (distanceToPlayer > attackDistance || Time.time < nextAttackTime ||
            playerCharacter == null || !HasLineOfSight())
            return;

        nextAttackTime = Time.time + attackCooldown;
        playerCharacter.TakeDamage(attackDamage);

        if (playerCharacter.CurrentHealth <= 0)
        {
            playerCharacter.Heal(playerCharacter.MaxHealth);
            player.position = dungeon.CellToWorld(dungeon.StartCell);
            Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
            if (playerBody != null)
                playerBody.linearVelocity = Vector2.zero;

            if (progression != null && progression.Data != null)
            {
                progression.Data.currentHealth = playerCharacter.CurrentHealth;
                progression.Data.playerX = player.position.x;
                progression.Data.playerY = player.position.y;
                progression.Data.hasSavedPosition = true;
                progression.SaveNow();
            }
            Debug.Log("Гравця повернуто до початку підземелля після поразки.");
        }
    }

    private void UpdateFacing()
    {
        if (player != null && state == EnemyState.Chase)
        {
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.03f)
                spriteRenderer.flipX = dx < 0f;
        }
        else if (path != null && pathIndex < path.Count)
        {
            float dx = dungeon.CellToWorld(path[pathIndex]).x - transform.position.x;
            if (Mathf.Abs(dx) > 0.03f)
                spriteRenderer.flipX = dx < 0f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
