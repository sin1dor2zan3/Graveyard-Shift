using System;
using System.Collections.Generic;

public static class EndlessPackingSolver
{
    public struct Placement
    {
        public int x;
        public int y;
        public int turns;

        public Placement(int x, int y, int turns)
        {
            this.x = x;
            this.y = y;
            this.turns = turns;
        }
    }

    public sealed class Solution
    {
        public int size;
        public int[,] cells;
        public Placement[] placements;
    }

    public static bool Occupies(
        ItemDefinition item, int turns, int x, int y)
    {
        int width = turns % 2 == 0
            ? item.width : item.height;

        int height = turns % 2 == 0
            ? item.height : item.width;

        if (x < 0 || y < 0 || x >= width || y >= height)
            return false;

        if (!item.isLShaped)
            return true;

        int originalX = x;
        int originalY = y;

        switch (turns)
        {
            case 1:
                originalX = y;
                originalY = item.height - 1 - x;
                break;

            case 2:
                originalX = item.width - 1 - x;
                originalY = item.height - 1 - y;
                break;

            case 3:
                originalX = item.width - 1 - y;
                originalY = x;
                break;
        }

        return item.lShapeTopRight
            ? originalX == item.width - 1 ||
              originalY == item.height - 1
            : originalX == 0 || originalY == 0;
    }

    public static bool TrySolve(
        ItemDefinition[] items,
        int size,
        Random random,
        out Solution solution)
    {
        solution = null;

        if (items == null ||
            items.Length == 0 ||
            items.Length > 3 ||
            (size != 3 && size != 4 && size != 6) ||
            random == null)
        {
            return false;
        }

        Solution result = new Solution
        {
            size = size,
            cells = new int[size, size],
            placements = new Placement[items.Length]
        };

        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
                result.cells[x, y] = -1;

        var candidates = new List<Placement>[items.Length];

        for (int i = 0; i < items.Length; i++)
        {
            ItemDefinition item = items[i];

            if (item == null ||
                item.width < 1 || item.height < 1 ||
                item.width > 6 || item.height > 6)
            {
                return false;
            }

            candidates[i] = new List<Placement>();

            int orientations = item.isLShaped
                ? 4
                : item.width == item.height ? 1 : 2;

            for (int turn = 0; turn < orientations; turn++)
            {
                int width = turn % 2 == 0
                    ? item.width : item.height;

                int height = turn % 2 == 0
                    ? item.height : item.width;

                for (int x = 0; x <= size - width; x++)
                {
                    for (int y = 0; y <= size - height; y++)
                    {
                        candidates[i].Add(
                            new Placement(x, y, turn));
                    }
                }
            }

            for (int j = candidates[i].Count - 1; j > 0; j--)
            {
                int other = random.Next(j + 1);
                Placement temporary = candidates[i][j];
                candidates[i][j] = candidates[i][other];
                candidates[i][other] = temporary;
            }
        }

        int remainingNodes = 6000;

        if (!Search(
            items, candidates, result, 0, ref remainingNodes))
        {
            return false;
        }

        solution = result;
        return true;
    }

    private static bool Search(
        ItemDefinition[] items,
        List<Placement>[] candidates,
        Solution solution,
        int index,
        ref int remainingNodes)
    {
        if (index == items.Length)
            return true;

        foreach (Placement placement in candidates[index])
        {
            if (--remainingNodes < 0)
                return false;

            if (!CanPlace(items, solution, index, placement))
                continue;

            Paint(solution, items[index], placement, index);
            solution.placements[index] = placement;

            if (Search(
                items, candidates, solution,
                index + 1, ref remainingNodes))
            {
                return true;
            }

            Paint(solution, items[index], placement, -1);
        }

        return false;
    }

    private static bool CanPlace(
        ItemDefinition[] items,
        Solution solution,
        int index,
        Placement placement)
    {
        ItemDefinition item = items[index];

        int width = placement.turns % 2 == 0
            ? item.width : item.height;

        int height = placement.turns % 2 == 0
            ? item.height : item.width;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!Occupies(item, placement.turns, x, y))
                    continue;

                int gridX = placement.x + x;
                int gridY = placement.y + y;

                if (GetCell(solution, gridX, gridY) != -1)
                    return false;

                for (int direction = 0; direction < 4; direction++)
                {
                    int dx = direction == 0 ? -1 :
                        direction == 1 ? 1 : 0;

                    int dy = direction == 2 ? -1 :
                        direction == 3 ? 1 : 0;

                    if (Occupies(
                        item, placement.turns, x + dx, y + dy))
                    {
                        continue;
                    }

                    int neighbor = GetCell(
                        solution, gridX + dx, gridY + dy);

                    // Fragile gifts need an empty peanut cell
                    // on every exposed side, including near walls.
                    if (item.isFragile && neighbor != -1)
                        return false;

                    if (neighbor >= 0 && items[neighbor].isFragile)
                        return false;
                }
            }
        }

        return true;
    }

    private static void Paint(
        Solution solution,
        ItemDefinition item,
        Placement placement,
        int value)
    {
        int width = placement.turns % 2 == 0
            ? item.width : item.height;

        int height = placement.turns % 2 == 0
            ? item.height : item.width;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (Occupies(item, placement.turns, x, y))
                {
                    solution.cells[
                        placement.x + x,
                        placement.y + y] = value;
                }
            }
        }
    }

    private static int GetCell(Solution solution, int x, int y)
    {
        if (x < 0 || y < 0 ||
            x >= solution.size || y >= solution.size)
        {
            return -2;
        }

        return solution.cells[x, y];
    }

    public static bool AreNeighbors(
        Solution solution, int first, int second)
    {
        for (int x = 0; x < solution.size; x++)
        {
            for (int y = 0; y < solution.size; y++)
            {
                if (solution.cells[x, y] != first)
                    continue;

                if (GetCell(solution, x - 1, y) == second ||
                    GetCell(solution, x + 1, y) == second ||
                    GetCell(solution, x, y - 1) == second ||
                    GetCell(solution, x, y + 1) == second)
                {
                    return true;
                }
            }
        }

        return false;
    }
}