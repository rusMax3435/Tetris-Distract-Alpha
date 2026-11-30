using Godot;
using System;
using System.Collections.Generic;

// Full-screen, ~55% opaque animated overlay + loud looping static.
// Uses Assets/Distraction/distraction.gif if present, otherwise generates TV static.
// NOTE: sizes are set explicitly (not via anchors) because hidden controls
// never receive a layout pass — anchors alone left this node at 0x0.
public partial class ChaosOverlay : Control
{
    const string GifPath = "res://Assets/Distraction/distraction.gif";

    TextureRect _tex, _scan;
    Label _tag;
    AudioStreamPlayer _noise;
    readonly List<(ImageTexture tex, int ms)> _frames = new();
    int _fi;
    double _acc;
    bool _fallback;
    readonly Random _rng = new();

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;

        _tex = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = new Color(1, 1, 1, 0.55f) // "slightly transparent", per spec
        };
        AddChild(_tex);

        var scanImg = Image.CreateFromData(4, 4, false, Image.Format.Rgba8, ScanBytes());
        _scan = new TextureRect
        {
            Texture = ImageTexture.CreateFromImage(scanImg),
            StretchMode = TextureRect.StretchModeEnum.Tile,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_scan);

        _tag = Ui.L("SIGNAL LOST", 38, Pal.Magenta, HorizontalAlignment.Center);
        _tag.AddThemeConstantOverride("outline_size", 10);
        _tag.AddThemeColorOverride("font_outline_color", Colors.Black);
        _tag.VerticalAlignment = VerticalAlignment.Center;
        AddChild(_tag);

        _noise = new AudioStreamPlayer { Bus = "SFX" };
        AddChild(_noise);

        App.I.LoadNoiseOverride();
        LoadFrames();
    }

    static byte[] ScanBytes()
    {
        var b = new byte[4 * 4 * 4];
        for (int y = 2; y < 4; y++)
            for (int x = 0; x < 4; x++) { int i = (y * 4 + x) * 4; b[i + 3] = 60; }
        return b;
    }

    void LoadFrames()
    {
        try
        {
            if (FileAccess.FileExists(GifPath))
            {
                var bytes = FileAccess.GetFileAsBytes(GifPath);
                GD.Print($"[Chaos] gif found: {bytes.Length} bytes");
                var gif = GifDecoder.TryDecode(bytes);
                if (gif != null)
                {
                    foreach (var f in gif.Frames)
                    {
                        var img = Image.CreateFromData(gif.W, gif.H, false, Image.Format.Rgba8, f.Rgba);
                        if (gif.W > 640 || gif.H > 640)
                        {
                            float k = 640f / Mathf.Max(gif.W, gif.H);
                            img.Resize(Mathf.Max(1, (int)(gif.W * k)), Mathf.Max(1, (int)(gif.H * k)));
                        }
                        _frames.Add((ImageTexture.CreateFromImage(img), f.DelayMs));
                    }
                    _fallback = false;
                    _tex.TextureFilter = TextureFilterEnum.Linear;
                    _tag.Visible = false;
                    GD.Print($"[Chaos] GIF loaded: {_frames.Count} frames ({gif.W}x{gif.H})");
                    return;
                }
            }
            else GD.Print("[Chaos] no file at " + GifPath);
        }
        catch (Exception e) { GD.Print("[Chaos] gif exception: " + e.Message); }
        GD.Print("[Chaos] using built-in static");
        BuildStatic();
    }

    void BuildStatic()
    {
        _fallback = true;
        _tex.TextureFilter = TextureFilterEnum.Nearest;
        const int W = 192, H = 144;
        for (int f = 0; f < 12; f++)
        {
            var b = new byte[W * H * 4];
            int bandY = (f * 14) % H;
            bool mag = f % 2 == 0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = (y * W + x) * 4;
                    byte g = (byte)_rng.Next(25, 235);
                    bool inBand = y >= bandY && y < bandY + 20;
                    b[i]     = inBand && mag ? (byte)255 : g;
                    b[i + 1] = inBand ? (byte)(mag ? 61 : 232) : g;
                    b[i + 2] = inBand && !mag ? (byte)255 : (inBand ? (byte)232 : g);
                    b[i + 3] = 255;
                }
            _frames.Add((ImageTexture.CreateFromImage(Image.CreateFromData(W, H, false, Image.Format.Rgba8, b)), 83));
        }
    }

    // Explicit pixel sizing — immune to the hidden-control layout quirk.
    void ApplySize()
    {
        var s = GetViewport().GetVisibleRect().Size;
        SetAnchorsPreset(LayoutPreset.TopLeft);
        Position = Vector2.Zero;
        Size = s;
        _tex.SetAnchorsPreset(LayoutPreset.TopLeft);
        _tex.Position = Vector2.Zero;
        _tex.Size = s;
        _scan.SetAnchorsPreset(LayoutPreset.TopLeft);
        _scan.Position = Vector2.Zero;
        _scan.Size = s;
        _tag.SetAnchorsPreset(LayoutPreset.TopLeft);
        _tag.Position = Vector2.Zero;
        _tag.Size = s;
    }

    public void ShowOverlay()
    {
        var root = GetTree().CurrentScene;
        if (root != null && GetParent() != root)
        {
            GetParent()?.RemoveChild(this);
            root.AddChild(this);
        }
        ApplySize();
        ZIndex = 100;                      // draw above board, bg, everything
        Visible = true;
        _fi = 0; _acc = 0;
        if (_frames.Count > 0) _tex.Texture = _frames[0].tex;
        _noise.Stream = App.I.NoiseLoop;
        _noise.VolumeDb = -2;
        _noise.Play();
        GD.Print($"[Chaos] overlay ON size={Size} frames={_frames.Count}");
    }

    public void HideOverlay()
    {
        Visible = false;
        ZIndex = 0;
        _noise.Stop();
    }

    public void SetPaused(bool p)
    {
        _noise.StreamPaused = p;
        ZIndex = p ? -10 : 100; // paused: drop below UI so menus stay readable
    }

    // Driven manually by the manager so pausing freezes it perfectly.
    public void Advance(double dt)
    {
        if (!Visible || _frames.Count == 0) return;
        if (Size != GetViewport().GetVisibleRect().Size) ApplySize(); // window resized mid-event
        _acc += dt * 1000;
        while (_acc >= _frames[_fi].ms)
        {
            _acc -= _frames[_fi].ms;
            _fi = (_fi + 1) % _frames.Count;
            _tex.Texture = _frames[_fi].tex;
        }
        _tex.Position = new Vector2((float)GD.RandRange(-5, 5), (float)GD.RandRange(-5, 5));
        if (_fallback) _tag.Modulate = new Color(1, 1, 1, (float)GD.RandRange(0.35, 1.0));
    }
}