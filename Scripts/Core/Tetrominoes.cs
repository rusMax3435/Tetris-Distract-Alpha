using Godot;

// Piece order: 0=I 1=O 2=T 3=S 4=Z 5=J 6=L
public static class Tetrominoes
{
    public static readonly Color[] Colors =
        { Pal.Cyan, Pal.Yellow, Pal.Purple, Pal.Green, Pal.Red, Pal.Blue, Pal.Orange };
    public static readonly string[] Names = { "I", "O", "T", "S", "Z", "J", "L" };
    public static readonly int[] SpawnX = { 3, 4, 3, 3, 3, 3, 3 };

    // Simplified wall kicks (arcade-friendly, covers I-piece and floor situations)
    public static readonly Vector2I[] Kicks =
        { new(0,0), new(-1,0), new(1,0), new(0,-1), new(-2,0), new(2,0) };

    static readonly int[][,] Base =
    {
        new int[,] { {0,0,0,0},{1,1,1,1},{0,0,0,0},{0,0,0,0} }, // I
        new int[,] { {1,1},{1,1} },                             // O
        new int[,] { {0,1,0},{1,1,1},{0,0,0} },                 // T
        new int[,] { {0,1,1},{1,1,0},{0,0,0} },                 // S
        new int[,] { {1,1,0},{0,1,1},{0,0,0} },                 // Z
        new int[,] { {1,0,0},{1,1,1},{0,0,0} },                 // J
        new int[,] { {0,0,1},{1,1,1},{0,0,0} },                 // L
    };

    public static readonly Vector2I[][][] Cells = new Vector2I[7][][];

    static Tetrominoes()
    {
        for (int t = 0; t < 7; t++)
        {
            Cells[t] = new Vector2I[4][];
            var m = Base[t];
            for (int r = 0; r < 4; r++)
            {
                var list = new System.Collections.Generic.List<Vector2I>(4);
                int n = m.GetLength(0);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        if (m[y, x] != 0) list.Add(new Vector2I(x, y));
                Cells[t][r] = list.ToArray();
                m = RotateCW(m);
            }
        }
    }

    static int[,] RotateCW(int[,] m)
    {
        int n = m.GetLength(0);
        var r = new int[n, n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                r[y, x] = m[n - 1 - x, y];
        return r;
    }
}