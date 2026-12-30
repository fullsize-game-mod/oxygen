using System.Collections.Generic;

namespace SuperAirConditionerMod
{
    internal sealed class AirExchange
    {
        internal const int Radius = 10;
        private readonly HashSet<int> reachable = new HashSet<int>();
        private readonly Queue<int> pending = new Queue<int>();
        internal int Outlet { get; private set; }
        internal int Intake { get; private set; }

        // Seed all four cells, including the top row when a puddle covers the base.
        internal void Scan(int origin, int horizontalStep, int previousIntake)
        {
            reachable.Clear();
            pending.Clear();
            int width = Grid.WidthInCells;
            int other = origin + horizontalStep;
            bool sameRow = other >= 0 && origin / width == other / width;
            if (sameRow) Visit(other + width, origin);
            Visit(origin + width, origin);
            if (sameRow) Visit(other, origin);
            Visit(origin, origin);
            Outlet = pending.Count == 0 ? Grid.InvalidCell : pending.Peek();

            // Each layer is one orthogonal step. Recheck the path before returning
            // gas so that a newly closed door can cut off the previous intake.
            int first = Grid.InvalidCell;
            Intake = Grid.InvalidCell;
            for (int depth = 0; depth <= Radius && pending.Count > 0; depth++)
            {
                for (int remaining = pending.Count; remaining > 0; remaining--)
                {
                    int cell = pending.Dequeue();
                    if (Grid.Element[cell].IsGas && Grid.Mass[cell] > 0.000001f)
                    {
                        // Rotate by stable cell ID even when gas moves between scans.
                        if (first == Grid.InvalidCell || cell < first) first = cell;
                        if (cell > previousIntake && (Intake == Grid.InvalidCell || cell < Intake))
                            Intake = cell;
                    }
                    if (depth == Radius) continue;
                    int x = cell % width;
                    if (x > 0) Visit(cell - 1, origin);
                    if (x + 1 < width) Visit(cell + 1, origin);
                    Visit(cell - width, origin);
                    Visit(cell + width, origin);
                }
            }
            if (Intake == Grid.InvalidCell) Intake = first;
            if (reachable.Contains(previousIntake)) Outlet = previousIntake;
        }

        private void Visit(int cell, int origin)
        {
            if (reachable.Contains(cell) || !Grid.IsValidCell(cell) ||
                !Grid.AreCellsInSameWorld(cell, origin) || Grid.Solid[cell] ||
                Grid.Element[cell] == null || Grid.Element[cell].IsLiquid) return;
            reachable.Add(cell);
            pending.Enqueue(cell);
        }
    }
}
