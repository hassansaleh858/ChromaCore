# Chroma Core

A 2D top-down arcade game made in Unity 6 (6000.6.2f1, URP).

You are the **CORE**, a cube that is always red, blue or green. Colored **SHARDS** fly in from the edges of the arena. Switch your color to match a SHARD to absorb it for a point. Touch a SHARD of a different color and you lose a life. Every 10 points the SHARDS spawn more often and fly faster. Lose all 3 lives and it's game over.

![Gameplay](Media/gameplay.gif)

## Controls

| Key | Action |
| --- | --- |
| WASD / Arrow keys | Move |
| Space | Switch color (red, blue, green) |
| Esc | Pause |

## Mechanics

1. **Color switching:** Space cycles the CORE through red, blue and green.
2. **Shard spawning:** SHARDS spawn at a random point on the arena edge with a random color and fly toward where the CORE was when they spawned.
3. **Absorbing:** touching a SHARD of the same color absorbs it for +1 point.
4. **Taking damage:** touching a SHARD of a different color costs 1 of 3 lives, followed by 1 second of invulnerability.
5. **Difficulty ramp:** every 10 points, SHARDS spawn more often and fly faster.
6. **Game over:** at 0 lives the game shows your score and high score. The high score is saved.

## Features

- Main menu with How to Play and Settings (volume, music, fullscreen)
- Pause menu (resume, restart, main menu, quit) that freezes gameplay, input and audio
- Game over screen with high score
- Bloom, vignette, chromatic aberration and lens distortion on hits, film grain
- Particle bursts, trails, camera shake, slow motion on game over
- All sound effects and music are synthesized in code (`AudioManager.cs`)

## Project layout

- `Assets/Scripts`: game code
- `Assets/Editor/ProjectSetup.cs`: creates the materials, textures and scenes, and makes the build (menu **Chroma Core**)
- `Assets/Scenes`: `MainMenu` and `Game`

## Building

Open the project in Unity 6000.6.2f1 and choose **Chroma Core > Build Windows**. The build goes to `Builds/Windows/ChromaCore.exe`.
