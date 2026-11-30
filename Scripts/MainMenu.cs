using Godot;

public partial class MainMenu : Control
{
    Control _title;
    double _t;

    public override void _Ready()
    {
        Theme = Ui.Theme();
        AddChild(Ui.Full(Pal.Bg));

        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var col = new VBoxContainer { CustomMinimumSize = new Vector2(340, 0) };
        col.AddThemeConstantOverride("separation", 14);
        center.AddChild(col);

        _title = new VBoxContainer();
        _title.AddThemeConstantOverride("separation", 0);
        _title.AddChild(Ui.L("TETRIS", 56, Pal.Cyan, HorizontalAlignment.Center));
        _title.AddChild(Ui.L("DISTRACT", 30, Pal.Magenta, HorizontalAlignment.Center));
        _title.AddChild(Ui.L("A L P H A", 13, Pal.Amber, HorizontalAlignment.Center));
        col.AddChild(_title);

        col.AddChild(Ui.L("an infinite arcade that fights back", 13, Pal.Dim, HorizontalAlignment.Center));

        var best = Ui.Panel(Pal.Amber, 12);
        var bc = new VBoxContainer();
        bc.AddThemeConstantOverride("separation", 2);
        bc.AddChild(Ui.L("HIGH SCORE", 12, Pal.Dim, HorizontalAlignment.Center));
        bc.AddChild(Ui.L(App.I.GetInt("best_score", 0).ToString("N0"), 30, Pal.Amber, HorizontalAlignment.Center));
        best.AddChild(bc);
        col.AddChild(best);

        var play = Ui.B("▶  PLAY", new Vector2(340, 54));
        play.Pressed += () => App.I.ToGame();
        col.AddChild(play);

        var settings = Ui.B("SETTINGS", new Vector2(340, 48));
        settings.Pressed += () => App.I.ToSettings();
        col.AddChild(settings);

        var quit = Ui.B("QUIT", new Vector2(340, 48));
        quit.Pressed += () => GetTree().Quit();
        col.AddChild(quit);

        col.AddChild(Ui.L("v3 · chaos build · MIT", 12, Pal.Dim, HorizontalAlignment.Center));

        var mute = Ui.MuteButton();
        mute.SetAnchorsPreset(LayoutPreset.TopRight);
        mute.OffsetLeft = -100; mute.OffsetRight = -14; mute.OffsetTop = 12; mute.OffsetBottom = 48;
        AddChild(mute);

        play.GrabFocus();
    }

    public override void _Process(double delta)
    {
        _t += delta;
        _title.Modulate = new Color(1, 1, 1, 0.86f + 0.14f * Mathf.Sin((float)_t * 2.2f));
    }
}