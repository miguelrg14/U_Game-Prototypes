# Game Prototypes

[![CI](https://github.com/miguelrg14/U_Game-Prototypes/actions/workflows/ci.yml/badge.svg)](https://github.com/miguelrg14/U_Game-Prototypes/actions/workflows/ci.yml)
[![Unity 6000.7.0f1](https://img.shields.io/badge/Unity-6000.7.0f1-black?logo=unity)](https://unity.com/releases/editor/archive)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Small complete games made in Unity (C#, URP), each one built around a single mechanic and finished: menus, difficulty, score and game over. All in one project, all started from one menu.

Each demo starts from an idea I studied elsewhere, often one of Sebastian Lague's Coding Adventures. I write it again from zero with my own architecture, tests and measurements, and add something the original does not have.

## Demos

| # | Technique | Demo | Status |
|---|-----------|------|--------|
| 01 | Complete game loop · difficulty ramp · bot playtest | First game | ✅ |
| 02 | Spherical gravity | Tiny planet | Planned |
| 03 | Time management | Chore rush | Planned |
| 04 | 2.5D combat | Blade platformer | Planned |
| 05 | Underwater movement | Deep dive | Planned |

Every demo has a help panel (**H**), a settings panel on the right, and **Esc** to return to the menu.

## Screenshots

| **01 · First game** | **01 · Title** |
|---|---|
| ![The dodge game 21 seconds in, played by the bot: blocks fall, redder when faster, and the difficulty chart has climbed to 76 %](docs/media/01_first_game.png) | ![The title screen with the best score and the settings panel](docs/media/01_first_game_title.png) |

## Highlights

- **First game (01).** A dodge-the-blocks game with every part of a finished game: title, play, game over, again, and a best score kept in player prefs behind an interface, so the tests use memory instead. The rules run on a fixed 1/120 s step from a seed, so one seed and one set of inputs always replay the same game. Difficulty eases in over about 45 s: blocks come more often (0.75 s to 0.16 s) and fall faster (5 to 13 m/s). Passing a block within 25 cm scores a near miss. A bot that weighs each spot on the floor by the blocks about to land there plays the game, and measures it: standing still lasts about 6 s, the bot about 37 s (median of 10 seeds, 27–46 s), and at full difficulty it always loses.
- **Modular project.** Each demo is its own assembly (`.asmdef`) and namespace, depends only on `Prototypes.Shared`, and keeps its rules under `Scripts/Core` so the EditMode tests can play the game without a scene.

## Tests

| Assembly | What it checks |
|----------|----------------|
| `Prototypes.FirstGame.Tests` | The same seed and inputs replay the same game, another seed does not; the spawn interval only falls and the fall speed only rises, to their limits; a block on the player ends the run, a block 10 cm aside is dodged and counted as a near miss, one far away is only dodged; the best score is saved, a worse run does not lower it, and a new game reads it back; standing still loses within 20 s, the bot lasts over four times longer, and even the bot loses before ten minutes |

## How to run

1. Open the `Project/` folder with Unity Hub (Unity 6000.7.0f1).
2. Open `Assets/_Menu/Scenes/MainMenu.unity` and press Play.

## Adding a demo

1. Create `Assets/NN_Name/` with its own `.asmdef` that references `Prototypes.Shared`.
2. Put the logic in plain C# under `Scripts/Core`, so EditMode tests can run it without a scene.
3. Mark the MonoBehaviour that runs the demo with `[DemoScene("SceneName")]`.
4. Fill in its entry in `Assets/_Menu/Scripts/DemoCatalog.cs` with the scene name.
5. Run **Lab → Rebuild scenes and build settings**: it creates the scene and adds it to the build profile.

## Project structure

```
Project/                        Unity project
  Assets/
    _Menu/                      Main menu, demo catalog, help panel, navigation and editor setup
    _Shared/                    Code reused by every demo: skin, settings panel, charts, shape drawing, cameras, input
    01_FirstGame/               Dodge: a whole game loop with a difficulty ramp and a playtesting bot
Documentacion/                  Study notes for each demo (Spanish)
docs/media/                     Screenshots for this README
```

## References

- Sebastian Lague, [Coding Adventures](https://www.youtube.com/@SebastianLague) and [his repositories](https://github.com/SebLague): the starting ideas of several demos. No code from them is used.

All code and assets: Miguel Rodríguez Gallego, [MIT License](LICENSE).
