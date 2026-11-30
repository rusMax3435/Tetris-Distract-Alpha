using Godot;

public partial class SettingsMenu : Control
{
    public override void _Ready()
    {
        Theme = Ui.Theme();
        AddChild(Ui.Full(Pal.Bg));

        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = Ui.Panel(Pal.Border, 24);
        panel.CustomMinimumSize = new Vector2(480, 0);
        center.AddChild(panel);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 16);
        panel.AddChild(col);

        col.AddChild(Ui.L("SETTINGS", 26, Pal.Cyan));
        col.AddChild(Ui.VolumeRow("Music", "music_vol", 0.7f));
        col.AddChild(Ui.VolumeRow("SFX", "sfx_vol", 0.9f));

        var test = Ui.B("TEST SOUND", new Vector2(0, 42));
        test.Pressed += () => App.I.Sfx("clear");
        col.AddChild(test);

        // v3: chaos toggle
        var chaosRow = new HBoxContainer();
        chaosRow.AddThemeConstantOverride("separation", 12);
        var cl = Ui.L("DISTRACTIONS", 15, Pal.Magenta);
        cl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var toggle = new CheckButton { ButtonPressed = App.I.GetBool("distractions", true) };
        toggle.AddThemeColorOverride("font_color", Pal.Magenta);
        toggle.Toggled += on => { App.I.SetBool("distractions", on); App.I.Save(); };
        chaosRow.AddChild(cl); chaosRow.AddChild(toggle);
        col.AddChild(chaosRow);

        col.AddChild(Ui.L("Optional: put your own GIF at\nAssets/Distraction/distraction.gif\n(no file = built-in TV static). F9 in game probably forces an event.", 12, Pal.Dim));

        var back = Ui.B("←  BACK  (ESC)", new Vector2(0, 46));
        back.Pressed += Back;
        col.AddChild(back);
        back.GrabFocus();
    }

    void Back() { App.I.Save(); App.I.ToMenu(); }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("pause")) Back();
    }
}