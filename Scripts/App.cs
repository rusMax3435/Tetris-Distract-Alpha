using Godot;
using System.Collections.Generic;

// Autoload (registered in project.godot). Basically saves itself across scenes or some shit like that idfk, I hate this Курсовая бро
// Contains: save file, audio buses + synthesized music/SFX and bleh, input map, navigation. My cock pictures (no).
public partial class App : Node
{
    public static App I;

    const string SavePath = "user://tda_save.cfg";
    readonly ConfigFile _cfg = new();

    Dictionary<string, AudioStreamWav> _sfx;
    AudioStreamPlayer _music;
    AudioStreamPlayer[] _pool;
    int _poolIndex, _musicBus, _sfxBus;
    bool _ducked;

    public AudioStream NoiseLoop { get; private set; }

    public override void _Ready()
    {
        I = this;
        _cfg.Load(SavePath); // missing file is fine, defaults are used

        EnsureBuses();
        _sfx = AudioSynth.BuildSfx();
        NoiseLoop = _sfx["noise"];
        LoadUserAudioOverrides();

        _music = new AudioStreamPlayer { Bus = "Music", Stream = _userMusic ?? (AudioStream)AudioSynth.BuildTheme() };
        AddChild(_music);

        _pool = new AudioStreamPlayer[12];
        for (int i = 0; i < _pool.Length; i++)
        {
            _pool[i] = new AudioStreamPlayer { Bus = "SFX" };
            AddChild(_pool[i]);
        }

        RegisterInput();
        ApplyVolumes();
        _music.Play();
    }

    // persistence (generic key/value, one section) 
    public float GetFloat(string k, float d) => (float)_cfg.GetValue("game", k, d).AsDouble();
    public int   GetInt(string k, int d)     => _cfg.GetValue("game", k, d).AsInt32();
    public bool  GetBool(string k, bool d)   => _cfg.GetValue("game", k, d).AsBool();
    public void  SetFloat(string k, float v) => _cfg.SetValue("game", k, v);
    public void  SetInt(string k, int v)     => _cfg.SetValue("game", k, v);
    public void  SetBool(string k, bool v)   => _cfg.SetValue("game", k, v);
    public void  Save() => _cfg.Save(SavePath);

    public void SubmitScore(int score)
    {
        if (score > GetInt("best_score", 0)) { SetInt("best_score", score); Save(); }
    }

    // ---------- audio ----------
    void EnsureBuses()
    {
        _musicBus = AudioServer.GetBusIndex("Music");
        if (_musicBus < 0) { AudioServer.AddBus(); _musicBus = AudioServer.BusCount - 1; AudioServer.SetBusName(_musicBus, "Music"); }
        _sfxBus = AudioServer.GetBusIndex("SFX");
        if (_sfxBus < 0) { AudioServer.AddBus(); _sfxBus = AudioServer.BusCount - 1; AudioServer.SetBusName(_sfxBus, "SFX"); }
    }

    public void ApplyVolumes()
    {
        float m = GetFloat("music_vol", 0.7f) * (_ducked ? 0.3f : 1.0f);
        float s = GetFloat("sfx_vol", 0.9f);
        AudioServer.SetBusVolumeDb(_musicBus, Mathf.LinearToDb(Mathf.Max(m, 0.0001f)));
        AudioServer.SetBusMute(_musicBus, m <= 0.001f);
        AudioServer.SetBusVolumeDb(_sfxBus, Mathf.LinearToDb(Mathf.Max(s, 0.0001f)));
        AudioServer.SetBusMute(_sfxBus, s <= 0.001f);
        AudioServer.SetBusMute(0, GetBool("muted", false)); // Master quick-mute
    }

    public void DuckMusic(bool on) { _ducked = on; ApplyVolumes(); }

    public void Sfx(string key, float vol = 1.0f)
    {
        if (!_sfx.TryGetValue(key, out var stream)) return;
        var p = _pool[_poolIndex++ % _pool.Length];
        p.Stream = stream;
        p.VolumeDb = Mathf.LinearToDb(vol);
        p.PitchScale = 0.97f + (float)GD.RandRange(0.0, 0.06);
        p.Play();
    }

AudioStream _userMusic;
    void LoadUserAudioOverrides()
    {
        foreach (string ext in new[] { "ogg", "wav", "mp3" })
        {
            string mp = $"res://Assets/Audio/music.{ext}";
            if (!FileAccess.FileExists(mp)) continue;
            try
            {
                var s = ResourceLoader.Load<AudioStream>(mp);
                if (s != null) { MakeLoop(s); _userMusic = s; return; }
            }
            catch { }
        }
    }

    public void LoadNoiseOverride()
    {
        foreach (string ext in new[] { "ogg", "wav", "mp3" })
        {
            string np = $"res://Assets/Audio/noise.{ext}";
            if (!FileAccess.FileExists(np)) continue;
            try
            {
                var s = ResourceLoader.Load<AudioStream>(np);
                if (s == null) continue;
                MakeLoop(s);          // handles ogg / mp3 / wav looping
                NoiseLoop = s;
                GD.Print($"[Chaos] noise override loaded: {np}");
                return;
            }
            catch { }
        }
    }

    static void MakeLoop(AudioStream s)
    {
        if (s is AudioStreamOggVorbis o) o.Loop = true;
        else if (s is AudioStreamMP3 m) m.Loop = true;
        else if (s is AudioStreamWav w) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopEnd = w.Data.Length / 2; }
    }

    // navigation
    public void GoTo(string scenePath) => GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, scenePath);
    public void ToMenu()     => GoTo("res://Scenes/MainMenu.tscn");
    public void ToGame()     => GoTo("res://Scenes/Game.tscn");
    public void ToSettings() => GoTo("res://Scenes/Settings.tscn");

    // input (registered once, before any scene loads)
    void RegisterInput()
    {
        Bind("move_left",   Key.A, Key.Left);
        Bind("move_right",  Key.D, Key.Right);
        Bind("soft_drop",   Key.S, Key.Down);
        Bind("hard_drop",   Key.Space);
        Bind("rotate_cw",   Key.W, Key.Up, Key.X);
        Bind("rotate_ccw",  Key.Z);
        Bind("pause",       Key.Escape, Key.P);
        Bind("restart",     Key.R);
        Bind("force_chaos", Key.F9);
    }

    static void Bind(string action, params Key[] keys)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        foreach (var k in keys)
            InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = k });
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Save();
    }
}