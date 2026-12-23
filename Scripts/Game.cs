using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Game : Control
{
    enum St { Play, Clear, Over }

    readonly BoardModel _board = new();
    readonly List<int> _queue = new();
    readonly Random _rng = new();
    int _type, _rot, _x, _y, _ghostY;
    St _st = St.Play;
    bool _paused;
    double _grav, _lockT, _clearT, _dasT, _arrT, _toastT;
    int _dasDir, _lockResets;
    List<int> _clearing = new();
    int _score, _lines, _level = 1, _startBest;
    float _shake;

    Control _gameLayer, _pauseOv, _overOv;
    BoardView _view;
    readonly PiecePreview[] _next = new PiecePreview[3];
    Label _scoreL, _bestL, _levelL, _linesL, _speedL, _toastL;
    Label _overScore, _overBest, _overLines, _overLevel, _overRecord;

    DistractionManager _chaos; // v3

    double GravitySec => Math.Max(0.06, 0.8 * Math.Pow(0.85, _level - 1));
    Vector2I[] CurCells => Tetrominoes.Cells[_type][_rot];
    bool Can(int x, int y, int rot) => _board.CanPlace(Tetrominoes.Cells[_type][rot], x, y);

    public override void _Ready()
    {
        Theme = Ui.Theme();
        _startBest = App.I.GetInt("best_score", 0);
        AddChild(Ui.Full(Pal.Bg)); // static bg UNDER the rotating layer → no corner gaps mid-flip

        _gameLayer = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _gameLayer.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_gameLayer);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        _gameLayer.AddChild(center);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 26);
        center.AddChild(row);

        _view = new BoardView { Model = _board };
        row.AddChild(_view);

        var panel = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        panel.AddThemeConstantOverride("separation", 6);
        row.AddChild(panel);

        panel.AddChild(Ui.L("SCORE", 12, Pal.Dim));
        _scoreL = Ui.L("0", 32, Pal.Amber); panel.AddChild(_scoreL);
        panel.AddChild(Ui.L("BEST", 12, Pal.Dim));
        _bestL = Ui.L(_startBest.ToString("N0"), 17, Pal.Text); panel.AddChild(_bestL);
        panel.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        _levelL = Ui.L("LEVEL 1", 20, Pal.Cyan); panel.AddChild(_levelL);
        _linesL = Ui.L("LINES 0", 15, Pal.Text); panel.AddChild(_linesL);
        _speedL = Ui.L("", 12, Pal.Dim); panel.AddChild(_speedL);
        panel.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        panel.AddChild(Ui.L("NEXT", 12, Pal.Dim));
        for (int i = 0; i < 3; i++)
        {
            var p = Ui.Panel(Pal.Border, 6);
            _next[i] = new PiecePreview();
            p.AddChild(_next[i]);
            panel.AddChild(p);
        }

        // v3: chaos status chip slot (filled by the manager)
        var chipSlot = new VBoxContainer();
        chipSlot.AddThemeConstantOverride("separation", 4);
        chipSlot.CustomMinimumSize = new Vector2(0, 34);
        panel.AddChild(chipSlot);

        panel.AddChild(Ui.L("A D move · W rotate (R) · Z rotate (L)· S soft land\n · SPACE hard · ESC pause\nF9 force a distraction (test)", 12, Pal.Dim));

        var title = Ui.L("TETRIS DISTRACT ALPHA", 14, Pal.Dim);
        title.SetAnchorsPreset(LayoutPreset.TopLeft);
        title.OffsetLeft = 16; title.OffsetTop = 16;
        _gameLayer.AddChild(title);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        buttons.SetAnchorsPreset(LayoutPreset.TopRight);
        buttons.OffsetLeft = -220; buttons.OffsetRight = -14; buttons.OffsetTop = 12; buttons.OffsetBottom = 48;
        AddChild(buttons);
        buttons.AddChild(Ui.MuteButton());
        var pauseBtn = Ui.B("PAUSE", new Vector2(96, 36));
        pauseBtn.FocusMode = FocusModeEnum.None;
        pauseBtn.Pressed += TogglePause;
        buttons.AddChild(pauseBtn);

        // v3: unrotated layer for the GIF overlay + warning banner,
        // added BEFORE toast/pause/game-over so menus always sit on top.
        var chaosLayer = new Control { MouseFilter = MouseFilterEnum.Ignore };
        chaosLayer.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(chaosLayer);

        var toastWrap = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        toastWrap.SetAnchorsPreset(LayoutPreset.TopWide);
        toastWrap.OffsetTop = 88; toastWrap.OffsetBottom = 130;
        AddChild(toastWrap);
        _toastL = Ui.L("", 24, Pal.Cyan, HorizontalAlignment.Center);
        _toastL.Modulate = new Color(1, 1, 1, 0);
        toastWrap.AddChild(_toastL);

        BuildPauseOverlay();
        BuildOverOverlay();

        // v3: chaos engine
        _chaos = new DistractionManager();
        AddChild(_chaos);
        _chaos.Init(_gameLayer, chaosLayer, chipSlot, Toast);

        SpawnNext();
        UpdateHud();
    }

    void BuildPauseOverlay()
    {
        _pauseOv = Ui.Full(new Color(0, 0, 0, 0.62f));
        _pauseOv.MouseFilter = MouseFilterEnum.Stop;
        _pauseOv.Visible = false;
        AddChild(_pauseOv);
        var c = new CenterContainer(); c.SetAnchorsPreset(LayoutPreset.FullRect);
        _pauseOv.AddChild(c);
        var p = Ui.Panel(Pal.Cyan, 24); p.CustomMinimumSize = new Vector2(420, 0); c.AddChild(p);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 14); p.AddChild(col);
        col.AddChild(Ui.L("PAUSED", 28, Pal.Cyan));
        col.AddChild(Ui.VolumeRow("Music", "music_vol", 0.7f));
        col.AddChild(Ui.VolumeRow("SFX", "sfx_vol", 0.9f));
        col.AddChild(Ui.L("Distractions are frozen while paused btw.", 12, Pal.Dim));
        var resume = Ui.B("RESUME  (ESC)", new Vector2(0, 46)); resume.FocusMode = FocusModeEnum.None;
        resume.Pressed += TogglePause; col.AddChild(resume);
        var restart = Ui.B("RESTART  (R)", new Vector2(0, 42)); restart.FocusMode = FocusModeEnum.None;
        restart.Pressed += Restart; col.AddChild(restart);
        var menu = Ui.B("MAIN MENU", new Vector2(0, 42)); menu.FocusMode = FocusModeEnum.None;
        menu.Pressed += () => App.I.ToMenu(); col.AddChild(menu);
    }

    void BuildOverOverlay()
    {
        _overOv = Ui.Full(new Color(0, 0, 0, 0.7f));
        _overOv.MouseFilter = MouseFilterEnum.Stop;
        _overOv.Visible = false;
        AddChild(_overOv);
        var c = new CenterContainer(); c.SetAnchorsPreset(LayoutPreset.FullRect);
        _overOv.AddChild(c);
        var p = Ui.Panel(Pal.Red, 24); p.CustomMinimumSize = new Vector2(420, 0); c.AddChild(p);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 12); p.AddChild(col);
        col.AddChild(Ui.L("GAME OVER", 34, Pal.Red));
        _overRecord = Ui.L(" NEW RECORD! ", 20, Pal.Amber); _overRecord.Visible = false; col.AddChild(_overRecord);
        _overScore = Ui.L("", 22, Pal.Text); col.AddChild(_overScore);
        _overBest = Ui.L("", 16, Pal.Dim); col.AddChild(_overBest);
        _overLines = Ui.L("", 16, Pal.Text); col.AddChild(_overLines);
        _overLevel = Ui.L("", 16, Pal.Cyan); col.AddChild(_overLevel);
        var retry = Ui.B("RETRY  (R)", new Vector2(0, 48)); retry.FocusMode = FocusModeEnum.None;
        retry.Pressed += Restart; col.AddChild(retry);
        var menu = Ui.B("MAIN MENU  (ESC)", new Vector2(0, 44)); menu.FocusMode = FocusModeEnum.None;
        menu.Pressed += () => App.I.ToMenu(); col.AddChild(menu);
    }

    public override void _Process(double dd)
    {
        float dt = (float)dd;

        _gameLayer.PivotOffset = _gameLayer.Size / 2; // v3: rotation pivot stays centered

        _shake = Mathf.Max(0, _shake - dt * 30);
        _view.ShakeOffset = _shake > 0
            ? new Vector2((float)GD.RandRange(-_shake, _shake), (float)GD.RandRange(-_shake, _shake))
            : Vector2.Zero;

        if (_toastT > 0) { _toastT -= dt; _toastL.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_toastT / 0.4f, 0, 1)); }

        if (_st == St.Over)
        {
            if (Input.IsActionJustPressed("restart")) Restart();
            if (Input.IsActionJustPressed("pause")) App.I.ToMenu();
            _view.Refresh();
            return;
        }

        if (Input.IsActionJustPressed("pause")) TogglePause();
        if (_paused)
        {
            if (Input.IsActionJustPressed("restart")) Restart();
            _view.Refresh();
            return;
        }

        // v3: advance chaos + test key + reactive board border
        _chaos.Tick(dt, _level);
        if (Input.IsActionJustPressed("force_chaos")) _chaos.Force();
        _view.Border = _chaos.BorderColor;

        if (_st == St.Clear)
        {
            _clearT += dt;
            _view.FlashT = Mathf.Clamp(1 - (float)(_clearT / 0.2), 0, 1);
            if (_clearT >= 0.2)
            {
                _board.Collapse(_clearing);
                int n = _clearing.Count;
                _lines += n;
                AddScore(new[] { 0, 100, 300, 500, 800 }[n] * _level);
                RecomputeLevel();
                _view.FlashRows = new List<int>();
                _clearing = new List<int>();
                _st = St.Play;
                SpawnNext();
            }
            SyncView(); _view.Refresh(); UpdateHud();
            return;
        }

        HandleInput(dt);
        HandleGravity(dt);
        UpdateGhost();
        SyncView(); _view.Refresh(); UpdateHud();
    }

    void HandleInput(float dt)
    {
        bool inv = _chaos.Inverted; // v3: distraction #1 — inverted controls

        int dir = (Input.IsActionPressed("move_right") ? 1 : 0) - (Input.IsActionPressed("move_left") ? 1 : 0);
        if (inv) dir = -dir;

        if (dir != _dasDir)
        {
            _dasDir = dir; _dasT = 0; _arrT = 0;
            if (dir != 0) TryMove(dir);
        }
        else if (dir != 0)
        {
            _dasT += dt;
            if (_dasT >= 0.16)
            {
                _arrT += dt;
                while (_arrT >= 0.045) { _arrT -= 0.045; TryMove(dir); }
            }
        }

        bool cw = Input.IsActionJustPressed("rotate_cw");
        bool ccw = Input.IsActionJustPressed("rotate_ccw");
        if (inv) (cw, ccw) = (ccw, cw);
        if (cw) TryRotate(1);
        if (ccw) TryRotate(-1);

        if (Input.IsActionJustPressed("hard_drop"))
        {
            AddScore(2 * (_ghostY - _y));
            _y = _ghostY;
            LockPiece(true);
        }
    }

    void HandleGravity(float dt)
    {
        if (_st != St.Play) return;
        bool soft = Input.IsActionPressed("soft_drop");
        double interval = soft ? Math.Min(0.035, GravitySec) : GravitySec;
        _grav += dt;
        int guard = 0;
        while (_grav >= interval && guard++ < 24)
        {
            _grav -= interval;
            if (Can(_x, _y + 1, _rot))
            {
                _y++;
                if (soft) AddScore(1);
                _lockT = 0;
            }
            else break;
        }
        if (!Can(_x, _y + 1, _rot))
        {
            _lockT += dt;
            if (_lockT >= 0.45) LockPiece(false);
        }
        else _lockT = 0;
    }

    void TryMove(int dx)
    {
        if (_st != St.Play || !Can(_x + dx, _y, _rot)) return;
        _x += dx;
        App.I.Sfx("move", 0.7f);
        ResetLockIfGrounded();
        UpdateGhost();
    }

    void TryRotate(int dir)
    {
        if (_st != St.Play) return;
        int nr = (_rot + dir + 4) % 4;
        var kicks = _type == 1 ? new[] { Vector2I.Zero } : Tetrominoes.Kicks;
        foreach (var k in kicks)
        {
            if (Can(_x + k.X, _y + k.Y, nr))
            {
                _x += k.X; _y += k.Y; _rot = nr;
                App.I.Sfx("rotate");
                ResetLockIfGrounded();
                UpdateGhost();
                return;
            }
        }
    }

    void ResetLockIfGrounded()
    {
        if (!Can(_x, _y + 1, _rot) && _lockResets < 10) { _lockT = 0; _lockResets++; }
    }

    void LockPiece(bool hard)
    {
        _board.Lock(CurCells, _x, _y, _type);
        if (hard) { _shake = 6; App.I.Sfx("hard"); } else App.I.Sfx("lock");

        if (_board.AnyAboveHidden()) { DoGameOver(); return; }

        var full = _board.FullRows();
        if (full.Count > 0)
        {
            _st = St.Clear; _clearT = 0; _clearing = full;
            _view.FlashRows = full; _view.FlashT = 1;
            _view.ShowCurrent = false;
            if (full.Count == 4) { App.I.Sfx("tetris"); Toast("TETRIS!", Pal.Amber); _shake = 9; }
            else App.I.Sfx("clear");
        }
        else SpawnNext();
    }

    void SpawnNext()
    {
        RefillQueue();
        _type = _queue[0]; _queue.RemoveAt(0);
        _rot = 0; _x = Tetrominoes.SpawnX[_type]; _y = 0;
        _grav = 0; _lockT = 0; _lockResets = 0;
        RefillQueue();
        for (int i = 0; i < 3; i++) _next[i].Set(_queue[i]);
        if (!Can(_x, _y, _rot)) { DoGameOver(); return; }
        _view.ShowCurrent = true;
        UpdateGhost();
    }

    void RefillQueue()
    {
        if (_queue.Count < 7)
            _queue.AddRange(Enumerable.Range(0, 7).OrderBy(_ => _rng.Next()));
    }

    void UpdateGhost()
    {
        int gy = _y;
        while (Can(_x, gy + 1, _rot)) gy++;
        _ghostY = gy;
    }

    void AddScore(int n) => _score += n;

    void RecomputeLevel()
    {
        int nl = 1 + _score / 1200;
        if (nl > _level)
        {
            _level = nl;
            App.I.Sfx("level");
            Toast($"LEVEL {_level} — SPEED UP", Pal.Cyan);
        }
    }

    void DoGameOver()
    {
        _st = St.Over;
        _chaos.Cancel(); // v3: instantly restore the world, stop noise
        _view.ShowCurrent = false;
        _view.Border = Pal.Cyan;
        _shake = 10;
        App.I.Sfx("over");
        App.I.SubmitScore(_score);
        _overScore.Text = $"SCORE   {_score.ToString("N0")}";
        _overBest.Text = $"BEST    {App.I.GetInt("best_score", 0).ToString("N0")}";
        _overLines.Text = $"LINES   {_lines}";
        _overLevel.Text = $"LEVEL   {_level}";
        _overRecord.Visible = _score > _startBest && _score > 0;
        _overOv.Visible = true;
    }

    void TogglePause()
    {
        if (_st == St.Over) return;
        _paused = !_paused;
        _pauseOv.Visible = _paused;
        _chaos.SetPaused(_paused); // v3: freezes timers + pauses the static noise
    }

    void Restart() => GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);

    void Toast(string text, Color c)
    {
        _toastL.Text = text;
        _toastL.AddThemeColorOverride("font_color", c);
        _toastT = 1.6;
    }

    void SyncView()
    {
        _view.CurType = _type; _view.CurRot = _rot;
        _view.CurX = _x; _view.CurY = _y; _view.GhostY = _ghostY;
    }

    void UpdateHud()
    {
        _scoreL.Text = _score.ToString("N0");
        bool newBest = _score > _startBest && _score > 0;
        _bestL.Text = newBest ? $"★ {_score.ToString("N0")}" : App.I.GetInt("best_score", 0).ToString("N0");
        _bestL.AddThemeColorOverride("font_color", newBest ? Pal.Amber : Pal.Text);
        _levelL.Text = $"LEVEL {_level}";
        _linesL.Text = $"LINES {_lines}";
        _speedL.Text = $"{(1 / GravitySec):0.0} rows/s";
    }

    public override void _ExitTree()
    {
        App.I?.DuckMusic(false);
        App.I?.SubmitScore(_score);
        App.I?.Save();
    }
}