using System.Collections.Generic;
using UnityEngine;

public static class AStarPathfinder
{
    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    public static List<Vector2Int> FindPath(bool[,] walkable, Vector2Int start, Vector2Int goal)
    {
        List<Vector2Int> empty = new List<Vector2Int>();
        if (walkable == null)
            return empty;

        int width = walkable.GetLength(0);
        int height = walkable.GetLength(1);
        if (!Inside(start, width, height) || !Inside(goal, width, height) ||
            !walkable[start.x, start.y] || !walkable[goal.x, goal.y])
            return empty;

        if (start == goal)
        {
            empty.Add(start);
            return empty;
        }

        List<Vector2Int> open = new List<Vector2Int> { start };
        bool[,] closed = new bool[width, height];
        int[,] gCost = new int[width, height];
        Vector2Int[,] parent = new Vector2Int[width, height];
        bool[,] hasParent = new bool[width, height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                gCost[x, y] = int.MaxValue;

        gCost[start.x, start.y] = 0;

        while (open.Count > 0)
        {
            int bestIndex = 0;
            int bestScore = int.MaxValue;
            for (int i = 0; i < open.Count; i++)
            {
                Vector2Int candidate = open[i];
                int score = gCost[candidate.x, candidate.y] + Heuristic(candidate, goal);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            Vector2Int current = open[bestIndex];
            open.RemoveAt(bestIndex);

            if (current == goal)
                return ReconstructPath(parent, hasParent, start, goal);

            closed[current.x, current.y] = true;

            for (int i = 0; i < Directions.Length; i++)
            {
                Vector2Int next = current + Directions[i];
                if (!Inside(next, width, height) || !walkable[next.x, next.y] || closed[next.x, next.y])
                    continue;

                int tentativeCost = gCost[current.x, current.y] + 1;
                if (tentativeCost >= gCost[next.x, next.y])
                    continue;

                gCost[next.x, next.y] = tentativeCost;
                parent[next.x, next.y] = current;
                hasParent[next.x, next.y] = true;
                if (!open.Contains(next))
                    open.Add(next);
            }
        }

        return empty;
    }

    private static List<Vector2Int> ReconstructPath(Vector2Int[,] parent, bool[,] hasParent,
        Vector2Int start, Vector2Int goal)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int current = goal;
        path.Add(current);

        int guard = parent.GetLength(0) * parent.GetLength(1);
        while (current != start && guard-- > 0)
        {
            if (!hasParent[current.x, current.y])
                return new List<Vector2Int>();
            current = parent[current.x, current.y];
            path.Add(current);
        }

        path.Reverse();
        return path;
    }

    private static bool Inside(Vector2Int p, int width, int height)
    {
        return p.x >= 0 && p.y >= 0 && p.x < width && p.y < height;
    }

    private static int Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
