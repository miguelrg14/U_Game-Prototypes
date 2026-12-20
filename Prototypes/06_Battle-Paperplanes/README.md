# 06 · Battle Paperplanes (original prototype)

A 3D space shooter made at ESNE (2nd year): you fly a paper plane through a desk-sized galaxy of
staplers, erasers and pencils, shoot down waves of enemy ships and win at 15 kills. Three lives,
enemies that fire back at random intervals, a wave spawner, a start menu, and win and game over screens.

This folder keeps the prototype **as it was made**, as a separate Unity project (6000.7.0f1, built-in
input manager). It is not part of the main `Project/` yet; a rewrite with the shared framework of this
repository, tests and its own improvements is planned.

```
Project/      Unity project (scenes: MenuInicial, Game, Win, Game Over)
Documentos/   Game design document, asset sheet and flow diagram (Spanish)
```

## Not in the repository

Kept on disk but excluded by `.gitignore`:

- `Project/Assets/DeepSpaceSkyboxPack` and `Project/Assets/Inguz Media Studio` (Free 2D Impact FX): Unity Asset Store
  packs, whose licence does not allow redistributing their files. Import them from the Asset Store to open the scenes complete.
- `Project/Assets/Sound`: third-party sound effects and the music, Karl Casey, "Slasher" (White Bat Audio).
- `Recursos/`: the Blender and Substance Painter source files of the models (about 250 MB).

The paper plane, the enemy ship, the space station, the planet and the desk props are my own models.
