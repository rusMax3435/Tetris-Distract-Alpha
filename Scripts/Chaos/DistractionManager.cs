using Godot;
using System;

// Random distraction scheduler. One event at a time:
// 1s warning telegraph → active window → recovery. All timing is delta-driven,
// so the pause menu freezes everything cleanly.
public partial class DistractionManager : Node
{
    public enum Phase { Idle, Warn, Active }

    static readonly string[] Titles = { "CONTROLS INVERTED", "ELEPHANT GREEN SCREEN EFFECT", "SCREEN UPSIDE-DOWN" };
    static readonly string[] Hints  = { "LEFT AND RIGHT AND ROTATION WILL SWAP, suck it", "ADDRESS ME", "NWOD-EDISPU NEERCS" };
    static readonly float[] Durations = { 6.0f, 4.5f, 5.0f };
    static readonly Color[] EventColors = { Pal.Magenta, Pal.Cyan, Pal.Amber };

    Control _gameLayer;
    VBoxContainer _chipSlot;
    Label _chipLabel, _bannerTitle, _bannerSub;
    Control _banner;
    ProgressBar _chipBar;
    ChaosOverlay _overlay;
    Action<string, Color> _toast;

    Phase _phase = Phase.Idle;
    int _type, _last = -1;
    float _t, _next, _nextMax, _clock;
    bool _paused;
    readonly Random _rng = new();

    public bool Inverted => _phase == Phase.Active && _type == 0;
    public bool Enabled => App.I.GetBool("distractions", true);

    public Color BorderColor
    {
        get
        {
            if (_phase != Phase.Active) return Pal.Cyan;
            float k = 0.7f + 0.3f * Mathf.Sin(_clock * 10);
            var c = EventColors[_type];
            return new Color(c.R * k, c.G * k, c.B * k, 1);
        }
    }

    public void Init(Control gameLayer, Control chaosLayer, VBoxContainer chipSlot, Action<string, Color> toast)
    {
        _gameLayer = gameLayer;
        _chipSlot = chipSlot;
        _toast = toast;

        _overlay = new ChaosOverlay();
        chaosLayer.AddChild(_overlay);

        // warning banner (unrotated layer → always readable)
        var wrap = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        wrap.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        wrap.OffsetTop = 12; wrap.OffsetBottom = 84;
        chaosLayer.AddChild(wrap);
        _banner = Ui.Panel(Pal.Amber, 10);
        var bc = new VBoxContainer();
        bc.AddThemeConstantOverride("separation", 2);
        _bannerTitle = Ui.L(" ArdRESS E ", 19, Pal.Amber, HorizontalAlignment.Center);
        _bannerSub = Ui.L("", 12, Pal.Text, HorizontalAlignment.Center);
        bc.AddChild(_bannerTitle); bc.AddChild(_bannerSub);
        _banner.AddChild(bc);
        _banner.Visible = false;
        wrap.AddChild(_banner);

        // HUD status chip
        _chipLabel = Ui.L("CHAOS: Chaotic", 12, Pal.Dim);
        _chipBar = new ProgressBar { MinValue = 0, MaxValue = 1, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8), Modulate = Pal.Magenta };
        _chipSlot.AddChild(_chipLabel);
        _chipSlot.AddChild(_chipBar);

        _next = (float)GD.RandRange(16.0, 26.0); // opening grace period
        _nextMax = _next;
    }

    public void Tick(float dt, int level)
    {
        _clock += dt;
        if (!Enabled)
        {
            if (_phase != Phase.Idle) Cancel();
            _chipLabel.Text = "CHAOS: COWARD";
            _chipLabel.AddThemeColorOverride("font_color", Pal.Dim);
            _chipBar.Value = 0;
            return;
        }
        if (_paused) return;

        switch (_phase)
        {
            case Phase.Idle:
                _next -= dt;
                _chipLabel.Text = "CHAOS: Chaotic";
                _chipLabel.AddThemeColorOverride("font_color", Pal.Dim);
                _chipBar.Modulate = Pal.Magenta;
                _chipBar.Value = _nextMax > 0 ? 1 - _next / _nextMax : 0;
                if (_next <= 0)
                {
                    do { _type = _rng.Next(3); } while (_type == _last && _rng.NextDouble() < 0.8);
                    _phase = Phase.Warn; _t = 1.0f;
                    _bannerSub.Text = Hints[_type];
                    _banner.Visible = true;
                    App.I.Sfx("warning");
                    _chipLabel.Text = "hello";
                    _chipLabel.AddThemeColorOverride("font_color", Pal.Amber);
                    _chipBar.Modulate = Pal.Amber;
                    _chipBar.Value = 1;
                }
                break;

            case Phase.Warn:
                _t -= dt;
                _banner.Modulate = new Color(1, 1, 1, 0.55f + 0.45f * Mathf.Sin(_clock * 22));
                if (_t <= 0)
                {
                    _banner.Visible = false;
                    _phase = Phase.Active;
                    _t = Durations[_type];
                    _last = _type;
                    _toast(Titles[_type] + "!", EventColors[_type]);
                    if (_type == 0) App.I.Sfx("invert");
                    else if (_type == 1) { _overlay.ShowOverlay(); App.I.Sfx("ui_click"); App.I.DuckMusic(true); }
                    else App.I.Sfx("tilt");
                }
                break;

            case Phase.Active:
                _t -= dt;
                float remaining = Mathf.Max(_t, 0);
                _chipLabel.Text = $"{Titles[_type]}  {remaining:0.0}s";
                _chipLabel.AddThemeColorOverride("font_color", EventColors[_type]);
                _chipBar.Modulate = EventColors[_type];
                _chipBar.Value = remaining / Durations[_type];

                if (_type == 1) _overlay.Advance(dt);
                else if (_type == 2)
                {
                    float elapsed = Durations[2] - _t;
                    float a = elapsed < 0.6f ? Mathf.SmoothStep(0, 1, elapsed / 0.6f)
                            : _t < 0.6f ? Mathf.SmoothStep(0, 1, _t / 0.6f) : 1f;
                    _gameLayer.PivotOffset = _gameLayer.Size / 2;
                    _gameLayer.RotationDegrees = 180f * a;
                }

                if (_t <= 0) EndEvent(level);
                break;
        }
    }

    void EndEvent(int level)
    {
        if (_type == 1) { _overlay.HideOverlay(); App.I.DuckMusic(false); }
        if (_type == 2) _gameLayer.RotationDegrees = 0;
        _phase = Phase.Idle;
        float scale = Mathf.Max(0.55f, 1f - 0.04f * (level - 1)); // chaos ramps with level too
        _next = Mathf.Max(7f, (float)GD.RandRange(12.0, 22.0) * scale);
        _nextMax = _next;
    }

    public void Force() { if (Enabled && _phase == Phase.Idle) _next = 0; }

    public void SetPaused(bool p)
    {
        _paused = p;
        _overlay?.SetPaused(p);
    }

    public void Cancel()
    {
        _phase = Phase.Idle;
        _gameLayer.RotationDegrees = 0;
        _overlay?.HideOverlay();
        if (_banner != null) _banner.Visible = false;
        App.I.DuckMusic(false);
        if (_chipLabel != null) { _chipLabel.Text = "CHAOS: Chaotic"; _chipBar.Value = 0; }
    }
}