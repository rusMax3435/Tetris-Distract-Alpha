using Godot;

public partial class Game : Control
{
    const int Cell = 32, Cols = 10, Rows = 20;

    public override void _Ready()
    {
        Theme = Ui.Theme();
        AddChild(Ui.Full(Pal.Bg));

        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 26);
        center.AddChild(row);

        // ---- the square map ----
        var board = new Control { CustomMinimumSize = new Vector2(Cols * Cell, Rows * Cell), MouseFilter = MouseFilterEnum.Ignore };
        board.Draw += () =>
        {
            board.DrawRect(new Rect2(0, 0, Cols * Cell, Rows * Cell), Pal.BoardBg);
            for (int c = 0; c <= Cols; c++)
                board.DrawLine(new Vector2(c * Cell, 0), new Vector2(c * Cell, Rows * Cell), Pal.Grid, 1);
            for (int r = 0; r <= Rows; r++)
                board.DrawLine(new Vector2(0, r * Cell), new Vector2(Cols * Cell, r * Cell), Pal.Grid, 1);
            board.DrawRect(new Rect2(-2, -2, Cols * Cell + 4, Rows * Cell + 4), new Color(Pal.Cyan, 0.18f), false, 7);
            board.DrawRect(new Rect2(-2, -2, Cols * Cell + 4, Rows * Cell + 4), Pal.Cyan, false, 3);
        };
        row.AddChild(board);

        // ---- side panel (static preview in v1) ----
        var panel = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        panel.AddThemeConstantOverride("separation", 8);
        row.AddChild(panel);

        panel.AddChild(Ui.L("SCORE", 12, Pal.Dim));
        panel.AddChild(Ui.L("0", 32, Pal.Amber));
        panel.AddChild(Ui.L("LEVEL 1   ·   LINES 0", 15, Pal.Cyan));
        panel.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });
        panel.AddChild(Ui.L("NEXT", 12, Pal.Dim));
        var next = Ui.Panel(Pal.Border, 10);
        next.CustomMinimumSize = new Vector2(96, 72);
        panel.AddChild(next);
        panel.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        var chip = Ui.Panel(Pal.Amber, 8);
        chip.AddChild(Ui.L("V1 · BOARD PREVIEW", 13, Pal.Amber));
        panel.AddChild(chip);

        var legend = Ui.L("◀ ▶  move\n▲ / X  rotate · Z  ccw\n▼  soft drop\nSPACE  hard drop\nESC  menu", 13, Pal.Dim);
        panel.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        panel.AddChild(legend);

        // ---- top strip ----
        var title = Ui.L("TETRIS DISTRACT ALPHA", 14, Pal.Dim);
        title.SetAnchorsPreset(LayoutPreset.TopLeft);
        title.OffsetLeft = 16; title.OffsetTop = 16;
        AddChild(title);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        buttons.SetAnchorsPreset(LayoutPreset.TopRight);
        buttons.OffsetLeft = -220; buttons.OffsetRight = -14; buttons.OffsetTop = 12; buttons.OffsetBottom = 48;
        AddChild(buttons);
        buttons.AddChild(Ui.MuteButton());
        var menu = Ui.B("MENU", new Vector2(84, 36));
        menu.FocusMode = FocusModeEnum.None;
        menu.Pressed += () => App.I.ToMenu();
        buttons.AddChild(menu);
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("pause")) App.I.ToMenu();
    }
}