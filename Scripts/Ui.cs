using Godot;
using System;
using System.Collections.Generic;

public static class Pal
{
    public static readonly Color Bg      = new("171233"); // the singular menu background
    public static readonly Color BoardBg = new("0E0B22");
    public static readonly Color Grid    = new("262052");
    public static readonly Color Panel   = new("1D1840");
    public static readonly Color Border  = new("363075");
    public static readonly Color Text    = new("F1EEFF");
    public static readonly Color Dim     = new("8D86B8");
    public static readonly Color Cyan    = new("3BE8FF");
    public static readonly Color Magenta = new("FF3DE8");
    public static readonly Color Amber   = new("FFC53D");
    public static readonly Color Red     = new("FF4D6D");
    public static readonly Color Green   = new("57E389");
    public static readonly Color Blue    = new("4D7CFF");
    public static readonly Color Orange  = new("FF9440");
    public static readonly Color Purple  = new("C15CFF");
    public static readonly Color Yellow  = new("FFD52E");
}

public static class Ui
{
    static readonly Dictionary<int, Font> _fonts = new();
    static Theme _theme;

    public static Font F(int weight = 400)
    {
        if (!_fonts.TryGetValue(weight, out var f))
        {
            f = new SystemFont
            {
                FontNames = new[] { "Consolas", "Cascadia Mono", "Menlo", "DejaVu Sans Mono",
                                    "Noto Sans Mono", "Liberation Mono", "Ubuntu Mono", "Courier New", "monospace" },
                FontWeight = weight
            };
            _fonts[weight] = f;
        }
        return f;
    }

    public static Theme Theme()
    {
        if (_theme != null) return _theme;
        var t = new Theme { DefaultFont = F(), DefaultFontSize = 17 };
        t.SetColor("font_color", "Label", Pal.Text);

        StyleBoxFlat Btn(Color bg, Color border) { var s = new StyleBoxFlat { BgColor = bg, BorderColor = border }; s.SetBorderWidthAll(2); s.SetCornerRadiusAll(6); s.SetContentMarginAll(12); return s; }
        t.SetStylebox("normal",   "Button", Btn(Pal.Panel, Pal.Border));
        t.SetStylebox("hover",    "Button", Btn(new Color("262058"), Pal.Cyan));
        t.SetStylebox("pressed",  "Button", Btn(new Color("0E2B33"), Pal.Cyan));
        var focus = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = Pal.Amber };
        focus.SetBorderWidthAll(2); focus.SetCornerRadiusAll(6);
        t.SetStylebox("focus", "Button", focus);
        t.SetColor("font_color", "Button", Pal.Text);
        t.SetColor("font_hover_color", "Button", Pal.Cyan);
        t.SetColor("font_pressed_color", "Button", Pal.Cyan);
        t.SetFontSize("font_size", "Button", 19);

        var slider = new StyleBoxFlat { BgColor = Pal.Grid }; slider.SetCornerRadiusAll(3); slider.ContentMarginTop = 5; slider.ContentMarginBottom = 5;
        var fill = new StyleBoxFlat { BgColor = Pal.Cyan }; fill.SetCornerRadiusAll(3);
        var fillH = new StyleBoxFlat { BgColor = Pal.Magenta }; fillH.SetCornerRadiusAll(3);
        t.SetStylebox("slider", "HSlider", slider);
        t.SetStylebox("grabber_area", "HSlider", fill);
        t.SetStylebox("grabber_area_highlight", "HSlider", fillH);

        var pbg = new StyleBoxFlat { BgColor = Pal.Grid }; pbg.SetCornerRadiusAll(4);
        var pfill = new StyleBoxFlat { BgColor = Colors.White }; pfill.SetCornerRadiusAll(4);
        t.SetStylebox("background", "ProgressBar", pbg);
        t.SetStylebox("fill", "ProgressBar", pfill);
        _theme = t;
        return t;
    }

    public static ColorRect Full(Color c)
    {
        var r = new ColorRect { Color = c, MouseFilter = Control.MouseFilterEnum.Ignore };
        r.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return r;
    }

    public static Label L(string text, int size, Color? c = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", c ?? Pal.Text);
        return l;
    }

    public static Button B(string text, Vector2? min = null)
    {
        var b = new Button { Text = text };
        if (min.HasValue) b.CustomMinimumSize = min.Value;
        b.MouseEntered += () => App.I?.Sfx("ui_move", 0.5f);
        b.Pressed += () => App.I?.Sfx("ui_click");
        return b;
    }

    public static PanelContainer Panel(Color border, int pad = 16)
    {
        var sb = new StyleBoxFlat { BgColor = Pal.Panel, BorderColor = border };
        sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(8); sb.SetContentMarginAll(pad);
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", sb);
        return p;
    }

    // Live volume row shared by Settings and the pause menu.
    public static Control VolumeRow(string label, string key, float def)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        var name = L(label, 15, Pal.Dim); name.CustomMinimumSize = new Vector2(70, 0);
        var slider = new HSlider { MinValue = 0, MaxValue = 100, Step = 1, Value = App.I.GetFloat(key, def) * 100, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(160, 22) };
        var pct = L($"{slider.Value:0}%", 15, Pal.Cyan); pct.CustomMinimumSize = new Vector2(48, 0);
        slider.ValueChanged += v => { App.I.SetFloat(key, (float)v / 100f); App.I.ApplyVolumes(); pct.Text = $"{v:0}%"; };
        slider.DragEnded += changed => { if (key == "sfx_vol") App.I.Sfx("rotate"); };
        row.AddChild(name); row.AddChild(slider); row.AddChild(pct);
        return row;
    }

    public static Button MuteButton()
    {
        bool muted = App.I.GetBool("muted", false);
        var b = B(muted ? "♪ OFF" : "♪ ON", new Vector2(84, 36));
        b.FocusMode = Control.FocusModeEnum.None;
        b.AddThemeColorOverride("font_color", muted ? Pal.Red : Pal.Green);
        b.Pressed += () =>
        {
            bool m = !App.I.GetBool("muted", false);
            App.I.SetBool("muted", m); App.I.ApplyVolumes(); App.I.Save();
            b.Text = m ? "♪ OFF" : "♪ ON";
            b.AddThemeColorOverride("font_color", m ? Pal.Red : Pal.Green);
        };
        return b;
    }
}