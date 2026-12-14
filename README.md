# Game Prototypes

[![CI](https://github.com/miguelrg14/U_Game-Prototypes/actions/workflows/ci.yml/badge.svg)](https://github.com/miguelrg14/U_Game-Prototypes/actions/workflows/ci.yml)
[![Unity 6000.7.0f1](https://img.shields.io/badge/Unity-6000.7.0f1-black?logo=unity)](https://unity.com/releases/editor/archive)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Small complete games made in Unity (C#, URP), each one built around a single mechanic and finished: menus, difficulty, score and game over. All in one project, all started from one menu.

Each demo starts from an idea I studied elsewhere, often one of Sebastian Lague's Coding Adventures. I write it again from zero with my own architecture, tests and measurements, and add something the original does not have.

## Demos

| # | Technique | Demo | Status |
|---|-----------|------|--------|
| 01 | Complete game loop | First game | Planned |
| 02 | Spherical gravity | Tiny planet | Planned |
| 03 | Time management | Chore rush | Planned |
| 04 | 2.5D combat | Blade platformer | Planned |
| 05 | Underwater movement | Deep dive | Planned |

Every demo has a help panel (**H**), a settings panel on the right, and **Esc** to return to the menu.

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
Documentacion/                  Study notes for each demo (Spanish)
docs/media/                     Screenshots for this README
```

## References

- Sebastian Lague, [Coding Adventures](https://www.youtube.com/@SebastianLague) and [his repositories](https://github.com/SebLague): the starting ideas of several demos. No code from them is used.

All code and assets: Miguel Rodríguez Gallego, [MIT License](LICENSE).
