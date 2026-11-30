using Godot;
using System.Collections.Generic;

// 10×22 grid: top 2 rows are hidden spawn headroom. Game over = lockout above them.
public class BoardModel
{
    public const int Cols = 10, Rows = 22, Hidden = 2;
    public readonly int[,] Grid = new int[Rows, Cols]; // 0 empty, else pieceType+1

    public bool CanPlace(Vector2I[] cells, int x, int y)
    {
        foreach (var c in cells)
        {
            int gx = x + c.X, gy = y + c.Y;
            if (gx < 0 || gx >= Cols || gy < 0 || gy >= Rows) return false;
            if (Grid[gy, gx] != 0) return false;
        }
        return true;
    }

    public void Lock(Vector2I[] cells, int x, int y, int type)
    {
        foreach (var c in cells) Grid[y + c.Y, x + c.X] = type + 1;
    }

    public bool AnyAboveHidden()
    {
        for (int r = 0; r < Hidden; r++)
            for (int c = 0; c < Cols; c++)
                if (Grid[r, c] != 0) return true;
        return false;
    }

    public List<int> FullRows()
    {
        var rows = new List<int>();
        for (int r = 0; r < Rows; r++)
        {
            bool full = true;
            for (int c = 0; c < Cols; c++) if (Grid[r, c] == 0) { full = false; break; }
            if (full) rows.Add(r);
        }
        return rows;
    }

    public void Collapse(List<int> cleared)
    {
        var keep = new List<int>();
        for (int r = Rows - 1; r >= 0; r--)
            if (!cleared.Contains(r)) keep.Add(r);
        var fresh = new int[Rows, Cols];
        int dst = Rows - 1;
        foreach (int src in keep)
        {
            for (int c = 0; c < Cols; c++) fresh[dst, c] = Grid[src, c];
            dst--;
        }
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++) Grid[r, c] = fresh[r, c];
    }

    public int TopStack()
    {
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                if (Grid[r, c] != 0) return r;
        return Rows;
    }

    public void Reset() => System.Array.Clear(Grid, 0, Grid.Length);
}