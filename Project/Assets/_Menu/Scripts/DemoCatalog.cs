// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.Menu
{
    /// <summary>
    ///     Single place to register the games. Scene names must match the scenes in the build profile
    ///     (menu <c>Lab/Rebuild scenes and build settings</c> adds them).
    /// </summary>
    public static class DemoCatalog
    {
        public const string MenuScene = "MainMenu";
        public const string AppTitle = "Game Prototypes";
        public const string AppSubtitle = "Small complete games, each built around one mechanic";
        public const string Author = "Miguel Rodríguez Gallego";

        public const string Arcade = "Arcade";
        public const string Action = "Action";
        public const string Rivals = "Rivals";
        public const string Table = "Table";

        public static readonly string[] Categories = { Arcade, Action, Rivals, Table };

        public static string CategoryBlurb(string category) => category switch
        {
            Arcade => "One rule, easy to learn, hard to put down",
            Action => "Movement and combat",
            Table => "Board, card and puzzle games, with a machine opponent or helper",
            _ => "Against AI opponents: racing and strategy",
        };

        public static Color CategoryColor(string category) => category switch
        {
            Arcade => new Color32(240, 186, 90, 255),
            Action => new Color32(235, 100, 90, 255),
            Table => new Color32(140, 200, 130, 255),
            _ => new Color32(110, 170, 240, 255),
        };

        // Original games of my own. Each one takes the starting idea named in Inspiration, never its art, levels or names.
        public static readonly DemoInfo[] Demos =
        {
            new DemoInfo("01", "First Game", "Complete Game Loop", Arcade,
                "A dodge-the-blocks game from start to finish: title, play, a difficulty ramp, scoring with near misses, a saved best score and game over. A bot plays it to measure how hard it is.",
                "FG_FirstGame",
                new[] { "A / D or arrows: move  ·  Space or click: start",
                        "Right panel: let the bot play, measure 20 bot games, forget the best score" },
                "Pass a block within a quarter of a metre for 15 points. Blocks come more often and fall faster for about a " +
                "minute (the chart), then stay at full difficulty. The bot measures it: standing still loses within seconds, " +
                "the bot lasts many times longer, and still loses in the end.",
                "Sebastian Lague, \"Create a Game\" and \"Our First Game\" series"),

            new DemoInfo("02", "Tiny Planet", "Spherical Gravity", Arcade,
                "A planet 6 m across: gravity points at its centre and weakens as 1 / r², walking straight goes round a great circle, comets mark where they will land. Take crystals, keep out from under the comets, three lives.",
                "TP_TinyPlanet",
                new[] { "W / S: walk  ·  A / D: turn  ·  Space: jump (and play again)",
                        "P: autopilot  ·  Right panel: jump speed, new game" },
                "Walk straight ahead and you come back to where you started in under 8 s, still facing the same way. A red mark " +
                "grows where a comet will land: get out of it, or jump just before it hits. Jumps rise higher than they would " +
                "under constant gravity, because gravity weakens as you go up.",
                "Ludum Dare 38 theme, \"A Small World\""),

            new DemoInfo("03", "Chore Rush", "Time Management", Arcade,
                "A house of six stations where chores appear with a deadline. Walk to one and stand on it to do the work; every chore that runs out leaves a mess, and five messes end the day. Four scheduling policies can play it, and are measured against each other.",
                "CR_ChoreRush",
                new[] { "Click a station, or press 1 to 6: walk there and work",
                        "P: let the scheduler play  ·  Space: new day after the end",
                        "Right panel: pick the policy, measure all four over 12 days" },
                "The top bar over a station is the time left, the white one the work done. Try the policies: going for the " +
                "chore due soonest is the worst, because once there is more to do than time it walks to chores that are " +
                "already lost. The shortest walk gets most done.",
                "Sebastian Lague, \"Super Chore Man\""),

            new DemoInfo("04", "Blade Platformer", "2.5D Combat", Action,
                "A short 2.5D course: run, jump with coyote time and a buffer, dash once in the air, and cut through a patrolling walker, a charger that winds up before it rushes, and a hopper. The swing has wind-up, hit and recovery frames.",
                "BP_BladePlatformer",
                new[] { "A / D: run  ·  Space or W: jump (hold for height)  ·  Shift or K: dash  ·  J or click: sword",
                        "R: restart  ·  P: autopilot" },
                "Let go of jump early for a short hop. Jump a moment after running off a ledge: it still works. The charger " +
                "shakes before it rushes: that is your cue to dash through it (a dash cannot be hurt) or jump. A hit freezes " +
                "the game for a few frames so it lands.",
                "Sebastian Lague, \"Swordface 2.5D\""),

            new DemoInfo("05", "Deep Dive", "Underwater Movement", Action,
                "Dive for pearls on a rolling seabed, deeper ones worth more. The diver has momentum and drag, a ballast to float or sink, a current along one band of depth, jellyfish that sting, and 40 seconds of air that only the surface refills.",
                "DD_DeepDive",
                new[] { "W A S D: swim  ·  Q / E: ballast down / up",
                        "P: autopilot  ·  Space: dive again" },
                "Let go of the keys: you glide and slow down, you do not stop. With neutral ballast you hold your depth. " +
                "Drift into the band between 7 and 11 m and the current carries you, because drag pulls you toward the " +
                "water's speed, not toward zero. Watch the air bar: deep pearls pay more, but you have to come back up.",
                "Sebastian Lague, \"Swordfish\""),
            new DemoInfo("06", "Paperplanes", "Wave Shooter", Arcade,
                "A paper plane over a desk against six waves of enemy planes that fire back: gliders fly straight, weavers swing, bombers stay up and aim at you. Three lives, a moment of invulnerability after each hit, and a bot that dodges by looking half a second ahead.",
                "PP_Paperplanes",
                new[] { "W A S D or arrows: fly  ·  Space or click: fire",
                        "P: autopilot  ·  Enter: play again" },
                "Watch the spawner in the panel: it counts down, sends a wave one plane at a time, then waits until every " +
                "plane of it is shot down or gone. Bombers take six hits and aim, so stay moving while you work on one.",
                "My own Battle Paperplanes (ESNE), rebuilt"),

            new DemoInfo("07", "Racing", "Grip · Racing Line · AI Drivers", Rivals,
                "A top-down race against three AI drivers. The cars have a grip limit: past it they run wide instead of turning tighter. The AI aims a little ahead on the track, brakes so every corner in sight can still be taken, and feels for other cars and the grass with five whiskers.",
                "RC_Racing",
                new[] { "W / S or arrows: throttle and brake  ·  A / D: steer",
                        "R: restart  ·  C: whole track  ·  P: autopilot" },
                "Brake before the corner, not in it: the sideways load in the panel turns red at the grip limit and the car " +
                "starts to run wide. The AI cars brake at the last point from which v ≤ √(v_corner² + 2·a·d) still holds; " +
                "their whiskers go red when they sense you.",
                "My own Unity Lab racing prototype, rebuilt"),

            new DemoInfo("08", "Skirmish", "Real-Time Strategy", Rivals,
                "Harvest crystals, train workers, soldiers and artillery, and destroy the enemy base before an AI commander destroys yours. Units run small state machines on their orders, see through a vision matrix, and wait their turn at the crystals.",
                "SK_Skirmish",
                new[] { "Left drag or click: select  ·  Right click: move, attack, harvest",
                        "1 / 2 / 3: train worker, soldier, artillery  ·  R: new battle  ·  P: autopilot" },
                "Send soldiers with a right click on the ground and they fight whatever they see on the way. Artillery hits " +
                "from far and splashes, but cannot fire up close and backs away. Two workers fit at a crystal: a third " +
                "waits in a queue. The enemy attacks once its army is big enough, and needs a bigger one each time.",
                "My own Unity Lab RTS prototype, rebuilt"),

            new DemoInfo("09", "Updraft", "One-Button Flight", Arcade,
                "A paper lantern through gaps in bamboo, one tap at a time. Each tap sets the upward speed, gravity does the rest. The world speeds up and the gaps tighten with every gate, warm vents below some gaps make it fall slower, and a bot plans by searching every pattern of taps over the next second.",
                "UD_Updraft",
                new[] { "Space, W or click: rise",
                        "P: autopilot  ·  Enter: fly again" },
                "A tap always rises the same height, v² / 2g, because it sets the speed instead of adding to it. Over a vent the " +
                "lantern falls slower, so the rhythm that worked a moment ago now carries you into the top stalk.",
                "The one-button flying genre"),

            new DemoInfo("10", "Hive Siege", "Fixed Shooter", Arcade,
                "A swarm of beetles marches side to side, drops a row at each wall and speeds up as it thins. Shoot it down one shot at a time from behind wax walls that crumble cell by cell, before it reaches the ground. A queen crosses the top now and then.",
                "HS_HiveSiege",
                new[] { "A / D or arrows: move  ·  Space or click: fire",
                        "P: autopilot  ·  Enter: play again" },
                "The march waits in proportion to the beetles left: the last one runs eleven times faster than the whole swarm. " +
                "Only one shot can be in the air, so a miss costs time. The bot fires where a beetle will be, not where it is.",
                "The fixed-screen shooter genre"),

            new DemoInfo("11", "Blockfall", "Falling-Block Puzzle", Arcade,
                "Shapes of four cells fall into a well ten wide. Turn them, slide them, hold one for later, and fill rows to clear them; more rows at once score more. Shapes come in shuffled sets of seven, a blocked turn tries small shifts, and a resting piece waits half a second before it locks.",
                "BF_Blockfall",
                new[] { "← → move  ·  ↑ or X turn  ·  Z turn back  ·  ↓ soft drop  ·  Space hard drop  ·  C hold",
                        "P: autopilot  ·  Enter: play again" },
                "Turn on the autopilot and move the weight sliders: with holes at zero it buries cells under its own blocks; with " +
                "rows cleared high it chases lines and stacks dangerously.",
                "The falling-block puzzle genre"),

            new DemoInfo("12", "Shatterwall", "Bat and Ball", Arcade,
                "A ball, a bat and three walls of glass bricks. Where the ball meets the bat sets the angle it leaves at, so you aim with the bat. Some bricks take more hits, steel ones none, and some drop a wider bat, a slower ball or two more balls.",
                "SW_Shatterwall",
                new[] { "Mouse or A / D: move the bat  ·  Space or click: serve",
                        "P: autopilot  ·  Enter: play again" },
                "Catch the ball near an end of the bat to send it off at a steep angle into a gap. The ball moves in small steps and " +
                "bounces off the side of a brick it overlaps least, so even at full speed it never slips through.",
                "The bat-and-ball genre"),

            new DemoInfo("13", "Dune Dash", "Endless Runner", Arcade,
                "A fox runs across the desert faster and faster. Jump rocks (hold for higher), duck the hawk at head height, and run under the high one. Day turns to night as the distance grows.",
                "DR_DuneDash",
                new[] { "Space, ↑ or click: jump (hold for higher)  ·  ↓ or S: duck, or drop fast in the air",
                        "P: autopilot  ·  Enter: run again" },
                "Gaps are set by time, not distance: never shorter than a full jump plus a third of a second, at the speed you " +
                "will have when you get there. So the game gets faster but never unfair.",
                "The endless-runner genre"),
            new DemoInfo("14", "Board Games", "Chess and Checkers AI", Table,
                "Chess with every rule (castling, en passant, promotion, mate, stalemate, the fifty-move rule) and checkers with forced, chained captures, on one board. Play either side against an alpha-beta search, or let it play itself.",
                "BG_BoardGames",
                new[] { "Click a piece, then a lit square  ·  hold N for a knight promotion",
                        "Tab: chess / checkers  ·  P: machine plays white  ·  Backspace: take back  ·  Enter: new game" },
                "Raise the depth and watch the count of positions grow about tenfold for each half-move. The chess search goes on " +
                "past its depth through captures only, so it never stops halfway through a trade and misjudges it.",
                "Chess and draughts, played to their standard rules"),
            new DemoInfo("15", "Solitaire", "Patience with a Solver", Table,
                "Seven columns built down in alternating colours, four home piles built up by suit. Click a card and it goes where it fits. A solver searches the deal and can play it out, or give one hint.",
                "SO_Solitaire",
                new[] { "Click a card: it moves home or onto a column  ·  click the stock to draw",
                        "Tab: hint  ·  Backspace: undo  ·  P: let the solver play  ·  Enter: new deal" },
                "Every move can be taken back exactly, so the solver searches thousands of positions in place without copying the " +
                "table. Turn on draw-three and see how many fewer deals it can win.",
                "Seven-column patience, a public-domain card game"),
            new DemoInfo("16", "Tile Match", "Stacked Pairs", Table,
                "160 tiles in four stepped layers. Take two free tiles of the same kind together: free means nothing on top and the left or right side open. Every deal can be cleared, and a solver gives hints or plays it out.",
                "TM_TileMatch",
                new[] { "Click two free tiles of the same kind  ·  S: shuffle  ·  Backspace: undo",
                        "Tab: hint  ·  P: let the solver play  ·  Enter: new deal" },
                "Deals are made backwards: free pairs are taken out of the full stack at random and given the same kind, so that " +
                "order always clears it. The tiles you take matter: three of a kind free and one buried is where deals are lost.",
                "The tile-matching solitaire genre"),
            new DemoInfo("17", "Slide Puzzle", "Shortest-Path Search", Table,
                "Tiles and one gap on a tray of 3×3 to 5×5; slide them back into order. Each tile is coloured by where it belongs, so the solved tray is one smooth picture. A search finds the shortest way home.",
                "SP_SlidePuzzle",
                new[] { "Click a tile in line with the gap to slide the row  ·  arrows: push a tile into the gap",
                        "Tab: solve from here  ·  P: autopilot  ·  Enter: new tray" },
                "The panel shows the estimate the search trusts: distance home plus two for each pair of tiles that must pass " +
                "each other. It never overshoots, so the first answer the search finds is a shortest one.",
                "The sliding tile puzzle, a classic"),
            new DemoInfo("18", "Story Engine", "Visual Novel Base", Table,
                "A short branching story told on a stage of characters whose faces change with their mood. It runs on a small script language of its own, with choices, numbers, conditions, a backlog, auto and skip modes, and save and load.",
                "SE_StoryEngine",
                new[] { "Space or click: next line  ·  1–3: choose  ·  A: auto  ·  hold Ctrl: skip read lines",
                        "L: backlog  ·  F5 save  ·  F9 load  ·  R: begin again" },
                "The checker in the panel plays every choice from every branch point on copies of the story and reports the " +
                "endings it reaches and any label no path can reach. Being kind early changes which choices appear later.",
                "The visual-novel genre"),
            new DemoInfo("19", "Auto Battler", "Shop, Merge and Hex Fights", Rivals,
                "Buy units from a pool shared with a rival, merge three copies into a star, field units whose traits add bonuses, then watch both boards fight on their own on a hex grid. A machine rival banks gold for interest and builds towards merges and traits.",
                "AB_AutoBattler",
                new[] { "Click a card: buy  ·  click a unit, then a hex or bench slot: move it  ·  S: sell",
                        "D: reroll  ·  F: buy experience  ·  Space: fight  ·  P: autopilot  ·  Enter: new game" },
                "Fighters pick the nearest enemy and walk a shortest free path to it; ties go to the weaker " +
                "target, so focus fire appears without being asked for. Mana from hits and being hit turns into abilities.",
                "The auto-battler genre"),
            new DemoInfo("20", "Grid Tactics", "Turn-Based Tactics · Threat-Aware AI", Rivals,
                "Two small armies of knights, archers, mages, clerics and riders take turns on a random map of plains, forests, hills, a river and rocks. Ground costs movement and gives cover, a target that survives strikes back, and a machine side weighs every tile it could reach.",
                "GT_GridTactics",
                new[] { "Click a blue unit, then a tile to move or a target to walk up and act  ·  W: wait  ·  right click: take the move back",
                        "Enter: end turn  ·  T: Red's reach  ·  P: autopilot  ·  N: new map" },
                "Turn on the red overlay to see what the machine fears: every tile an enemy could hit next turn, darker where more " +
                "damage can land. Hovering a target with a unit in hand shows the damage both ways before you commit.",
                "The turn-based tactics genre"),
            new DemoInfo("21", "Brawler", "Fighting Game · Frame Data · Motion Inputs", Action,
                "A one-on-one fight between two fighters of my own, run at sixty steps a second. Every move has startup, active and recovery frames; attacks hit high, mid, low or from the air and must be guarded the right way; light hits cancel into specials typed as motions. The machine opponent sees you a few frames late.",
                "BR_Brawler",
                new[] { "A / D walk  ·  W jump  ·  S crouch  ·  J light  ·  K heavy  ·  L kick  ·  hold away to guard",
                        "↓ ↘ → + punch: bolt  ·  → ↓ ↘ + punch: rising strike  ·  B: hitboxes  ·  P: autopilot" },
                "Turn on the hitboxes: the red box only exists during a move's active frames, and the panel shows how many frames " +
                "ahead or behind each exchange leaves the attacker, which is what makes a move safe or punishable.",
                "The one-on-one fighting game genre"),
            new DemoInfo("22", "Beat Runner", "Rhythm Runner · Onset and Tempo Detection", Arcade,
                "A three-lane runner whose course comes from the music. The song's samples are turned into spectra; where sounds start, how fast the beat goes and where it falls are found from them, and kicks, snares and the rest become hurdles, bars and orbs. Plays built-in synthesised tracks or your own WAV, OGG and MP3 files.",
                "RB_BeatRunner",
                new[] { "A / D: change lane  ·  W or Space: jump  ·  S: slide",
                        "Pick a song in the panel  ·  Enter: run again  ·  P: autopilot" },
                "The beat lines on the road come from the tempo and phase the analysis found, not from the file. Drop a song of " +
                "your own into the Songs folder: its course is built the moment you choose it.",
                "The rhythm runner genre, playing your own songs"),
            new DemoInfo("23", "Galley Rush", "Co-op Kitchen · Shared Job Planning", Arcade,
                "Chop, cook, plate and serve before the orders walk out, alone with a crew mate or with a second player. The crew matches everything lying in the kitchen to the orders and claims whatever is still missing, so it picks up what you started and never does your job twice.",
                "GR_GalleyRush",
                new[] { "WASD: walk and face  ·  Space: take, drop, plate, serve  ·  E: chop",
                        "Second player: arrows, Enter, Right Shift  ·  P: autopilot  ·  R: new shift" },
                "Leave a chopped tomato on a counter: your crew mate will use it. The label over each cook says which job it has " +
                "claimed. Two cooks meeting in a corridor plan around where the other is going, not where it is.",
                "The co-op cooking genre"),
            new DemoInfo("24", "Kart Racer", "Arcade Racing · Drift Boosts and Place-Weighted Items", Arcade,
                "Eight karts, three circuits, seen from behind. Holding a drift turns harder and charges a boost in three steps. Boxes hand out items whose odds depend on your place: the leader gets things to defend with, the last ones the means to catch up.",
                "KR_KartRacer",
                new[] { "W / S: gas and brake  ·  A / D: steer  ·  hold Space in a bend: drift, let go: boost",
                        "E: use the item  ·  P: autopilot  ·  R: new race" },
                "Watch the sparks at the rear wheels: grey, blue, orange, pink, each a longer boost. A drifting driver laps two to " +
                "three seconds faster than the same driver without it. The odds in the panel change as you move through the field.",
                "The kart racing genre"),
            new DemoInfo("25", "Hoops", "Street Basketball · Shots as Real Throws", Arcade,
                "One on one in a cage. A shot is thrown along the exact arc to the hoop, then timing, distance and a hand in the face spoil it a little, and the rim and the backboard decide. Drive and dunk, pull up for three, steal the dribble or block the shot, against the machine or a friend.",
                "HP_Hoops",
                new[] { "A / D: run  ·  hold Space: jump and aim, let go at the top: shoot  ·  W: jump  ·  E: steal",
                        "Second player: arrows, Enter, Right Shift  ·  P: autopilot  ·  R: new game" },
                "The meter's marker follows your vertical speed: zero is the top of the jump. Run at the rim holding Space and the " +
                "ball is dunked. The dribble can only be stolen while the ball is away from the hand and faces the thief.",
                "The street basketball genre"),
            new DemoInfo("26", "Five a Side", "Team Football · Passing Lanes", Arcade,
                "Two minutes of indoor football on a boarded pitch. The man on the ball weighs every shot, pass and run by what it is worth and how likely it is to come off; his mates move to spots he can reach, and the other side presses one and marks the rest. You take over the man nearest the ball.",
                "FS_FiveASide",
                new[] { "WASD or arrows: run and aim  ·  Space: pass, or tackle without the ball  ·  E: shoot, up or down picks the post",
                        "O: options on the ball  ·  V: who gets there first  ·  P: autopilot  ·  R: new match" },
                "Lines from the man on the ball go from red to green by how safe the pass is: it asks, all along the lane, whether a rival " +
                "gets there before the ball. Turn on the space map to see the ground each team controls, and where the free man will appear.",
                "The arcade football genre"),
            new DemoInfo("27", "Voxel Sandbox", "Blocks · Greedy Meshing · Flooded Light", Action,
                "An island of 442,368 blocks to dig, build on and light. Only the faces you can see are drawn, joined into as few quads as their light allows. Sunlight falls down shafts and lamps fade a step at a time; when a block changes, only the light it touched is worked out again.",
                "VX_VoxelSandbox",
                new[] { "Click: take the mouse, Tab gives it back  ·  WASD: walk  ·  Shift: run  ·  Space: jump or swim  ·  F: fly",
                        "Left: dig  ·  Right: place  ·  1–9 or wheel: block  ·  K / L: save, load  ·  P: autopilot  ·  R: new island" },
                "Set the hour to midnight and put a lamp in a cave: the light goes round corners and stops at walls. The panel shows how few " +
                "cells each change relights, and how many faces were joined into each quad. Turn off the corner shade to see what it adds.",
                "The voxel sandbox genre"),
            new DemoInfo("28", "Ruins Quest", "Third-Person Adventure · Locks and Keys · Lock-On Combat", Action,
                "A ruin of sixteen rooms, different every time and always possible to finish: each key lies on the near side of its gate. One is up a climb, one in a cage that a crate opens, one with the guards. A warden waits beside the relic.",
                "RQ_RuinsQuest",
                new[] { "Click: take the mouse, Tab gives it back  ·  WASD: walk  ·  Shift: run  ·  Space: jump, or climb a ledge",
                        "Left or J: strike, three in a row  ·  Right or C: roll  ·  F: lock on  ·  P: autopilot  ·  N: another ruin" },
                "Back into a corner: the camera's arm shortens at once and grows back slowly. Let several guards strike at the same time in the panel " +
                "and see how much taking turns was helping you. Shadows are walked through the map of heights, so they follow the crate and the gates.",
                "The third-person adventure genre"),
            new DemoInfo("29", "Night Shift", "First-Person Horror · A Hunter That Guesses", Action,
                "A dark basement, four fuses to find and something that listens. It is never told where you are: it keeps a map of where you may be, which spreads as time passes, empties where it looks and gathers where it hears a noise.",
                "NS_NightShift",
                new[] { "Click: take the mouse, Tab gives it back  ·  WASD: walk  ·  Shift: run  ·  C: sneak  ·  E: hide, set fuses",
                        "Left or T: torch  ·  F: flash that blinds it, a third of the battery  ·  Right or G: throw a can  ·  M: its mind" },
                "Show what it believes and throw a can: the red stain jumps to the noise. Hide in a locker and wait: it cannot see inside, so its doubt " +
                "piles up there until it comes to look. Running is heard from fourteen metres on foot, walking from seven.",
                "The survival horror genre"),
            new DemoInfo("30", "Arena Breach", "First-Person Shooter · Robots That Fight as a Squad", Action,
                "Hold a walled yard against six waves of robots. They share the last place they saw you, pick ground that hides them from there, come out to shoot together and send somebody round your side.",
                "AB_ArenaBreach",
                new[] { "Click: take the mouse, Tab gives it back  ·  WASD: move  ·  Space: jump  ·  Shift or C: slide  ·  Left: shoot  ·  R: reload",
                        "1, 2, 3 or wheel: rifle, scatter, rail  ·  M: what they think  ·  P: autopilot  ·  Enter: again  ·  N: another yard" },
                "Show what they think: green is good ground for one of them, and it changes as you move. Then turn the squad off and they walk straight at you. " +
                "The rifle always kicks the same way, up and then side to side, so you can learn to pull against it.",
                "The arena shooter genre"),
            new DemoInfo("31", "Polar Watch", "Night Survival · Four Senses, One Generator", Action,
                "One night alone at the controls of a polar station, with cameras, three hatches and things that came out of the ice. Each follows one sense: one moves only unwatched, one wants light, one noise, one warmth. The generator cannot run everything, so shutting yourself in is never the answer.",
                "PW_PolarWatch",
                new[] { "A, W, D: west, north and east hatch  ·  Q: heater  ·  Space: screen  ·  1 to 0: camera, or click the map",
                        "On the screen, L: lamp  ·  F: speaker  ·  P: autopilot  ·  M: where they are  ·  Enter: again  ·  N: next night" },
                "When something scratches, look at that airlock to learn who it is, then give it what it wants somewhere else: a lamp for Lantern, a voice for Echo, a cold room for Thaw. " +
                "Rime wants nothing, so it gets the hatch; then look away, or it will never leave.",
                "The night watch survival genre"),
            new DemoInfo("32", "Keep the Light", "Tower Defence · A Way That Changes, a Lamp You Aim", Action,
                "Twenty waves come out of the sea to put out a lighthouse. Towers on the shore stop them and also stand in their way, so where they go is up to you, and so is the beam: whatever it lights is hurt more.",
                "KL_KeepTheLight",
                new[] { "Mouse: aim the beam  ·  Left: build, or choose a tower  ·  1 to 5: which one  ·  U: raise it  ·  X: take it down  ·  Space: call the wave",
                        "Right drag: turn  ·  Wheel: zoom  ·  F: faster  ·  G: the way they take  ·  P: autopilot  ·  Enter: again  ·  N: another shore" },
                "Before building, look at the orange arrows: they are the way everybody would take with a tower there. Make them walk past the same corner twice. " +
                "A spray next to a coil is worth more than two coils, since lightning is double on the wet.",
                "The tower defence genre"),
            new DemoInfo("33", "Borrowed Time", "Deck Builder · Cards That Cost Time", Table,
                "Climb a stopped clock tower with a deck that grows. There are no turns and no energy: each card takes some ticks, and whoever comes due on the clock in the meantime acts. A machine plays hundreds of climbs to tell which cards are too good.",
                "BT_BorrowedTime",
                new[] { "Left or 1 to 9: play a card, then choose at whom  ·  Space: wind, for a new hand  ·  Right: put it back",
                        "P: autopilot  ·  Enter: same tower again  ·  N: another tower" },
                "Rest the mouse on a card: the clock on top shows how far it would go and who would act before it is done. A tap that puts a blow off by two ticks is often worth more than a guard. " +
                "Then press Measure and see which cards the best decks had.",
                "The deck building genre"),
            new DemoInfo("34", "Yes, Speaker", "A Question a Day · Two Answers", Table,
                "A city lives on the back of a beast that never stops walking, and you speak for all of them. One question a day, two answers, and four things that must neither run dry nor run over. When a Speaker falls the city goes on, and remembers.",
                "YS_YesSpeaker",
                new[] { "Lean to one side to see an answer, click to give it  ·  A, D or arrows: answer at once",
                        "P: autopilot  ·  N: another city" },
                "The dots under the four pictures say how much an answer will change, never which way. Some answers are promises, and the ribbon says when they come due, for you or for whoever comes next. " +
                "Losing is part of it: three of the eleven endings can only be reached by a city with a memory.",
                "The narrative card swiping genre"),
            new DemoInfo("35", "High Water", "One Minute · Many Days", Action,
                "The river is over the wall. In one minute, carry what you can to the attic: water, tools, your family. Then the house floats away, and you live on what you saved, one page of the diary at a time.",
                "HW_HighWater",
                new[] { "WASD: run  ·  Space or click: grab, and climb the ladder  ·  P: autopilot  ·  N: another house",
                        "In the attic, click under each person: water, food, medicine, take the door  ·  1-3: answer  ·  Enter: next day" },
                "You have two arms and four places in them, and the more you carry the slower you go. There are three ways out, and each needs other things: the hills, a boat called by radio, an engine in the sky. " +
                "The autopilot plans the whole minute, and the lab in the panel says what each thing was worth.",
                "The scavenge and survive genre"),
            new DemoInfo("36", "Late Checkout", "A Timetable · Three Ways Out", Rivals,
                "A hotel with excellent service and no way of leaving. The staff keep to their rounds and the guests to the timetable; you go through the drawers, put things together, and get out by the cellar, the front door or the terrace.",
                "LC_LateCheckout",
                new[] { "WASD: walk  ·  Hold E: look inside, work  ·  C: put together  ·  U: uniform  ·  V: what they see",
                        "Hold T: let time run  ·  Wheel: distance  ·  P: autopilot  ·  N: another stay" },
                "Being seen only matters where you should not be, or doing what you should not. Miss a meal and they all look further. " +
                "The autopilot walks the staff ahead in its mind, a minute and a half of it, and looks for a way through space and time; the red dots are what will be watched in two seconds.",
                "The routine and escape genre"),
            new DemoInfo("37", "Five Firsts", "Evolution · A Creature Editor", Rivals,
                "An island where bodies are tried out. Wild kinds change by themselves, from parents to children; yours you change by hand, at the nest, to do five things that nobody has done. Each asks for another body.",
                "FF_FiveFirsts",
                new[] { "WASD: walk  ·  Hold Space: eat, bite  ·  Tab: change the body, at the nest, by pulling its parts",
                        "Right button: look around  ·  Wheel: distance  ·  Hold T: let time run  ·  P: autopilot  ·  N: another island" },
                "The bars on top say how ready this body is for each thing. Nobody chooses who does well among the wild ones: whoever eats enough leaves children nearly like them, " +
                "and the chart shows where that leads. The lab lives the same start on three islands.",
                "The evolution genre"),
            new DemoInfo("38", "Light Cargo", "Shapes in a Hold · Neighbours · Balance", Rivals,
                "An airship, six islands and six days to pay for it. The hold is in sight, and what goes in it has a shape, a weight and a character: fish wants ice, the cat wants fish, the stove burns the hay, and an anvil at one end leans the whole ship.",
                "LC_LightCargo",
                new[] { "Drag things from the pier to the hold  ·  R or right click: turn  ·  Click an island, then Space: cast off",
                        "Hold T: let time run  ·  Q: pack it for me  ·  P: autopilot  ·  A: go round storms  ·  N: another sky" },
                "A green mark is one thing helping another, and a red one is harm. Things can be moved in the air too. " +
                "The autopilot moves everything about in its head thousands of times, and the lab shows why packing tight is the worst way: everything ends up beside everything.",
                "The packing and trading genres"),
            new DemoInfo("39", "Home Made", "House Builder · People Who Live in It", Rivals,
                "Raise walls, open doors and windows, lay floors and buy furniture for the two people who live there. A house is judged by living in it: each change is tried for two whole days in a blink, and what they walk, wait and miss is its score.",
                "HM_HomeMade",
                new[] { "1 to 8: tools  ·  Click a thing to move it, R: turn, C: colour, X: sell  ·  Z, Y: undo and redo",
                        "Right drag: orbit  ·  V: walls  ·  F: footsteps  ·  P: architect  ·  N, E: another house, empty plot  ·  Space, T: pause, faster" },
                "Each of them only looks at what every thing gives and how long it takes to get there. Move the stove to the other end and see how far they walk. " +
                "The architect knows nothing about houses either: it moves something, lives there two days and keeps it if they were happier.",
                "The life simulation genre"),
            new DemoInfo("40", "Quarter Turn", "Cube Puzzle · Two Ways of Solving It", Table,
                "A cube of coloured layers that turn under the mouse, and a ladder of twelve to climb: each rung says how many moves are enough, and up to eight it is proved that fewer are not. Two of them know the way: one does it as people learn it and the other looks for the shortest.",
                "QT_QuarterTurn",
                new[] { "Drag a tile: turn its layer  ·  Drag outside or right drag: look around  ·  M: hidden faces",
                        "U D L R F B: turn a face, with Shift the other way  ·  Z, Y: undo and redo",
                        "Enter: start again or mix  ·  N: next  ·  Space: stop and go on with the way" },
                "Ask for both ways on the last rung: about a hundred moves in seven stages that make sense, or some twenty that seem to do nothing until the very end. " +
                "On the first rungs the machine says that its way is the shortest, and that is a proof.",
                "Herbert Kociemba, \"The Two-Phase-Algorithm\"; Sebastian Lague, \"Coding Adventure: Rubik's Cube\", for the idea"),
            new DemoInfo("41", "Rainy Sunday", "Three Children · One Babysitter", Rivals,
                "It rains, the parents are back at six, and three children want you at once. Draw on the misted window, tune water glasses, pile up kitchen things for a toy penguin, play hide and seek by ear and keep the candles alive in a power cut. A letter then tells what really happened.",
                "RS_RainySunday",
                new[] { "WASD and mouse: walk and look  ·  Shift: hurry  ·  E: answer, use or hold  ·  Q: in a minute  ·  F: praise  ·  X: leave a game",
                        "In a game: mouse moves your hand, left button acts, right button does the other thing, wheel turns or fine-tunes",
                        "P: autopilot  ·  R: again  ·  N: another Sunday  ·  V: show the air  ·  Tab: free the mouse" },
                "Open one window and nothing happens to the candles. Open a second one on the other side of the flat and they go out. " +
                "Promise a child a minute and watch the clock. Then let the autopilot take a Sunday and read the letter.",
                "Vatavu, Anthony and Wobbrock, \"Gestures as point clouds: a $P recognizer\"; A. P. French, \"In vino veritas\"; Sebastian Lague's family game, for the genre idea"),
            new DemoInfo("42", "Long Way Round", "Needles in Orbit · Sewing From Three Sides", Action,
                "You are the tailor of a planet of quilt, so small that a needle thrown well goes right round it and comes back to your hand. Moth-kind crawl out of tears in the cloth to steal the six buttons that hold it together, and a tear is only sewn by needles that cross it from three different sides.",
                "LW_LongWayRound",
                new[] { "WASD: walk  ·  Mouse: aim  ·  Space: jump  ·  Hold left: draw, let go: throw",
                        "Hold right: catch your needle  ·  E: pins, close  ·  F: mark a target and see both ways to it  ·  G: aim help  ·  V: ride the needle",
                        "P: autopilot  ·  1 2 3: how hard  ·  Enter: again  ·  N: another order  ·  Tab: free the mouse" },
                "From one spot the short way and the long way reach a tear from opposite sides, so two stitches need no walking. " +
                "A needle past half way round turns gold, hits twice as hard and goes through shells. The weevils aim with the same solver you have, from over the horizon.",
                "Sebastian Lague, \"This Little Piggy\", for the genre"),
        };

        public static bool TryGet(string scene, out DemoInfo demo)
        {
            foreach (var d in Demos)
            {
                if (d.Playable && d.Scene == scene)
                {
                    demo = d;
                    return true;
                }
            }
            demo = default;
            return false;
        }
    }
}
