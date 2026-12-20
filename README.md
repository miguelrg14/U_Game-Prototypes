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
| 02 | Spherical gravity · great circles · 1/r² jumps | Tiny planet | ✅ |
| 03 | Time management · BFS paths · scheduling policies measured | Chore rush | ✅ |
| 04 | 2.5D combat · tile collisions · coyote time · attack frames | Blade platformer | ✅ |
| 05 | Momentum · quadratic drag · ballast · currents · air | Deep dive | ✅ |
| 06 | Wave spawner · closed-form flight paths · dodging bot | Paperplanes | ✅ |
| 07 | Grip limit · racing line · braking points · AI drivers | Racing | ✅ |
| 08 | RTS: harvesting queue · vision matrix · unit state machines · AI commander | Skirmish | ✅ |

## Earlier prototypes

Games I made before this project. Demos 06 to 08 rebuild their ideas from zero; the originals stay as they were:

| # | Prototype | What it shows | Where |
|---|-----------|---------------|-------|
| — | Battle Paperplanes | 3D space shooter made at ESNE: a paper plane against waves of enemy ships that fire back. Demo 06 rebuilds it | [`Prototypes/06_Battle-Paperplanes`](Prototypes/06_Battle-Paperplanes), the practice version as it was made; the full game is a separate project |
| — | Unity Lab: Racing and RTS | WheelCollider cars with AI drivers and online races against a .NET 8 server; an RTS with box selection, state machines, a vision matrix and an AI commander. Demos 07 and 08 rebuild them | Its own repository, [Unity-Lab](https://github.com/miguelrg14/Unity-Lab) ([play it](https://miguelrg14.github.io/Unity-Lab/)) |

Every demo has a help panel (**H**), a settings panel on the right, and **Esc** to return to the menu.

## Screenshots

| **01 · First game** | **01 · Title** |
|---|---|
| ![The dodge game 21 seconds in, played by the bot: blocks fall, redder when faster, and the difficulty chart has climbed to 76 %](docs/media/01_first_game.png) | ![The title screen with the best score and the settings panel](docs/media/01_first_game_title.png) |
| **02 · Tiny planet** | **03 · Chore rush** |
| ![A small green planet with trees and rocks; the player stands on a red mark where a comet is about to land](docs/media/02_tiny_planet.png) | ![A floor plan of six rooms with six stations; chores show a time bar over the station, and the scheduler walks the player to the next one](docs/media/03_chore_rush.png) |
| **04 · Blade platformer** | **05 · Deep dive** |
| ![A blue figure with a sword jumping over a strip of red spikes on a green ledge, a charger waiting ahead, towers in the background](docs/media/04_blade_platformer.png) | ![A diver gliding over a rolling seabed with pearls and pink jellyfish, a trail of bubbles behind and the air bar at the top](docs/media/05_deep_dive.png) |
| **06 · Paperplanes** | **07 · Racing** |
| ![A white paper plane at the bottom of a desk page firing up at dark enemy planes in wave 3, two of them exploding in orange bursts](docs/media/06_paperplanes.png) | ![Four cars through an S-bend on a red and white kerbed track, skid marks where they reached the grip limit, standings and sideways load in the panel](docs/media/07_racing.png) |
| **08 · Skirmish** | |
| ![Blue artillery shelling the red base from range while blue workers mine crystals at home; the enemy commander's plan reads defending the base](docs/media/08_skirmish.png) | |

## Highlights

- **First game (01).** A dodge-the-blocks game with every part of a finished game: title, play, game over, again, and a best score kept in player prefs behind an interface, so the tests use memory instead. The rules run on a fixed 1/120 s step from a seed, so one seed and one set of inputs always replay the same game. Difficulty eases in over about 45 s: blocks come more often (0.75 s to 0.16 s) and fall faster (5 to 13 m/s). Passing a block within 25 cm scores a near miss. A bot that weighs each spot on the floor by the blocks about to land there plays the game, and measures it: standing still lasts about 6 s, the bot about 37 s (median of 10 seeds, 27–46 s), and at full difficulty it always loses.
- **Tiny planet (02).** A planet 6 m in radius. On the ground the player moves by rotating about the planet's centre, and the heading rotates with it, so walking straight ahead follows a great circle and comes back to the start facing the same way (37.7 m, 7.5 s). In the air, gravity points at the centre and weakens as 1/r², integrated with velocity Verlet: plain semi-implicit Euler lost 3 % of a jump's height. A jump at 8 m/s rises 2.18 m where constant gravity would give 1.6 m, and the jump slider stops below the escape speed √(2 g R) = 15.5 m/s. Comets mark the spot they will hit with a growing red disc. Half aim near the player, and one is due every 2.2 s, falling to 0.6 s. A bot that walks to safe crystals and flees marks lasts the full 5 minutes in all six test seeds; standing still lasts about 17 s.
- **Chore rush (03).** A floor plan of six rooms with six stations. Chores appear at free stations with a deadline of 14–22 s and 1.5–3.5 s of work, more often as the day goes on. The player walks there, by click or number key, along paths from a breadth-first search done once per station, and works by standing on it. Five missed chores end the day. Four scheduling policies can play it, and 12 seeded days measure them in chores done: nearest 18.1, earliest deadline 10.3, least slack 14.9, and the nearest chore that can still be finished 18.3. Once there is more to do than time, chasing the earliest deadline is the worst choice, because it walks to chores that are already lost.
- **Blade platformer (04).** A tile-based controller that moves on one axis at a time and backs off to the tile edge, drawn as 3D blocks with towers behind for depth. Jumps are sized by height (3.2 m, so v = √(2 g h)) and integrated exactly for constant gravity. Letting go early triples gravity, and the test checks a short hop against its formula. Coyote time (100 ms), a jump buffer (120 ms), one air dash with no gravity and no damage. The sword swing has 50 ms of wind-up, 100 ms of hits and 180 ms of recovery, and hits each enemy once per swing. The three enemies are a walker that turns at ledges, a charger that shakes before it rushes, and a hopper. The course is built from a ground profile so every step and gap is within a jump, and a bot finishes it in 12.4 s.
- **Deep dive (05).** A diver with momentum: thrust against drag k·v + c·v², measured against the water, so in the band of current an idle diver drifts at the current's speed. Drag is integrated implicitly so it stays stable at speed. The ballast floats or sinks the diver; neutral ballast holds a depth. Top speed is the root of T = k v + c v² (3.73 m/s), and coasting stops over ln((k + c v₀)/(k + c v₁))/c, both checked by tests. There are 40 s of air, refilled only at the surface, jellyfish that sting and cost air, and pearls worth more the deeper they lie. A bot that keeps enough air to swim back up with a margin never runs out in four 3-minute dives.
- **Paperplanes (06).** A vertical shooter over a desk. A spawner works through six waves as a small state machine: it counts down, sends the planes one at a time, then waits until each one is shot down or gone. Gliders fly straight, weavers swing on a sine, and bombers drop to a patrol line, take six hits and aim at the player. Every flight path is a closed-form function of its age, so nothing drifts. Three lives, 1.6 s of safety after a hit. A bot follows each of eleven moves for half a second against every shot and path, takes the safest, and wins with every seed tested.
- **Racing (07).** Top-down cars on a Catmull-Rom circuit: a bicycle model with a grip limit of 13 m/s² (1.33 g). Past it the car runs wide instead of turning tighter. Top speed, 31.1 m/s, is where the engine meets rolling and air drag. Lap distance is unwrapped into one continuous number, so only driving forward counts. The AI drivers aim a little ahead on their lane and brake for the tightest corner within 120 m with v ≤ √(v_corner² + 2·a·d). Five whiskers steer them away from grass and cars, and the more skilled driver wins.
- **Skirmish (08).** A small RTS on an 80 × 50 m map: workers carry crystals home, two at a time per crystal with a first-come queue for the rest; soldiers fight hand to hand; artillery shells from 3.5 to 10 m with splash and backs off when too close. A vision matrix measures each pair of enemies once for both sides and reports who comes into and goes out of sight. Units run small state machines on their orders, and an AI commander builds an economy, then an army, and attacks when it is big enough, defending when the enemy comes near. Box selection, right-click orders, and an autopilot that plays your side.
- **Modular project.** Each demo is its own assembly (`.asmdef`) and namespace, depends only on `Prototypes.Shared`, and keeps its rules under `Scripts/Core` so the EditMode tests can play the game without a scene.

## Tests

| Assembly | What it checks |
|----------|----------------|
| `Prototypes.FirstGame.Tests` | The same seed and inputs replay the same game, another seed does not; the spawn interval only falls and the fall speed only rises, to their limits; a block on the player ends the run, a block 10 cm aside is dodged and counted as a near miss, one far away is only dodged; the best score is saved, a worse run does not lower it, and a new game reads it back; standing still loses within 20 s, the bot lasts over four times longer, and even the bot loses before ten minutes |
| `Prototypes.TinyPlanet.Tests` | Walking straight ahead stays on the surface and on one great circle (1 cm) and returns to the start facing the same way; a jump peaks at the height energy gives under 1/r² gravity (2 %), above the constant-gravity height, and lands where it left; a comet lands on its mark, hits a player beside it, misses one on the far side, and misses one who jumps at the last moment; walking onto a crystal scores and a new one appears at least 3 m away; random directions are uniform (a 30° cap gets a quarter of them); the bot outlasts standing still more than twice over and takes over ten crystals a game |
| `Prototypes.ChoreRush.Tests` | Every station can be reached, paths are as long as the breadth-first distance, never cross a wall and move one cell at a time, and walls make walks longer than the straight line; work only happens on the station, and a chore takes the walk plus its work to the frame; a player who stands still loses after exactly five misses with nothing done; changing destination mid-walk keeps to floor and grid lines and arrives; one seed plays the same day twice; policies are measured over 12 days: the shortest walk does over 1.5 times what the earliest deadline does, least slack beats earliest deadline, and the nearest chore still in time is at least as good as the nearest |
| `Prototypes.BladePlatformer.Tests` | A held jump peaks at 3.2 m (2 %) and lands exactly on the floor, a tap peaks where its formula says (3 %); a jump 60 ms after leaving a ledge works and one at 200 ms does not; a dash covers speed × time to 1 cm with no drop, once until landing; 40 s of random inputs never leave the body inside a wall; the sword hits only in front, only after its wind-up, once per swing; touching an enemy costs one health and gives a moment of safety; a walker patrols its whole shelf without falling off; the bot finishes the course |
| `Prototypes.DeepDive.Tests` | Full thrust settles at the speed where T = k v + c v² (0.5 %); coasting from 3.5 to 0.5 m/s covers the distance the drag law gives (2 %); neutral ballast comes to rest and holds its depth, full ballast rises at its own terminal speed; an idle diver drifts at the current's speed, which is strongest mid-band and zero above it; air lasts exactly its 40 s, and out of the water the diver flies like a stone and breathes; a jellyfish stings once, then gives a moment to get away; the bot never runs out of air in four 3-minute dives and scores |
| `Prototypes.Paperplanes.Tests` | The spawner sends exactly each wave's planes and waits for them all; a shot downs a glider for 100 points, a bomber takes six; a hit costs a life and gives a moment of safety, three end the game; enemy fire stays within its interval; one seed replays the same game; the bot wins with three seeds |
| `Prototypes.Racing.Tests` | The circuit is closed and projection gives back the distance (0.3 m) and the offset; full throttle settles at the computed top speed; steering never asks more than the grip and a faster car turns a wider circle; brakes stop in v/a without reversing; only driving forward counts towards a lap; standings put the car furthest round first; nothing moves during the countdown; four AI drivers finish without running off and the more skilled one wins |
| `Prototypes.Skirmish.Tests` | The selection box picks own units inside, dragged any way, never the base; the vision matrix reports enemies coming and going by each observer's range and skips far pairs; harvest spots keep first-come order; three workers carry crystals home with none lost or made up, one waiting its turn; training costs and takes its time; an idle soldier fights what comes into sight and ignores what does not; artillery backs off up close and fires from range; the commander beats an idle opponent, and two commanders finish a game |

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
    02_TinyPlanet/              Walk round a 6 m planet, take crystals, dodge comets
    03_ChoreRush/               Chores against the clock, and four scheduling policies measured
    04_BladePlatformer/          2.5D course with a sword, a dash and three kinds of enemy
    05_DeepDive/                 Dive for pearls with momentum, drag, ballast, a current and limited air
    06_Paperplanes/              Vertical shooter: six waves of enemy planes that fire back
    07_Racing/                   Top-down race with grip-limited cars and AI drivers
    08_Skirmish/                 Small RTS: harvest, train, fight an AI commander
Prototypes/
    06_Battle-Paperplanes/      The original paper plane shooter (ESNE), a separate Unity project
Documentacion/                  Study notes for each demo (Spanish)
docs/media/                     Screenshots for this README
```

## References

- Sebastian Lague, [Coding Adventures](https://www.youtube.com/@SebastianLague) and [his repositories](https://github.com/SebLague): the starting ideas of several demos. No code from them is used.

All code and assets: Miguel Rodríguez Gallego, [MIT License](LICENSE).
