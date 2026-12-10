using System;
using System.Collections.Generic;

namespace FastVacuum
{
    internal enum RoomCell { Boundary, Interior, Outside }
    internal enum RoomSelectionResult { Ready, InvalidCell, NotEnclosed, TooLarge }

    internal static class RoomSelection
    {
        // A bounded search also keeps a click in the open asteroid from queuing map-wide changes.
        internal const int MaxCells = 4096;

        internal static RoomSelectionResult Collect(int start, int width, int height,
            Func<int, RoomCell> classify, out List<int> cells)
        {
            cells = new List<int>();
            if (width <= 0 || height <= 0 || start < 0 || start >= (long)width * height ||
                classify(start) != RoomCell.Interior)
                return RoomSelectionResult.InvalidCell;

            var visited = new HashSet<int> { start };
            cells.Add(start);
            for (int index = 0; index < cells.Count; index++)
            {
                int cell = cells[index];
                int x = cell % width;
                int y = cell / width;
                if (x == 0 || x == width - 1 || y == 0 || y == height - 1)
                {
                    cells.Clear();
                    return RoomSelectionResult.NotEnclosed;
                }
                foreach (int neighbor in new[] { cell - 1, cell + 1, cell - width, cell + width })
                {
                    if (!visited.Add(neighbor))
                        continue;
                    RoomCell kind = classify(neighbor);
                    if (kind == RoomCell.Boundary)
                        continue;
                    if (kind == RoomCell.Outside)
                    {
                        cells.Clear();
                        return RoomSelectionResult.NotEnclosed;
                    }
                    if (cells.Count == MaxCells)
                    {
                        cells.Clear();
                        return RoomSelectionResult.TooLarge;
                    }
                    cells.Add(neighbor);
                }
            }
            return RoomSelectionResult.Ready;
        }
    }
}
