# Tetris Distract Alpha — v2 (Main Game Loop)

Godot 4.7.2 (.NET) · C#

Tetris Distract Alpha is an infinite arcade Tetris that fights back with random distractions.
This version contains: 7-bag randomizer, gravity, DAS movement, rotation with wall kicks, ghost piece,
soft/hard drop, lock delay, line-clear flash, scoring (100/300/500/800 × level,
+1 soft / +2 hard per cell), score-driven speed (level = 1 + score/1200),
game over on lockout/spawn block, pause menu, and a persistent high score
shown in the main menu (new records fully replace the old value).

## Controls
A/← D/→ move · S/↓ soft drop · SPACE hard drop · W/↑/X rotate CW · Z rotate CCW
ESC/P pause · R restart

## Run
Godot 4.7.2 (.NET) → Build → F5. No external assets required.

## Versions
- v1: menu / board / settings + audio  ← (Finished)
- v2: full Tetris loop, scoring, speed scaling, persistent high score (Current Version)
- v3: random distractions (inverted controls, noisy GIF takeover, 180° flip) (Planned)

## License
MIT — see LICENSE. All code and synthesized audio are original.
The Korobeiniki folk melody used for the music is public domain.
TETRIS® is a trademark of Tetris Holding; this is an unofficial,
non-commercial fan-made learning demo.