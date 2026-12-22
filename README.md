# Game Prototypes

[![CI](https://github.com/miguelrg14/U_Game-Prototypes/actions/workflows/ci.yml/badge.svg)](https://github.com/miguelrg14/U_Game-Prototypes/actions/workflows/ci.yml)
[![Unity 6000.7.0f1](https://img.shields.io/badge/Unity-6000.7.0f1-black?logo=unity)](https://unity.com/releases/editor/archive)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Small complete games made in Unity (C#, URP), each one built around a single mechanic and finished: menus, difficulty, score and game over. All in one project, all started from one menu.

Each demo starts from an idea I studied elsewhere, often one of Sebastian Lague's Coding Adventures. I write it again from zero with my own architecture, tests and measurements, and add something the original does not have.

## Demos

| # | Technique | Demo |
|---|-----------|------|
| 01 | Complete game loop · difficulty ramp · bot playtest | First game |
| 02 | Spherical gravity · great circles · 1/r² jumps | Tiny planet |
| 03 | Time management · BFS paths · scheduling policies measured | Chore rush |
| 04 | 2.5D combat · tile collisions · coyote time · attack frames | Blade platformer |
| 05 | Momentum · quadratic drag · ballast · currents · air | Deep dive |
| 06 | Wave spawner · closed-form flight paths · dodging bot | Paperplanes |
| 07 | Grip limit · racing line · braking points · AI drivers | Racing |
| 08 | RTS: harvesting queue · vision matrix · unit state machines · AI commander | Skirmish |
| 09 | One-button flight · tree search over flap patterns | Updraft |
| 10 | Fixed shooter · march that speeds up · crumbling walls | Hive Siege |
| 11 | Falling blocks · bag of seven · kicks · lock delay · weighted bot | Blockfall |
| 12 | Bat and ball · aim by contact point · swept collisions · power-ups | Shatterwall |
| 13 | Endless runner · held jumps · gaps set by time | Dune Dash |
| 14 | Chess and checkers · every rule · perft · alpha-beta with quiescence | Board Games |
| 15 | Patience · exact undo · depth-first solver with safe moves | Solitaire |
| 16 | Stacked tile pairs · deals made backwards · solver with restarts | Tile Match |
| 17 | Sliding tiles · solvability parity · IDA* with linear conflicts | Slide Puzzle |
| 18 | Visual novel base · own script language · path checker · save and load | Story Engine |
| 19 | Auto-battler · shared pool · merges into stars · traits · hex fights · machine rival | Auto Battler |
| 20 | Turn-based tactics · terrain cost and cover · counterattacks · threat-aware AI | Grid Tactics |
| 21 | Fighting game · frame data · motion inputs · guard heights · combos · reaction-limited AI | Brawler |
| 22 | Rhythm runner · spectral-flux onsets · tempo and beat phase · courses from your own songs | Beat Runner |
| 23 | Co-op kitchen · job planning shared with the player · paths around moving cooks | Galley Rush |
| 24 | Kart racing · drift boosts · items weighted by place · own perspective projection | Kart Racer |
| 25 | Street basketball · shots as real throws · solid rim and backboard | Hoops |
| 26 | Team football · passing lanes · pitch control | Five a Side |
| 27 | Blocks · greedy meshing · flooded light | Voxel Sandbox |
| 28 | Third-person adventure · locks and keys · lock-on combat | Ruins Quest |
| 29 | First-person horror · a hunter that guesses | Night Shift |
| 30 | First-person shooter · robots that fight as a squad | Arena Breach |
| 31 | Night survival · four senses · one generator | Polar Watch |
| 32 | Tower defence · flow field that towers change · a beam you aim | Keep the Light |
| 33 | Deck builder · cards that cost time · search over the hand · balance lab | Borrowed Time |
| 34 | Ruling by yes or no · a story in a text file · a city that remembers · census of Speakers | Yes, Speaker |
| 35 | One minute to loot, then a shelter · route planning by beam search · what each thing is worth, measured | High Water |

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
| **08 · Skirmish** | **09 · Updraft** |
| ![Blue artillery shelling the red base from range while blue workers mine crystals at home; the enemy commander's plan reads defending the base](docs/media/08_skirmish.png) | ![A red paper lantern rising through a gap between bamboo stalks at dusk, with an orange vent below another gap](docs/media/09_updraft.png) |
| **10 · Hive Siege** | **11 · Blockfall** |
| ![Rows of pink, blue and green beetles marching over four wax walls already chipped by shots, a cannon firing from below](docs/media/10_hive_siege.png) | ![A falling-block well with the next five shapes on the right, the bot's weights as sliders in the panel and two rows flashing as they clear](docs/media/11_blockfall.png) |
| **12 · Shatterwall** | **13 · Dune Dash** |
| ![Six rows of glass bricks with a gap broken through, two balls in play and a power-up falling towards the bat](docs/media/12_shatterwall.png) | ![A fox running across desert dunes at dusk towards a group of rocks](docs/media/13_dune_dash.png) |
| **14 · Board Games** | **15 · Solitaire** |
| ![A chess game between two searches late in the middlegame, the last move lit in yellow and the search's node count in the panel](docs/media/14_board_games.png) | ![A patience game halfway through, with long alternating-colour runs in the columns and four home piles started](docs/media/15_solitaire.png) |
| **16 · Tile Match** | **17 · Slide Puzzle** |
| ![Stepped layers of ivory tiles with coloured shapes, about half already taken, the blocked ones shaded](docs/media/16_tile_match.png) | ![A solved 4×4 sliding tray whose tiles blend from orange at the top to blue at the bottom, the search's move count in the panel](docs/media/17_slide_puzzle.png) |
| **18 · Story Engine** | **19 · Auto Battler** |
| ![Two characters on a harbour at dusk, one speaking in the text box, with the story checker's report in the panel](docs/media/18_story_engine.png) | ![Two small armies fighting on a hex board, with health and mana bars, the bench and the shop below and the active traits in the panel](docs/media/19_auto_battler.png) |
| **20 · Grid Tactics** | **21 · Brawler** |
| ![Blue and red armies of knights, archers, mages, clerics and riders on a map with forests, hills, a river and rocks, Red's reach shaded in red](docs/media/20_grid_tactics.png) | ![Two fighters on a rooftop at dusk, one guarding low, with health bars, timer and the frame data table in the panel](docs/media/21_brawler.png) |
| **22 · Beat Runner** | **23 · Galley Rush** |
| ![A neon road in perspective with hurdles, bars and orbs, beat lines on the road and the song's spectrum as a skyline](docs/media/22_beat_runner.png) | ![A ship's galley from above, two cooks with the job each has claimed and the open orders](docs/media/23_galley_rush.png) |
| **24 · Kart Racer** | **25 · Hoops** |
| ![Karts seen from behind on a kerbed road, with a minimap and the place in the race](docs/media/24_kart_racer.png) | ![Two players in the air in a caged court at dusk, the ball above the shooter and the release meter beside](docs/media/25_hoops.png) |
| **26 · Five a Side** | **27 · Voxel Sandbox** |
| ![A football pitch from above, tinted by which team reaches each square first, with pass options drawn from the man on the ball](docs/media/26_five_a_side.png) | ![A cottage of blocks on an island at night, its lamps lighting the trees around it](docs/media/27_voxel_sandbox.png) |
| **28 · Ruins Quest** | **29 · Night Shift** |
| ![A hero in a red scarf facing a horned warden among sunlit ruins](docs/media/28_ruins_quest.png) | ![A tall thin creature shielding itself in a red-lit corridor, with a map of what it believes below](docs/media/29_night_shift.png) |
| **30 · Arena Breach** | **31 · Polar Watch** |
| ![A rail shot crossing a walled yard towards a robot, with a map of the ground the robots like below](docs/media/30_arena_breach.png) | ![A tall winged thing with a pale square face on a security camera, with the map of the station below](docs/media/31_polar_watch.png) |
| **32 · Keep the Light** | **32 · Keep the Light: wave 18** |
| ![A lighthouse beam across a dark shore, with creatures walking into a cluster of towers](docs/media/32_keep_the_light.png) | ![Twenty-two towers late in the night, one of them chosen, lightning jumping along a line of mites](docs/media/32_keep_the_light_late.png) |
| **33 · Borrowed Time** | **33 · Borrowed Time: a new card, and the balance lab** |
| ![A clockmaker with a lamp facing a giant clock face, three cards in hand and a clock of ticks on top](docs/media/33_borrowed_time.png) | ![Three cards to choose from, with a chart of how often each card was in a winning deck](docs/media/33_borrowed_time_cards.png) |
| **34 · Yes, Speaker** | **34 · Yes, Speaker: the end of a term, and the census** |
| ![A city with a mill and a great tree on the back of a long six-legged beast crossing a desert, and a card with a red-bearded man leaning to the right](docs/media/34_yes_speaker.png) | ![The end of a Speaker told on a dark card, with a table of how long each way of answering lasts](docs/media/34_yes_speaker_end.png) |
| **35 · High Water** | **35 · High Water: day 14, and what each thing is worth** |
| ![A house of nine rooms from above, half of it under water, with a woman in a yellow coat running to the pantry](docs/media/35_high_water.png) | ![The attic cut open in the rain, a family of four with shelves of water and food, and an open diary with three answers](docs/media/35_high_water_attic.png) |

## Highlights

- **First game (01).** A dodge-the-blocks game with every part of a finished game: title, play, game over, again, and a best score kept in player prefs behind an interface, so the tests use memory instead. The rules run on a fixed 1/120 s step from a seed, so one seed and one set of inputs always replay the same game. Difficulty eases in over about 45 s: blocks come more often (0.75 s to 0.16 s) and fall faster (5 to 13 m/s). Passing a block within 25 cm scores a near miss. A bot that weighs each spot on the floor by the blocks about to land there plays the game, and measures it: standing still lasts about 6 s, the bot about 37 s (median of 10 seeds, 27–46 s), and at full difficulty it always loses.
- **Tiny planet (02).** A planet 6 m in radius. On the ground the player moves by rotating about the planet's centre, and the heading rotates with it, so walking straight ahead follows a great circle and comes back to the start facing the same way (37.7 m, 7.5 s). In the air, gravity points at the centre and weakens as 1/r², integrated with velocity Verlet: plain semi-implicit Euler lost 3 % of a jump's height. A jump at 8 m/s rises 2.18 m where constant gravity would give 1.6 m, and the jump slider stops below the escape speed √(2 g R) = 15.5 m/s. Comets mark the spot they will hit with a growing red disc. Half aim near the player, and one is due every 2.2 s, falling to 0.6 s. A bot that walks to safe crystals and flees marks lasts the full 5 minutes in all six test seeds; standing still lasts about 17 s.
- **Chore rush (03).** A floor plan of six rooms with six stations. Chores appear at free stations with a deadline of 14–22 s and 1.5–3.5 s of work, more often as the day goes on. The player walks there, by click or number key, along paths from a breadth-first search done once per station, and works by standing on it. Five missed chores end the day. Four scheduling policies can play it, and 12 seeded days measure them in chores done: nearest 18.1, earliest deadline 10.3, least slack 14.9, and the nearest chore that can still be finished 18.3. Once there is more to do than time, chasing the earliest deadline is the worst choice, because it walks to chores that are already lost.
- **Blade platformer (04).** A tile-based controller that moves on one axis at a time and backs off to the tile edge, drawn as 3D blocks with towers behind for depth. Jumps are sized by height (3.2 m, so v = √(2 g h)) and integrated exactly for constant gravity. Letting go early triples gravity, and the test checks a short hop against its formula. Coyote time (100 ms), a jump buffer (120 ms), one air dash with no gravity and no damage. The sword swing has 50 ms of wind-up, 100 ms of hits and 180 ms of recovery, and hits each enemy once per swing. The three enemies are a walker that turns at ledges, a charger that shakes before it rushes, and a hopper. The course is built from a ground profile so every step and gap is within a jump, and a bot finishes it in 12.4 s.
- **Deep dive (05).** A diver with momentum: thrust against drag k·v + c·v², measured against the water, so in the band of current an idle diver drifts at the current's speed. Drag is integrated implicitly so it stays stable at speed. The ballast floats or sinks the diver; neutral ballast holds a depth. Top speed is the root of T = k v + c v² (3.73 m/s), and coasting stops over ln((k + c v₀)/(k + c v₁))/c, both checked by tests. There are 40 s of air, refilled only at the surface, jellyfish that sting and cost air, and pearls worth more the deeper they lie. A bot that keeps enough air to swim back up with a margin never runs out in four 3-minute dives.
- **Paperplanes (06).** A vertical shooter over a desk. A spawner works through six waves as a small state machine: it counts down, sends the planes one at a time, then waits until each one is shot down or gone. Gliders fly straight, weavers swing on a sine, and bombers drop to a patrol line, take six hits and aim at the player. Every flight path is a closed-form function of its age, so nothing drifts. Three lives, 1.6 s of safety after a hit. A bot follows each of eleven moves for half a second against every shot and path, takes the safest, and wins with every seed tested.
- **Racing (07).** Top-down cars on a Catmull-Rom circuit: a bicycle model with a grip limit of 13 m/s² (1.33 g). Past it the car runs wide instead of turning tighter. Top speed, 31.1 m/s, is where the engine meets rolling and air drag. Lap distance is unwrapped into one continuous number, so only driving forward counts. The AI drivers aim a little ahead on their lane and brake for the tightest corner within 120 m with v ≤ √(v_corner² + 2·a·d). Five whiskers steer them away from grass and cars, and the more skilled driver wins.
- **Skirmish (08).** A small RTS on an 80 × 50 m map: workers carry crystals home, two at a time per crystal with a first-come queue for the rest; soldiers fight hand to hand; artillery shells from 3.5 to 10 m with splash and backs off when too close. A vision matrix measures each pair of enemies once for both sides and reports who comes into and goes out of sight. Units run small state machines on their orders, and an AI commander builds an economy, then an army, and attacks when it is big enough, defending when the enemy comes near. Box selection, right-click orders, and an autopilot that plays your side.
- **Updraft (09).** One-button flight: each tap sets the upward speed instead of adding to it, so a flap always rises v² / 2g (1.08 m). The world speeds up and the gaps tighten with every gate, but each gap is within reach of the last. Warm vents below some gaps take over half the weight off, so the tapping rhythm has to change. A bot searches the tree of tap / no tap over the next nine slices, flying each branch on a copy of the game and cutting it where it crashes.
- **Hive Siege (10).** A fixed shooter: a swarm of 55 beetles steps sideways, drops at each wall, and waits in proportion to how many are left, so the last one runs eleven times faster than the full swarm. One shot in the air at a time, wax walls that lose a cell per hit, and a queen worth more on the right shot count. The bot leads its shots by the steps the swarm will take while the shot flies.
- **Blockfall (11).** The falling-block puzzle with its own rules written from scratch: turns made by rotating each shape in its box, a bag of seven, a small table of kicks, half a second of lock delay with fifteen resets, hold, ghost and levels. A bot drops every turn and column on a copy of the board and weighs height, holes, bumpiness and rows, with the weights as sliders; it clears a hundred rows.
- **Shatterwall (12).** Bat and ball: the contact point sets the angle out, from straight up to 60°. The ball's speed is exact, it moves in half-radius sub-steps and bounces off the side of least overlap, so it never tunnels. Tough and steel bricks, wide bat, slow ball and multiball. The bot folds the ball's path at the walls like a ray between mirrors to find where it lands.
- **Dune Dash (13).** An endless runner: holding jump halves gravity while rising (2.06 m tap, 4.13 m held), ducking passes under the middle hawk. Gaps are set by time, never shorter than a full jump plus a reaction at the speed the fox will have, so it gets faster but never unfair. The bot runs a copy one second ahead and waits for the moment a duck or jump clears.
- **Board Games (14).** Chess with every rule, checked by perft against known positions (20, 400, 8,902 from the start; 48 and 2,039 from a tricky middlegame), and English checkers with forced, chained captures. Moves make new boards so the search never has to undo. The chess search is alpha-beta with a quiescence search over captures, so it never stops halfway through a trade; it thinks on a worker thread so the frame never stalls.
- **Solitaire (15).** Seven-column patience where every move records what it changed, so it can be undone exactly. That lets a depth-first solver search hundreds of thousands of positions in place, with a hash set so no position is seen twice. Safe cards (the other colour's piles are at most one rank behind) go home as the only move, and runs move only to turn a card over or empty a column. It wins more than half of the draw-one deals in under a second, gives hints, and can play a deal out.
- **Tile Match (16).** 160 tiles in four stepped layers; two free tiles of a kind go together. Deals are made backwards (free pairs taken out of the full stack at random and given one kind), so every deal can be cleared, and shuffling does the same with the tiles left. One long depth-first search got stuck under an early mistake and solved 8 deals in 10; short searches restarted with a little randomness and a Zobrist memory solve all of them in a fraction of a second.
- **Slide Puzzle (17).** The sliding tile puzzle from 3×3 to 5×5. Only half of all trays can be solved; inversion parity plus the gap's row tells which. IDA* with Manhattan distance plus linear conflicts finds shortest solutions; a test checks that the estimate never overshoots against the exact distances of all 181,440 3×3 trays from a breadth-first search, and the hardest ones come out at 31 moves. Weighting the estimate solves any 4×4 in milliseconds.
- **Story Engine (18).** A visual novel base on a script language of its own: lines, narration, choices with conditions, labels, jumps, numbers and `{interpolation}`, plus stage commands for scenes and characters with moods. The parser reports every mistake with its line. Saves are one line of text. A checker plays every choice from every branch point on copies of the story and reports the endings reached and any label no path reaches; the sample story has 11 paths and 3 endings.
- **Auto Battler (19).** Buy from a unit pool shared with a rival, merge three copies into a star, and field units whose traits add bonuses once two or four different ones are on the board. Fights run alone and without chance on a hex grid: each unit walks a shortest free path to the nearest enemy, ties go to the weaker one so focus fire appears by itself, and mana from hits turns into abilities. The machine rival banks gold for interest, buys copies for merges and units that finish a trait, and beats a random buyer at least 17 games in 20.
- **Grid Tactics (20).** Two small armies take turns on a random map whose open tiles are always joined up. Movement comes from a Dijkstra search over ground costs, where enemies block and friends can be passed; forests and hills give cover, magic ignores half of armour, and a survivor strikes back if the attacker is within its range. The machine side tries every reachable tile and action, scoring damage, kills, counterattacks, cover and a threat map of the damage enemies could bring next turn, with caution that fades so two careful sides cannot stall. It beats random play on at least 11 maps in 12.
- **Brawler (21).** A one-on-one fighter at a fixed sixty steps a second. Moves are data: startup, active and recovery frames, guard height and a hitbox that only exists while active. Specials are read from direction motions relative to facing, a light hit that lands cancels into them, presses during the hit freeze are buffered, and combos scale down. The panel shows the frame advantage of every exchange. The machine opponent plays through the same pad, sees you twelve frames late, and so guards ahead of time up close while answering jumps, bolts and missed moves.
- **Beat Runner (22).** A three-lane runner whose course is built from the music: spectra from an own radix-2 FFT, spectral flux for the whole spectrum and for low and high bands, peak picking for onsets, and a comb over the flux autocorrelation for the tempo so a song is not read at half, double or two thirds of its speed. Kicks near the beat become hurdles, snares bars, the rest orbs laned by brightness. Built-in tracks come from a small synth whose beats are known, which the tests use; any WAV, OGG or MP3 in the Songs folder is analysed when chosen.
- **Galley Rush (23).** A kitchen for one player and a crew mate, or two players. Each tick the crew matches every plate and ingredient in the room, whoever put it there, to the open orders; what is missing becomes jobs, and each free cook claims the most pressing one it can reach. Paths avoid where the others are going rather than where they are, which ends the endless sidestep of two cooks meeting in a corridor.
- **Kart Racer (24).** Eight karts on three circuits described by distance and lateral offset. Holding a drift keeps speed and charges a boost in three steps, worth two to three seconds a lap. Item odds depend on the place, and that is the only catch-up: rivals get no hidden speed. The view is an own perspective projection over the 2D shape batch, with near-plane clipping, back-face culling and depth sorting.
- **Hoops (25).** One on one from the side, where no shot is decided beforehand: the throw is the exact arc through the hoop, spoiled a little by the release timing, the distance and a hand in the face, and then a solid rim and backboard decide. Steals need the dribble to be away from the hand; machine skill changes its reaction and release, never its speed or aim.
- **Five a Side (26).** Ten players who pass because it pays. The man on the ball weighs every shot, pass and run by its worth times how safe it is, minus what losing it would cost where it would be cut. A pass is safe if the receiver, coming to meet the ball, reaches some point of the lane before any rival. Even games average 2.9 goals and 44 passes, 84% completed, and the team beats one that only chases the ball 58 goals to 4 over eight games.
- **Voxel Sandbox (27).** An island of 442,368 blocks with two lights per cell, sky and lamps. Changing a block puts out only the light that depended on it and lets the rest flow back: 70 cells per change on average, and after a thousand changes the result is identical to lighting the island from scratch. Visible faces are joined into rectangles only along the axes where their light stays the same.
- **Ruins Quest (28).** Sixteen rooms joined by a random tree, with every key placed on the near side of its gate: 300 ruins checked, all can be finished and none lets you skip a key. Shadows are walked through the map of heights in the pixel shader, for the sun and up to eight lamps, so they are exact and follow gates and crates without shadow maps. The autopilot climbs, solves the crate and fights with the same commands as a person.
- **Night Shift (29).** The creature is never told where the player is. It keeps a probability for every cell that spreads as time passes, empties where it looks and gathers round what it hears, and it walks to the likeliest place nearby. It cannot see into lockers, so doubt piles up there and it ends up checking them, which nobody programmed. Sound travels the way on foot, round corners. The careful autopilot gets out on 17 nights of 24; the same one without care, on 10.
- **Arena Breach (30).** Robots share the last place they saw the player and score the ground around it: hidden from there, able to shoot from beside it, on another side than the rest. They come out together and one goes round the flank. Measured over 40 fights a side, this keeps them in sight 27% of the time instead of 31% and 79° apart instead of 66°, though simply rushing in does the autopilot more damage.
- **Polar Watch (31).** A night at the controls of a polar station. Four things came out of the ice and each follows one sense: Rime moves only while no camera shows it, Lantern goes to the nearest lit lamp and breaks it, Echo to the last loud noise, Thaw to warmth. Hatches, lamps, heater and screen share a generator with a load limit and a night's worth of fuel; shutting all three hatches trips it. A hatch bangs when it shuts, a lamp only lures until it is broken, and without the heater the night is lost to the cold, so every answer costs something. An autopilot that reads only the camera it is looking through and the scratching at the hatches reaches dawn on 195 of 200 nights with about 11 % of the fuel left; one that just slams the scratched hatch, on 26, and never after the second night.
- **Keep the Light (32).** Twenty waves come out of the sea to put out a lighthouse. Towers stand in the way, so the player draws the path: one Dijkstra field from the light tells every cell where to go next, and a tower that would shut anybody in is refused. The lamp follows the mouse, and what it lights takes 1.5 times the damage. Armour takes a fixed part of each blow, lightning is double on the wet, a lens burns more the longer it holds one. An autopilot that weighs how much of the way a tower would reach and how much longer it would make it saves 21 of 24 nights in a rough sea; without moving the lamp 17, without lengthening the way 16, with harpoons alone 2 of 12.
- **Borrowed Time (33).** A deck builder with no turns and no energy: each card costs ticks, and whoever comes due on the clock meanwhile acts. Cards are only numbers; their text, picture, rules and worth to the machine all come from them. The machine tries every order of its hand on copies whose pile is face down, and gets to the top on 73 % of climbs, against 8 % looking one card ahead and 3 % at random. A lab inside the demo plays hundreds of climbs taking any card and shows how often each was in a winning deck; with it the spread between the best and worst card went from 44–70 % to 52–65 %.
- **Yes, Speaker (34).** A city on the back of a walking beast, one question a day and two answers. Beast, grain, people and coin must neither run dry nor run over, and every answer weighs more than the day before. The 68 questions and 11 endings are a text file with a small language of conditions, flags and promises that come due days later; its reader refuses a story with a loose end and names the line. A fallen Speaker leaves flags and promises to the next, and three endings need that memory. Four ways of answering play thousands of terms: a coin lasts 21 days, pleasing everybody 8, keeping the balance 75, and following the stories 63, of which 27 % end well.
- **High Water (35).** The river comes in, and there is one minute to carry the house up to the attic: two arms with four places, slower with every load and every centimetre of water. Then the house floats away, and what was saved has to last. Food and water by the head, somebody on a door rowing to a roof, one thing in the diary each day, and three ways out that need different things. A beam search plans the minute, trips to the ladder included. What it aims for is measured, not guessed: a lab lives through the same attic with a thing and without it, with the same luck, and counts the people rescued. The tarp is worth 0.74 of a person, a tin of food almost nothing. Planning rescues 2.9 of the four, taking the best thing each time 2.7, and the nearest one 1.8.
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
| `Prototypes.Updraft.Tests` | Nothing moves before the first tap; a flap rises v² / 2g; the floor crashes and the sky does not; flying through the gap scores, touching a stalk crashes; a vent slows the fall by exactly its lift; gaps tighten but every step between centres is reachable; one seed makes the same gates; the bot flies 40 gates with three seeds |
| `Prototypes.HiveSiege.Tests` | The march speeds up as the swarm thins; the swarm drops and turns at the wall without leaving the field; one shot at a time; a shot kills the lowest beetle of its column and scores; walls lose one cell per hit; three spores end the game and the swarm wins on reaching the ground; the queen's worth follows the shot count; the bot clears two waves with three seeds |
| `Prototypes.Blockfall.Tests` | Every set of seven has each shape once; four turns come back and every turn is four cells in its box; a turn blocked by the wall is kicked out; full rows clear and the rows above fall; more rows at once score more, times the level; lock delay, its resets and their limit; hold once per piece; falling speeds up with the level; a stack to the top ends the game; the bot's features count right; the bot clears 100 rows |
| `Prototypes.Shatterwall.Tests` | The contact point sets the angle; bounces keep the speed; the landing prediction folds at the walls; tough bricks take their hits and steel none; at full speed the ball never passes through a brick; a miss costs a life and serves again; the three power-ups; the bot clears the first two walls |
| `Prototypes.DuneDash.Tests` | A held jump and a tap peak at their formulas; a full jump lasts its formula; down in the air lands sooner; ducking passes the middle hawk but not the low one, the high one passes over; no gap is shorter than the minimum and the speed climbs; a rock ends the run; nothing starts before the first jump; the bot runs three minutes with three seeds |
| `Prototypes.BoardGames.Tests` | Perft of four known positions; FEN both ways; the quickest mate and a stalemate; castling needs a safe path; en passant; promotion; a pinned piece; draws by material and fifty moves; the search finds mate in one, takes a free queen and refuses a poisoned pawn; checkers opens with seven moves, forces a double jump, stops at the crown, and a side with no move loses; both searches beat random play |
| `Prototypes.Solitaire.Tests` | The deal uses every card once; columns build down in alternating colours and homes up by suit; moving a run turns the card below; draw three and the stock comes back in order; 300 random moves undo exactly, hash by hash; the safe-card rule; the solver wins at least 12 of 20 deals and its lines really win |
| `Prototypes.TileMatch.Tests` | 160 tiles, four of each kind; the free-tile rule; 20 deals clear in the order they were made; only free tiles of one kind match; undo restores the hash; shuffling keeps the kinds and the board clearable; the solver clears 10 deals of 10 and leaves the board as it was |
| `Prototypes.SlidePuzzle.Tests` | Swapping two tiles cannot be solved; parity holds under random moves; random trays are solvable; a click slides the whole line; a linear conflict adds two; the estimate never overshoots and the solver is shortest, against a breadth-first search of every 3×3 tray; the hardest 3×3 trays take 31; a 40-move 4×4 scramble solves in 40 or fewer; a weighted search solves a full 4×4 |
| `Prototypes.StoryEngine.Tests` | Speakers and narration; choices jump to their label; conditions hide choices and steer jumps; the stage follows show, hide and scene; mistakes are reported with their line; save and load return to the same line; the sample story has three endings and no dead ends; the checker finds unreachable labels and missing ends |
| `Prototypes.AutoBattler.Tests` | Hex distance matches neighbour steps; three copies merge where one stood on the board; nine chain into three stars; a full bench still takes the copy that merges; income with interest and streaks; shop odds by level and a pool that runs out; traits count different units; the board holds only as many units as the level; two stars beat one; fights are deterministic; the brain beats random buyers |
| `Prototypes.GridTactics.Tests` | Terrain costs and blocking; enemies block and friends are passed but not stood on; damage with cover, magic and the minimum; counters only within range; archers shoot further from hills; acting applies the forecast and a kill has no counter; healing stops at full; moves follow turn, distance and once per turn; maps are joined up; the tactician takes a kill, beats random play and ends a mirror match in time |
| `Prototypes.Brawler.Tests` | Range and whiffs; guarding and ducking; lows need a crouching guard and overheads a standing one; motions read by facing; bolt and rising strike come out, the latter invulnerable; a landed jab cancels into a heavy with a buffered press; combo scaling; bodies push apart within the stage; rounds and the match; time-outs; deterministic matches; skill wins; the brain avoids most jabs |
| `Prototypes.BeatRunner.Tests` | The FFT matches a plain DFT; known clicks are found within 30 ms; resampling keeps the length; the tempo of tracks at 96, 120 and 140 bpm and their beat phase; kicks show in the low band on the beat; the course is readable; hurdles need a jump and bars a slide; the bot runs three songs with no hits; the synth is deterministic |
| `Prototypes.GalleyRush.Tests` | Every station can be reached; meat cooks then burns; chopping needs someone at the board; plates only take what fits a dish; quick service pays more; the crew keeps up with the orders on eight seeds; two cooks beat one; the crew finishes what the player started; cooks pass each other in corridors |
| `Prototypes.KartRacer.Tests` | Circuits never touch themselves; locating a point gives its place back; longer drifts give longer boosts; grass ends a drift; barriers hold; reversing over the line counts no lap; the leader defends and the last attacks; sparks follow the road; drifting beats steering on every circuit; a full grid finishes close together |
| `Prototypes.Hoops.Tests` | The aim passes through the hoop; good timing goes in and bad timing does not; far shots are harder and count three; contests, dunks, steals and the shot clock follow their rules; a loose ball never gains energy; the brain beats random buttons and more skill wins more games |
| `Prototypes.FiveASide.Tests` | The ball rolls as predicted and each goal counts once; the pass margin tells who really gets there; an open goal is shot at and a covered one is not; the team beats a swarm; even games have believable goals, shots and passing |
| `Prototypes.VoxelSandbox.Tests` | A thousand changes keep the light equal to one computed from scratch; joined faces cover the same area; triangles face outwards; the ray finds the block and its face; walkers land, stop at walls and never fall through; only changes are saved |
| `Prototypes.RuinsQuest.Tests` | 300 ruins can be finished and need every key; the crate's answer works; the autopilot finishes twelve ruins; ledges in reach are climbed and walls are not; a roll goes through a blow; guards take turns; the camera is never inside a stone |
| `Prototypes.NightShift.Tests` | Every basement can be walked; the belief never loses whoever walks unseen; looking empties what is seen but not lockers; running is heard from further; a can draws it, a flash blinds it only from in front; it opens the locker it suspects; care pays off |
| `Prototypes.ArenaBreach.Tests` | Yards are even and whole; the kick repeats and fades; shots stop at walls; heads count double; robots hide where they cannot be seen and only know what they saw; the squad is less exposed and more spread out, and every fight ends |
| `Prototypes.PolarWatch.Tests` | Every room is reached and seen by its camera; Rime stands still while watched; Lantern leaves a hatch for a lamp and breaks it; Echo follows the speaker; Thaw backs away from the cold; a shut hatch holds; too much load trips the generator; no heat, no dawn; a night replays the same; knowing what each one wants pays off |
| `Prototypes.KeepTheLight.Tests` | Every shore has a way as long as the field says; two thousand towers at random never close it; nobody is shut in; selling puts the way back; armour stops small blows and not fire; the wet and the lit are hurt more; a brood leaves four young; no towers, no dawn; the autopilot keeps calm nights |
| `Prototypes.BorrowedTime.Tests` | A card costs time and they spend it; who dies first does not act; guard goes with the hand; delays and counters; rust and burn; cards played once do not come back; copies do not know the pile; every card gets better; ways on the map reach the top and never cross; the same seed is the same climb; thinking ahead wins |
| `Prototypes.YesSpeaker.Tests` | Mistakes in the story are said with their line; answers change what they say and promises come on their day; the city remembers when the Speaker is gone; the same seed is the same city; nothing is asked twice in a week; every question is heard, the good endings can be reached, and thinking lasts longer than a coin |
| `Prototypes.HighWater.Tests` | Everything in sixty houses can be reached from the ladder; walls stop; load and water slow; the plan is kept by the legs; planning rescues more people than taking the nearest; nobody lives without water; the same house and luck are the same story; every way out is used and every answer does what it says; what things are worth is measured |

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
    09_Updraft/                  One-button flight through bamboo gaps, with a tree-search bot
    10_HiveSiege/                Fixed shooter: a marching swarm, crumbling walls, a queen
    11_Blockfall/                Falling-block puzzle with a weighted placement bot
    12_Shatterwall/              Bat and ball against three walls of bricks
    13_DuneDash/                 Endless desert runner with held jumps and ducks
    14_BoardGames/               Chess and checkers against an alpha-beta search
    15_Solitaire/                Seven-column patience with a solver
    16_TileMatch/                Stacked tile pairs with clearable deals and a solver
    17_SlidePuzzle/              Sliding tiles with an IDA* solver
    18_StoryEngine/              Visual novel base: script language, stage, checker
    19_AutoBattler/              Auto-battler: shop, merges, traits, hex combat, rival brain
    20_GridTactics/              Turn-based tactics: terrain, ranges, counters, threat-aware AI
    21_Brawler/                  Fighting game: frame data, motions, guarding, combos, AI
    22_BeatRunner/               Rhythm runner: onsets, tempo, courses from songs, synth
    23_GalleyRush/               Co-op kitchen: stations, orders, crew planning
    24_KartRacer/                Kart racing: circuits, drift boosts, items, rivals
    25_Hoops/                    Street basketball: ballistic shots, rim, machine player
    26_FiveASide/               Team football: passing lanes, marking, pitch control
    27_VoxelSandbox/            Blocks: greedy meshing, flooded light, digging and building
    28_RuinsQuest/               Third-person adventure: locks and keys, crate puzzles, combat, chase camera
    29_NightShift/               First-person horror: belief map, sound round corners, torch shadows
    30_ArenaBreach/              First-person shooter: cover scoring, squad roles, learnable recoil
    31_PolarWatch/               Night survival: senses over a graph of rooms, load and fuel, camera feeds
    32_KeepTheLight/             Tower defence: flow field, towers that shape the way, a beam to aim
    33_BorrowedTime/             Deck builder: a clock instead of turns, search over the hand, balance lab
    34_YesSpeaker/               Ruling by yes or no: story language with checks, promises, census of ways to answer
    35_HighWater/                One minute of looting, then days adrift: route planner, survival, worth of things
Prototypes/
    06_Battle-Paperplanes/      The original paper plane shooter (ESNE), a separate Unity project
Documentacion/                  Study notes for each demo (Spanish)
docs/media/                     Screenshots for this README
```

## References

- Sebastian Lague, [Coding Adventures](https://www.youtube.com/@SebastianLague) and [his repositories](https://github.com/SebLague): the starting ideas of several demos. No code from them is used.

All code and assets: Miguel Rodríguez Gallego, [MIT License](LICENSE).
