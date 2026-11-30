using Godot;

public partial class MainMenu : Control
{
    Control _title;
    double _t;

    public override void _Ready()
    {
        Theme = Ui.Theme();
        AddChild(Ui.Full(Pal.Bg)); // singular solid-color background, per spec

        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var col = new VBoxContainer { CustomMinimumSize = new Vector2(320, 0) };
        col.AddThemeConstantOverride("separation", 14);
        center.AddChild(col);

        _title = new VBoxContainer();
        _title.AddThemeConstantOverride("separation", 0);
        _title.AddChild(Ui.L("TETRIS", 56, Pal.Cyan, HorizontalAlignment.Center));
        _title.AddChild(Ui.L("DISTRACT", 30, Pal.Magenta, HorizontalAlignment.Center));
        var alpha = Ui.L("A L P H A", 13, Pal.Amber, HorizontalAlignment.Center);
        _title.AddChild(alpha);
        col.AddChild(_title);

        var spacer = new Control { CustomMinimumSize = new Vector2(0, 18) };
        col.AddChild(spacer);

        var play = Ui.B("▶  PLAY", new Vector2(320, 54));
        play.Pressed += () => App.I.ToGame();
        col.AddChild(play);

        var settings = Ui.B("SETTINGS", new Vector2(320, 48));
        settings.Pressed += () => App.I.ToSettings();
        col.AddChild(settings);

        var quit = Ui.B("QUIT", new Vector2(320, 48));
        quit.Pressed += () => GetTree().Quit();
        col.AddChild(quit);

        col.AddChild(Ui.L("v1 · foundation · MIT", 12, Pal.Dim, HorizontalAlignment.Center));

        var mute = Ui.MuteButton();
        mute.SetAnchorsPreset(LayoutPreset.TopRight);
        mute.OffsetLeft = -100; mute.OffsetRight = -14; mute.OffsetTop = 12; mute.OffsetBottom = 48;
        AddChild(mute);

        play.GrabFocus();
    }

    public override void _Process(double delta)
    {
        _t += delta;
        float k = 0.86f + 0.14f * Mathf.Sin((float)_t * 2.2f);
        _title.Modulate = new Color(1, 1, 1, k);
    }
}