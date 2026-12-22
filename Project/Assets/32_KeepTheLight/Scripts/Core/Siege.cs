// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.KeepTheLight
{
    public enum TowerKind { Harpoon, Mortar, Coil, Spray, Lens }
    public enum Beast { Crawler, Runner, Shell, Mite, Brood, Leviathan }
    public enum Ending { None, Dawn, Dark }

    public sealed class TowerType
    {
        public string Name, Does;
        public int Cost;
        public float Range, Least, Damage, Every;

        public static readonly TowerType[] All =
        {
            new TowerType { Name = "Harpoon", Cost = 30, Range = 3.2f, Damage = 9f, Every = 0.6f, Does = "Fast and cheap. Shells shrug it off" },
            new TowerType { Name = "Mortar", Cost = 75, Range = 5.2f, Least = 1.6f, Damage = 24f, Every = 2f, Does = "Hits everything near where it lands" },
            new TowerType { Name = "Coil", Cost = 85, Range = 2.9f, Damage = 12f, Every = 1.1f, Does = "Jumps between three. Double on the wet" },
            new TowerType { Name = "Spray", Cost = 50, Range = 2.3f, Damage = 0f, Every = 0.25f, Does = "Slows and wets all around it" },
            new TowerType { Name = "Lens", Cost = 110, Range = 3.7f, Damage = 60f, Every = 0f, Does = "Burns more the longer it holds one" },
        };
    }

    public sealed class BeastType
    {
        public float Life, Speed, Armour, Size;
        public int Bounty, Bite;

        public static readonly BeastType[] All =
        {
            new BeastType { Life = 42f, Speed = 1.25f, Size = 0.34f, Bounty = 4, Bite = 1 },
            new BeastType { Life = 26f, Speed = 2.3f, Size = 0.27f, Bounty = 4, Bite = 1 },
            new BeastType { Life = 95f, Speed = 0.85f, Armour = 7f, Size = 0.42f, Bounty = 9, Bite = 2 },
            new BeastType { Life = 11f, Speed = 1.6f, Size = 0.19f, Bounty = 1, Bite = 1 },
            new BeastType { Life = 100f, Speed = 0.95f, Size = 0.44f, Bounty = 6, Bite = 2 },
            new BeastType { Life = 1100f, Speed = 0.6f, Armour = 3f, Size = 0.75f, Bounty = 80, Bite = 10 },
        };
    }

    public sealed class Tower
    {
        public int Cell, Level = 1, Paid;
        public TowerKind Kind;
        public float Wait, Heat, Kick;
        public Vector2 Aim = Vector2.left;
        public Creature Target;
        public float Dealt;

        public TowerType Type => TowerType.All[(int)Kind];
        public float Damage => Type.Damage * Mathf.Pow(1.75f, Level - 1);
        public float Range => Type.Range + 0.35f * (Level - 1);
        public int Jumps => 2 + Level;
        public float Slow => 0.62f - 0.09f * (Level - 1);
        public int UpgradeCost => Level >= 3 ? 0 : Mathf.RoundToInt(Type.Cost * (Level == 1 ? 0.9f : 1.6f));
        public int Worth => Paid * 3 / 4;
    }

    public sealed class Creature
    {
        public Beast Kind;
        public float Life, Most, Wet, Slow = 1f, Hurt;
        public Vector2 At, Way = Vector2.right;
        public int From, To;
        /// <summary> Each walks a bit to its side, or they would all be in a line </summary>
        public float Side;
        public bool Gone;
        public BeastType Type => BeastType.All[(int)Kind];
    }

    public struct Shot
    {
        public TowerKind Kind;
        public Vector2 From, To;
        public float Age, Lasts, Radius;
        internal float Damage;
        internal Tower By;
    }

    /// <summary> One night: twenty waves that walk from the sea to the light, and the towers in between </summary>
    public sealed class Siege
    {
        public const float Dt = 1f / 60f;
        public const int Waves = 20, Light = 20, FirstGold = 170;

        public readonly Coast Coast;
        public readonly List<Tower> Towers = new List<Tower>();
        public readonly List<Creature> Creatures = new List<Creature>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<string> News = new List<string>();
        public int Gold = FirstGold, Lives = Light, Wave;
        public float Time, Rest = 25f;
        public Ending Ending;
        public int Killed;
        /// <summary> Calm, rough or storm: how much more life everything has </summary>
        public readonly int Sea;
        public static readonly float[] Rough = { 0.9f, 1.3f, 1.7f };
        readonly System.Random random;
        readonly Queue<(float wait, Beast kind)> coming = new Queue<(float, Beast)>();
        float next;

        public Siege(int seed, int sea = 1)
        {
            Coast = new Coast(seed);
            Sea = sea;
            random = new System.Random(seed * 7 + 3);
        }

        public int Coming => coming.Count;
        public bool Quiet => coming.Count == 0 && Creatures.Count == 0;

        // ───────────────────────────── Waves ─────────────────────────────

        public static float Toughness(int wave) => 1f + 0.1f * (wave - 1) + 0.02f * (wave - 1) * (wave - 1);

        /// <summary> What comes in a wave. It depends on its number and nothing else, so it can be told beforehand </summary>
        public static List<(Beast kind, int count)> Plan(int wave)
        {
            var plan = new List<(Beast, int)>();
            if (wave % 10 == 0) { plan.Add((Beast.Leviathan, wave / 10)); plan.Add((Beast.Mite, wave)); return plan; }
            switch (wave % 5)
            {
                case 1: plan.Add((Beast.Crawler, 7 + wave)); break;
                case 2: plan.Add((Beast.Runner, 6 + wave)); if (wave > 5) plan.Add((Beast.Crawler, wave / 2)); break;
                case 3: plan.Add((Beast.Mite, 14 + 2 * wave)); if (wave > 5) plan.Add((Beast.Brood, wave / 3)); break;
                case 4: plan.Add((Beast.Shell, 3 + wave / 2)); if (wave > 5) plan.Add((Beast.Runner, wave / 2)); break;
                default: plan.Add((Beast.Brood, 3 + wave / 3)); plan.Add((Beast.Crawler, 4 + wave / 2)); if (wave > 10) plan.Add((Beast.Shell, wave / 3)); break;
            }
            return plan;
        }

        public void Call()
        {
            if (Wave >= Waves || coming.Count > 0 || Ending != Ending.None) return;
            // Those who do not wait are paid for it
            Gold += Mathf.FloorToInt(Mathf.Max(0f, Rest));
            Rest = 0f;
            Wave++;
            var all = new List<Beast>();
            foreach (var (kind, count) in Plan(Wave)) for (int i = 0; i < count; i++) all.Add(kind);
            if (Wave % 10 != 0) for (int i = all.Count - 1; i > 0; i--) { int k = random.Next(i + 1); (all[i], all[k]) = (all[k], all[i]); }
            foreach (var kind in all) coming.Enqueue((kind == Beast.Mite ? 0.28f : kind == Beast.Leviathan ? 2.5f : kind == Beast.Shell ? 1.1f : 0.7f, kind));
            next = 0f;
            News.Add("wave");
        }

        void Spawn(Beast kind, Vector2 at, int from, float toughness, int to = -1)
        {
            var c = new Creature { Kind = kind, From = from, To = to >= 0 ? to : Coast.Next[from], At = at, Side = ((float)random.NextDouble() - 0.5f) * 0.5f };
            c.Life = c.Most = c.Type.Life * toughness;
            Creatures.Add(c);
        }

        // ───────────────────────────── Building ─────────────────────────────

        public bool CanBuild(int cell)
        {
            foreach (var t in Towers) if (t.Cell == cell) return false;
            return Coast.Leaves(cell, Standing());
        }

        IEnumerable<int> Standing()
        {
            foreach (var c in Creatures) { yield return c.From; yield return c.To; }
        }

        public bool Build(int cell, TowerKind kind)
        {
            int cost = TowerType.All[(int)kind].Cost;
            if (Gold < cost || Ending != Ending.None || !CanBuild(cell)) return false;
            Gold -= cost;
            Towers.Add(new Tower { Cell = cell, Kind = kind, Paid = cost });
            Coast.Built[cell] = true;
            Coast.Update();
            News.Add("build");
            return true;
        }

        public bool Upgrade(Tower t)
        {
            int cost = t.UpgradeCost;
            if (cost == 0 || Gold < cost || Ending != Ending.None) return false;
            Gold -= cost;
            t.Paid += cost;
            t.Level++;
            News.Add("upgrade");
            return true;
        }

        public void Sell(Tower t)
        {
            if (Ending != Ending.None || !Towers.Remove(t)) return;
            Gold += t.Worth;
            Coast.Built[t.Cell] = false;
            Coast.Update();
            News.Add("sell");
        }

        public Tower TowerAt(int cell)
        {
            foreach (var t in Towers) if (t.Cell == cell) return t;
            return null;
        }

        // ───────────────────────────── Each step ─────────────────────────────

        public void Step()
        {
            News.Clear();
            if (Ending != Ending.None) return;
            Time += Dt;
            if (Quiet)
            {
                if (Wave >= Waves) { Ending = Ending.Dawn; News.Add("dawn"); return; }
                Rest -= Dt;
                if (Rest <= 0f) Call();
            }
            if (coming.Count > 0)
            {
                next -= Dt;
                if (next <= 0f)
                {
                    var (wait, kind) = coming.Dequeue();
                    Spawn(kind, Coast.Middle(Coast.Start) + new Vector2(-0.4f, 0f), Coast.Start, Toughness(Wave) * Rough[Sea]);
                    next = wait;
                }
            }
            Turn();
            Walk();
            if (Ending != Ending.None) return;
            foreach (var t in Towers) Fire(t);
            Fly();
            Hatch();
            for (int i = Creatures.Count - 1; i >= 0; i--) if (Creatures[i].Gone) Creatures.RemoveAt(i);
            if (Wave > 0 && Quiet && Rest <= 0f && Ending == Ending.None)
            {
                Rest = 15f;
                Gold += 14 + 3 * Wave;
                News.Add("clear");
            }
        }

        void Walk()
        {
            foreach (var c in Creatures)
            {
                c.Wet = Mathf.Max(0f, c.Wet - Dt);
                c.Hurt = Mathf.Max(0f, c.Hurt - Dt * 5f);
                if (c.Wet == 0f) c.Slow = 1f;
                float left = c.Type.Speed * c.Slow * Dt;
                while (left > 0f)
                {
                    Vector2 from = Coast.Middle(c.From), to = Coast.Middle(c.To), way = to - from;
                    var target = to + new Vector2(-way.y, way.x).normalized * c.Side;
                    var gap = target - c.At;
                    float d = gap.magnitude;
                    if (d > 1e-4f) c.Way = gap / d;
                    if (d > left) { c.At += c.Way * left; break; }
                    c.At = target;
                    left -= d;
                    if (c.To == Coast.Goal)
                    {
                        c.Gone = true;
                        Lives = Mathf.Max(0, Lives - c.Type.Bite);
                        News.Add("bite");
                        if (Lives == 0) { Ending = Ending.Dark; News.Add("dark"); return; }
                        break;
                    }
                    c.From = c.To;
                    c.To = Coast.Next[c.From];
                }
            }
        }

        /// <summary> The one nearest to the light, of those within reach </summary>
        Creature Pick(Tower t)
        {
            Creature best = null;
            float least = float.MaxValue;
            var at = Coast.Middle(t.Cell);
            foreach (var c in Creatures)
            {
                if (c.Gone) continue;
                float d = (c.At - at).magnitude;
                if (d > t.Range || d < t.Type.Least) continue;
                float left = Coast.Distance[c.To] + (Coast.Middle(c.To) - c.At).magnitude;
                if (left < least) { least = left; best = c; }
            }
            return best;
        }

        void Fire(Tower t)
        {
            t.Wait -= Dt;
            t.Kick = Mathf.Max(0f, t.Kick - Dt * 6f);
            var at = Coast.Middle(t.Cell);
            if (t.Kind == TowerKind.Spray)
            {
                if (t.Wait > 0f) return;
                t.Wait = t.Type.Every;
                t.Target = null;
                foreach (var c in Creatures)
                {
                    if (c.Gone || (c.At - at).sqrMagnitude > t.Range * t.Range) continue;
                    c.Slow = c.Wet > 0f ? Mathf.Min(c.Slow, t.Slow) : t.Slow;
                    c.Wet = Mathf.Max(c.Wet, 0.8f);
                    t.Target = c;
                }
                return;
            }
            if (t.Kind == TowerKind.Lens)
            {
                // It holds on to the same one, and gets hotter
                if (t.Target == null || t.Target.Gone || (t.Target.At - at).magnitude > t.Range) { t.Target = Pick(t); t.Heat = 0f; }
                if (t.Target == null) return;
                t.Heat = Mathf.Min(1f, t.Heat + Dt / 2.5f);
                t.Aim = (t.Target.At - at).normalized;
                Hit(t, t.Target, t.Damage * (0.12f + 0.88f * t.Heat * t.Heat) * Dt, true);
                return;
            }
            if (t.Wait > 0f) return;
            var target = Pick(t);
            if (target == null) return;
            t.Wait = t.Type.Every;
            t.Kick = 1f;
            t.Aim = (target.At - at).normalized;
            switch (t.Kind)
            {
                case TowerKind.Harpoon:
                    Hit(t, target, t.Damage, false);
                    Shots.Add(new Shot { Kind = t.Kind, From = at, To = target.At, Lasts = 0.09f });
                    News.Add("harpoon");
                    break;
                case TowerKind.Mortar:
                {
                    // Where it will be when it lands, if it walks on
                    const float flight = 0.8f;
                    var to = target.At + target.Way * (target.Type.Speed * target.Slow * flight * 0.85f);
                    Shots.Add(new Shot { Kind = t.Kind, From = at, To = to, Lasts = flight, Radius = 1.05f + 0.15f * (t.Level - 1), Damage = t.Damage, By = t });
                    News.Add("mortar");
                    break;
                }
                case TowerKind.Coil:
                {
                    var from = at;
                    var c = target;
                    struck.Clear();
                    for (int k = 0; k < t.Jumps && c != null; k++)
                    {
                        struck.Add(c);
                        Shots.Add(new Shot { Kind = t.Kind, From = from, To = c.At, Lasts = 0.16f });
                        from = c.At;
                        Hit(t, c, t.Damage * (c.Wet > 0f ? 2f : 1f) * Mathf.Pow(0.85f, k), true);
                        Creature near = null;
                        float least = 2f * 2f;
                        foreach (var o in Creatures)
                        {
                            float d = (o.At - from).sqrMagnitude;
                            if (!o.Gone && d < least && !struck.Contains(o)) { least = d; near = o; }
                        }
                        c = near;
                    }
                    News.Add("coil");
                    break;
                }
            }
        }

        readonly List<Creature> struck = new List<Creature>();

        void Fly()
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var s = Shots[i];
                s.Age += Dt;
                if (s.Age >= s.Lasts)
                {
                    Shots.RemoveAt(i);
                    if (s.Kind != TowerKind.Mortar || s.Damage == 0f) continue;
                    int n = Creatures.Count; // the young of those that burst are safe from this one
                    for (int k = 0; k < n; k++)
                    {
                        var c = Creatures[k];
                        float d = (c.At - s.To).magnitude - c.Type.Size;
                        if (!c.Gone && d < s.Radius) Hit(s.By, c, s.Damage * (1f - 0.5f * Mathf.Max(0f, d) / s.Radius), false);
                    }
                    Shots.Add(new Shot { Kind = TowerKind.Mortar, From = s.To, To = s.To, Lasts = 0.3f, Radius = s.Radius });
                    News.Add("burst");
                    continue;
                }
                Shots[i] = s;
            }
        }

        void Hit(Tower by, Creature c, float damage, bool through)
        {
            if (c.Gone) return;
            // Armour takes a fixed part of every blow: many small ones do little, and fire and lightning go through it
            if (!through) damage = Mathf.Max(damage * 0.15f, damage - c.Type.Armour);
            if (Lit(c)) damage *= BeamBonus;
            by.Dealt += Mathf.Min(damage, c.Life);
            c.Life -= damage;
            c.Hurt = 1f;
            if (c.Life > 0f) return;
            c.Gone = true;
            Killed++;
            Gold += c.Type.Bounty;
            News.Add("dies");
            if (c.Kind == Beast.Brood) burst.Add(c);
        }

        /// <summary> Four young come out of each brood, once nobody is going through the list </summary>
        void Hatch()
        {
            foreach (var c in burst)
                for (int k = 0; k < 4; k++)
                    Spawn(Beast.Mite, c.At + new Vector2(k % 2 - 0.5f, k / 2 - 0.5f) * 0.25f, c.From, c.Most / c.Type.Life, c.To);
            burst.Clear();
        }

        readonly List<Creature> burst = new List<Creature>();

        // ───────────────────────────── The beam ─────────────────────────────

        public const float BeamHalf = 9f, BeamBonus = 1.5f;
        /// <summary> Where the lamp points; it turns towards <see cref="BeamWant"/> at its own pace </summary>
        public Vector2 Beam = Vector2.left, BeamWant = Vector2.left;

        public bool Lit(Creature c) => Vector2.Angle(Beam, c.At - Coast.Middle(Coast.Goal)) < BeamHalf;

        void Turn()
        {
            float gap = Vector2.SignedAngle(Beam, BeamWant), step = Mathf.Clamp(gap, -110f * Dt, 110f * Dt) * Mathf.Deg2Rad;
            float c = Mathf.Cos(step), s = Mathf.Sin(step);
            Beam = new Vector2(Beam.x * c - Beam.y * s, Beam.x * s + Beam.y * c).normalized;
        }
    }
}
