using Godot;
using System.Collections.Generic;

public partial class BoardView : Control
{
    public const int Cell = 32, Cols = 10, VisRows = 20;

    public BoardModel Model;
    public bool ShowCurrent;
    public int CurType = -1, CurRot, CurX, CurY, GhostY;
    public List<int> FlashRows = new();
    public float FlashT;
    public Color Border = Pal.Cyan;
    public Vector2 ShakeOffset;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Cols * Cell, VisRows * Cell);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Refresh() => QueueRedraw();

    public static void DrawCell(CanvasItem ci, Vector2 pos, float size, Color c)
    {
        var r = new Rect2(pos + Vector2.One, size - 2, size - 2);
        ci.DrawRect(r, c);
        ci.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, size * 0.16f)), c.Lightened(0.35f));
        ci.DrawRect(new Rect2(r.Position + new Vector2(0, r.Size.Y - size * 0.16f), new Vector2(r.Size.X, size * 0.16f)), c.Darkened(0.35f));
    }

    public override void _Draw()
    {
        var o = ShakeOffset;
        float W = Cols * Cell, H = VisRows * Cell;
        DrawRect(new Rect2(o, W, H), Pal.BoardBg);

        for (int c = 0; c <= Cols; c++)
            DrawLine(o + new Vector2(c * Cell, 0), o + new Vector2(c * Cell, H), Pal.Grid, 1);
        for (int r = 0; r <= VisRows; r++)
            DrawLine(o + new Vector2(0, r * Cell), o + new Vector2(W, r * Cell), Pal.Grid, 1);

        if (Model != null)
        {
            for (int r = BoardModel.Hidden; r < BoardModel.Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int v = Model.Grid[r, c];
                    if (v != 0) DrawCell(this, o + new Vector2(c * Cell, (r - BoardModel.Hidden) * Cell), Cell, Tetrominoes.Colors[v - 1]);
                }

            // danger tint when the stack climbs high
            int top = Model.TopStack();
            if (top < 8)
            {
                float a = (8 - top) / 8f * 0.22f;
                DrawRect(new Rect2(o, W, Cell * 3), new Color(Pal.Red, a));
            }

            if (ShowCurrent && CurType >= 0)
            {
                var cells = Tetrominoes.Cells[CurType][CurRot];
                var col = Tetrominoes.Colors[CurType];
                foreach (var cc in cells) // ghost
                {
                    int gy = GhostY + cc.Y - BoardModel.Hidden;
                    if (gy < 0) continue;
                    DrawRect(new Rect2(o + new Vector2((CurX + cc.X) * Cell + 2, gy * Cell + 2), Cell - 4, Cell - 4), new Color(col, 0.30f), false, 2);
                }
                foreach (var cc in cells) // active piece
                {
                    int vy = CurY + cc.Y - BoardModel.Hidden;
                    if (vy < 0) continue;
                    DrawCell(this, o + new Vector2((CurX + cc.X) * Cell, vy * Cell), Cell, col);
                }
            }

            foreach (int r in FlashRows)
            {
                int vy = r - BoardModel.Hidden;
                if (vy >= 0) DrawRect(new Rect2(o + new Vector2(0, vy * Cell), W, Cell), new Color(1, 1, 1, FlashT * 0.85f));
            }
        }

        DrawRect(new Rect2(o - Vector2.One * 2, W + 4, H + 4), new Color(Border, 0.18f), false, 7);
        DrawRect(new Rect2(o - Vector2.One * 2, W + 4, H + 4), Border, false, 3);
    }
}

public partial class PiecePreview : Control
{
    public int Type = -1;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(96, 56);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Set(int type) { Type = type; QueueRedraw(); }

    public override void _Draw()
    {
        if (Type < 0) return;
        var cells = Tetrominoes.Cells[Type][0];
        int minX = 9, minY = 9, maxX = -9, maxY = -9;
        foreach (var c in cells)
        {
            minX = Mathf.Min(minX, c.X); minY = Mathf.Min(minY, c.Y);
            maxX = Mathf.Max(maxX, c.X); maxY = Mathf.Max(maxY, c.Y);
        }
        const float s = 14;
        var off = (Size - new Vector2((maxX - minX + 1) * s, (maxY - minY + 1) * s)) / 2;
        foreach (var c in cells)
            BoardView.DrawCell(this, off + new Vector2((c.X - minX) * s, (c.Y - minY) * s), s, Tetrominoes.Colors[Type]);
    }
}