// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.Brawler
{
    /// <summary>
    ///     A machine opponent that plays through the same pad as a person. It sees the other fighter a few frames late
    ///     (its reaction time), and skill sets how often it reacts well: guards an attack it saw coming, answers a jump
    ///     with the rising strike, punishes a move that missed. Specials are typed as motions, frame by frame
    /// </summary>
    public sealed class Brain
    {
        public float Skill = 0.7f;
        public int Reaction = 12;
        public string Thought = "";
        readonly Random random;
        readonly Queue<Pad> plan = new Queue<Pad>();
        readonly List<(Act act, Move move, int frame, float x, float y, int at)> seen = new List<(Act, Move, int, float, float, int)>();
        int decidedStart = -1, walkDir, walkTimer, blockHold, stance;
        bool willBlock;
        Height blockHeight;

        public Brain(int seed, float skill = 0.7f)
        {
            random = new Random(seed);
            Skill = skill;
        }

        bool Chance(float p) => random.NextDouble() < p;

        public Pad Think(Match m, int me)
        {
            var f = m.F[me];
            var o = m.F[1 - me];
            seen.Add((o.Act, o.Move, o.Frame, o.X, o.Y, m.Frame));
            if (seen.Count > Reaction + 1) seen.RemoveAt(0);
            var s = seen[0]; // what it can know about now
            int fwd = f.Facing, back = -f.Facing;
            float dist = Math.Abs(o.X - f.X);

            if (plan.Count > 0) return plan.Dequeue();
            if (m.RoundEnd >= 0) return new Pad();

            // Combos: a light attack that connected rolls into a bolt or a heavier hit
            if (f.Act == Act.Attack && f.Connected && f.Move.Cancelable && f.Frame >= f.Move.Startup + f.Move.Active - 1)
            {
                if (Chance(Skill))
                {
                    if (Chance(0.5f) && !m.Bolts.Any(b => b.Owner == me)) Type(fwd, true, true, false);
                    else plan.Enqueue(new Pad(0, f.Crouching ? -1 : 0, kick: f.Crouching, heavy: !f.Crouching));
                    Thought = "combo";
                    return plan.Dequeue();
                }
            }

            // Keep guarding for a few frames once it decided to
            if (blockHold > 0 && (f.Free || f.Act == Act.Blockstun))
            {
                blockHold--;
                return new Pad(back, blockHeight == Height.Overhead ? 0 : -1);
            }

            // An attack seen starting within reach: guard it, once per attack, as often as skill allows
            if (s.act == Act.Attack && s.move != null && !s.move.Projectile && s.frame < s.move.Startup + s.move.Active
                && Math.Abs(s.x - f.X) < s.move.Reach + 1.0f)
            {
                int start = s.at - s.frame;
                if (start != decidedStart)
                {
                    decidedStart = start;
                    willBlock = Chance(Skill);
                    blockHeight = s.move.Height;
                }
                if (willBlock && (f.Free || f.Act == Act.Blockstun))
                {
                    blockHold = 10;
                    Thought = $"guards the {s.move.Name.ToLower()}";
                    return new Pad(back, blockHeight == Height.Overhead ? 0 : -1);
                }
            }

            if (!f.Free) return new Pad(back, 0);

            // A bolt coming: jump it when close enough to punish, else guard low
            var bolt = m.Bolts.FirstOrDefault(b => b.Owner != me && Math.Sign(f.X - b.X) == Math.Sign(b.Vx) && Math.Abs(f.X - b.X) < 2.4f);
            if (bolt != null)
            {
                if (dist < 4.5f && Chance(Skill * 0.06f))
                {
                    Thought = "jumps the bolt";
                    return new Pad(fwd, 1);
                }
                if (Chance(Skill * 0.5f)) blockHold = 8;
                return new Pad(back, -1);
            }

            // Someone jumping in: the rising strike catches them
            if ((s.act == Act.Jump || s.act == Act.Attack && s.move != null && s.move.Air) && s.y > 0.4f && Math.Abs(s.x - f.X) < 2.6f)
            {
                if (Chance(Skill * 0.25f))
                {
                    Thought = "anti-air";
                    Type(fwd, false, true, true);
                    return plan.Dequeue();
                }
            }

            // A move that missed and is still recovering: punish it
            if (s.act == Act.Attack && s.move != null && !s.move.Projectile && s.frame >= s.move.Startup + s.move.Active && dist < 1.6f
                && s.move.Total - s.frame > Reaction / 2 + 6)
            {
                if (Chance(Skill * 0.6f))
                {
                    Thought = "punishes";
                    return new Pad(0, 0, heavy: true);
                }
            }

            // Neutral game by distance
            if (dist > 4f)
            {
                if (!m.Bolts.Any(b => b.Owner == me) && Chance(0.015f + Skill * 0.02f))
                {
                    Thought = "zones with a bolt";
                    Type(fwd, true, Chance(0.4f), false);
                    return plan.Dequeue();
                }
                Thought = "closes in";
                return new Pad(fwd, 0);
            }
            if (dist > 1.5f)
            {
                if (--walkTimer <= 0)
                {
                    walkTimer = 15 + random.Next(30);
                    int r = random.Next(10);
                    walkDir = r < 5 ? fwd : r < 8 ? back : 0;
                }
                if (dist < 1.9f && Chance(0.03f))
                {
                    Thought = "pokes";
                    return Chance(0.6f) ? new Pad(0, 0, kick: true) : new Pad(0, -1, kick: true);
                }
                if (Chance(0.004f + Skill * 0.004f))
                {
                    Thought = "jumps in";
                    plan.Enqueue(new Pad(fwd, 1));
                    for (int i = 0; i < 14; i++) plan.Enqueue(new Pad(fwd, 0));
                    plan.Enqueue(new Pad(fwd, 0, kick: true));
                    return plan.Dequeue();
                }
                Thought = "footsies";
                return new Pad(walkDir, 0);
            }
            // Close: most attacks start faster than anyone can react, so a careful fighter guards ahead of time
            if (stance > 0)
            {
                stance--;
                Thought = "holds its guard";
                return new Pad(back, -1);
            }
            if (Chance(0.06f))
            {
                Thought = "jabs";
                return Chance(0.6f) ? new Pad(0, 0, light: true) : new Pad(0, -1, light: true);
            }
            if (Chance(Skill * 0.15f))
            {
                stance = 20 + random.Next(30);
                return new Pad(back, -1);
            }
            if (Chance(0.015f))
            {
                Thought = "sweeps";
                return new Pad(0, -1, kick: true);
            }
            return new Pad(Chance(0.3f) ? back : 0, 0);
        }

        /// <summary> Queues a special's motion: down, down-forward, forward for the bolt; forward, down, down-forward for the rising strike </summary>
        void Type(int fwd, bool boltMotion, bool heavy, bool rising)
        {
            var steps = rising ? new[] { (fwd, 0), (0, -1), (fwd, -1) } : new[] { (0, -1), (fwd, -1), (fwd, 0) };
            for (int k = 0; k < steps.Length; k++)
                for (int r = 0; r < 2; r++)
                {
                    bool last = k == steps.Length - 1 && r == 1;
                    plan.Enqueue(new Pad(steps[k].Item1, steps[k].Item2, light: last && !heavy, heavy: last && heavy));
                }
        }
    }
}
