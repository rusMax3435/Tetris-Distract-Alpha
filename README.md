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