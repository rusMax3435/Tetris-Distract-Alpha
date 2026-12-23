# Tetris Distract Alpha — v3 (Final · Chaos Build)

Infinite arcade Tetris that gets faster as your score climbs — and randomly
distracts you. After a short grace period, one of three distractions strikes
every ~12–22s (faster at higher levels), each announced by a 1s warning:

1. CONTROLS INVERTED = left/right and rotation directions swap for 6s.
2. GIF = a ~55% opaque animated GIF OR loud TV static covers the
   screen for 4.5s (music ducks underneath).
3. WORLD UPSIDE-DOWN = the whole playfield smoothly flips 180° for 5s.

Extras: HUD chaos status + countdown, pause freezes everything, F9 forces an
event for testing, Settings toggle to disable distractions, game over instantly
restores the world.

## Assets (all optional)
- `Assets/Distraction/distraction.gif` — your GIF (exact name). No file = built-in
  procedural TV static. GIFs are decoded at runtime by Scripts/Chaos/GifDecoder.cs.
- `Assets/Audio/music.ogg` / `noise.ogg` — override synthesized music / static.
- When exporting: add `*.gif` to Export → Resources → non-resource file filters.

## Controls
A/← D/→ move · S/↓ soft · SPACE hard · W/↑/X CW · Z CCW · ESC/P pause · R restart · F9 test event

MIT — see LICENSE. All code/audio original; Korobeiniki melody is public domain.
TETRIS® is a trademark of Tetris Holding; unofficial non-commercial fan demo.

## RUN a game
1. Download game file and extract it
2. Open Godot.NET (USE .NET SDK 8+ VERSION SINCE IT SUPPORTS C#) - Import - Select the extracted folder
3. Press F5 to Build and play the game.

### Troubleshooting
- **Won't run / script errors:** you're using the non-.NET Godot build, or skipped the Build step.
- **No sound:** check the ♪ mute button and Settings → Music / SFX sliders.
- **Custom GIF not showing:** it must be a real GIF (not a renamed PNG) at the exact path above, inside the same project folder Godot opened. The Output panel prints `[Chaos] ...` lines telling you what loaded.
- `.godot/`, `bin/`, `obj/` are generated locally and are git-ignored.