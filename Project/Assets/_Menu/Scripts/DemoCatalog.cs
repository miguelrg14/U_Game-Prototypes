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

        public static readonly string[] Categories = { Arcade, Action };

        public static string CategoryBlurb(string category) => category switch
        {
            Arcade => "One rule, easy to learn, hard to put down",
            _ => "Movement and combat",
        };

        public static Color CategoryColor(string category) => category switch
        {
            Arcade => new Color32(240, 186, 90, 255),
            _ => new Color32(235, 100, 90, 255),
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
