// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.BorrowedTime
{
    public enum Foe { Rat, Sentry, Moth, Stoker, Crab, Pendulum, Bell, Escapement }
    public enum Relic { Spring, Apron, OilCan, Pocket, Bandage, Magnet, Flint }

    /// <summary> What one of them does next, and how long it takes to get to it </summary>
    public sealed class Move
    {
        public int Wait, Damage, Hits = 1, Guard, Might, Rust, Junk;
        public string Text => Damage > 0 ? Hits > 1 ? $"{Damage}×{Hits}" : Damage.ToString() : Junk > 0 ? "grit" : Might > 0 ? "might" : "guard";
    }

    public sealed class FoeType
    {
        public string Name;
        public int Life;
        public Move[] Moves;

        public static readonly FoeType[] All =
        {
            new FoeType { Name = "Cog Rat", Life = 19, Moves = new[] { new Move { Wait = 4, Damage = 5 }, new Move { Wait = 5, Damage = 7 } } },
            new FoeType { Name = "Sentry", Life = 38, Moves = new[] { new Move { Wait = 6, Damage = 11 }, new Move { Wait = 3, Guard = 6 } } },
            new FoeType { Name = "Dust Moth", Life = 27, Moves = new[] { new Move { Wait = 4, Junk = 1 }, new Move { Wait = 5, Damage = 3, Hits = 3 } } },
            new FoeType { Name = "Stoker", Life = 44, Moves = new[] { new Move { Wait = 4, Might = 2 }, new Move { Wait = 4, Damage = 6 }, new Move { Wait = 4, Damage = 6 } } },
            new FoeType { Name = "Rust Crab", Life = 34, Moves = new[] { new Move { Wait = 5, Damage = 7, Rust = 1 }, new Move { Wait = 3, Guard = 9 }, new Move { Wait = 5, Damage = 9 } } },
            new FoeType { Name = "Pendulum", Life = 92, Moves = new[] { new Move { Wait = 8, Damage = 17 }, new Move { Wait = 4, Damage = 4, Hits = 2 }, new Move { Wait = 3, Might = 2 } } },
            new FoeType { Name = "Bell", Life = 50, Moves = new[] { new Move { Wait = 5, Damage = 7, Rust = 1 }, new Move { Wait = 6, Damage = 11 } } },
            new FoeType
            {
                Name = "The Escapement", Life = 205,
                Moves = new[]
                {
                    new Move { Wait = 5, Damage = 11 }, new Move { Wait = 4, Junk = 2 }, new Move { Wait = 6, Damage = 5, Hits = 3 },
                    new Move { Wait = 4, Guard = 16, Might = 2 }, new Move { Wait = 9, Damage = 24 },
                },
            },
        };
    }

    public struct Enemy
    {
        public Foe Kind;
        public int Life, Guard, Might, Rust, Burn, Turn;
        /// <summary> The tick at which it will do it </summary>
        public int Next;
        public FoeType Type => FoeType.All[(int)Kind];
        public Move Move => Type.Moves[Turn % Type.Moves.Length];
        public bool Alive => Life > 0;
    }

    /// <summary> Something to show: who, what and how much </summary>
    public readonly struct Beat
    {
        public readonly string What;
        public readonly int Who, Amount, Tick; // who: −1 is the player
        public Beat(string what, int who, int amount, int tick) { What = what; Who = who; Amount = amount; Tick = tick; }
    }

    /// <summary>
    ///     One fight. There are no turns: a card costs ticks, the clock runs that far, and whoever comes due on the way acts.
    ///     It can be copied, which is all a machine needs to try things out
    /// </summary>
    public sealed class Fight
    {
        public const int Pulse = 4; // burns bite every so many ticks

        public int Life, Most, Guard, Might, Rust, Clock, Wound, Played, HandSize = 5, WindCost = 3, Hurt, Attacks;
        public bool Flint;
        public Enemy[] Foes;
        public List<Card> Hand = new List<Card>(), Pile = new List<Card>(), Discard = new List<Card>();
        /// <summary> Null in the copies a machine plays with </summary>
        public List<Beat> Beats = new List<Beat>();
        /// <summary> A copy must not know what is about to be drawn: it only counts how many would be </summary>
        public int Unknown;
        bool blind;
        Random random;

        public bool Won
        {
            get
            {
                foreach (var f in Foes) if (f.Alive) return false;
                return true;
            }
        }
        public bool Lost => Life <= 0;
        public bool Over => Lost || Won;

        Fight() { }

        public Fight(List<Card> deck, int life, int most, Foe[] foes, ICollection<Relic> relics, int seed, float tough = 1f)
        {
            random = new Random(seed);
            Life = life;
            Most = most;
            Pile.AddRange(deck);
            Shuffle(Pile);
            Foes = new Enemy[foes.Length];
            for (int i = 0; i < foes.Length; i++)
            {
                var t = FoeType.All[(int)foes[i]];
                Foes[i] = new Enemy { Kind = foes[i], Life = (int)Math.Round(t.Life * tough), Turn = foes.Length > 1 && t.Moves.Length > 1 ? i : 0 };
                Foes[i].Next = Foes[i].Move.Wait + i + (relics.Contains(Relic.Magnet) ? 2 : 0);
            }
            if (relics.Contains(Relic.Spring)) Might = 1;
            if (relics.Contains(Relic.Apron)) Guard = 8;
            if (relics.Contains(Relic.OilCan)) WindCost = 2;
            if (relics.Contains(Relic.Pocket)) HandSize = 6;
            Flint = relics.Contains(Relic.Flint);
            Draw(HandSize);
        }

        /// <summary> A copy for thinking: the same table, with the pile face down </summary>
        public Fight Copy()
        {
            var f = new Fight();
            f.Set(this);
            return f;
        }

        public void Set(Fight o)
        {
            (Life, Most, Guard, Might, Rust, Clock, Wound, Played) = (o.Life, o.Most, o.Guard, o.Might, o.Rust, o.Clock, o.Wound, o.Played);
            (HandSize, WindCost, Hurt, Attacks, Flint, Unknown) = (o.HandSize, o.WindCost, o.Hurt, o.Attacks, o.Flint, o.Unknown);
            if (Foes == null || Foes.Length != o.Foes.Length) Foes = new Enemy[o.Foes.Length];
            Array.Copy(o.Foes, Foes, Foes.Length);
            Hand.Clear();
            Hand.AddRange(o.Hand);
            Beats = null;
            blind = true;
        }

        void Shuffle(List<Card> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int k = random.Next(i + 1);
                (l[i], l[k]) = (l[k], l[i]);
            }
        }

        void Draw(int n)
        {
            if (blind)
            {
                Unknown += n;
                return;
            }
            for (; n > 0 && Hand.Count < 9; n--)
            {
                if (Pile.Count == 0)
                {
                    (Pile, Discard) = (Discard, Pile);
                    Shuffle(Pile);
                }
                if (Pile.Count == 0) return;
                Hand.Add(Pile[Pile.Count - 1]);
                Pile.RemoveAt(Pile.Count - 1);
            }
        }

        // ───────────────────────────── What the player does ─────────────────────────────

        /// <summary> What one blow of a card would do to somebody, before guard </summary>
        public int Blow(Card c, int target)
        {
            int d = c.Twist == Twist.FromGuard ? Guard : c.Damage;
            if (c.Twist == Twist.Finisher) d += 3 * Played;
            if (c.Twist == Twist.Late) d += Clock - Wound;
            d += Might;
            if (c.Twist == Twist.Counter && target >= 0 && Foes[target].Next - Clock <= 2) d *= 2;
            if (target >= 0 && Foes[target].Rust > 0) d = d * 3 / 2;
            return d;
        }

        public bool Play(int index, int target)
        {
            if (Over || index < 0 || index >= Hand.Count) return false;
            var c = Hand[index];
            if (c.Aimed && (target < 0 || target >= Foes.Length || !Foes[target].Alive)) return false;
            Hand.RemoveAt(index);
            for (int i = 0; i < Foes.Length; i++)
            {
                if (!Foes[i].Alive || !(c.All || i == target)) continue;
                if (c.Attack)
                {
                    for (int h = 0; h < c.Hits && Foes[i].Alive; h++) Strike(i, Blow(c, i));
                    if (Flint && Foes[i].Alive) Foes[i].Burn++;
                }
                if (!Foes[i].Alive) continue;
                Foes[i].Next += c.Delay;
                Foes[i].Rust += c.Rust;
                Foes[i].Burn += c.Burn;
                if (c.Delay > 0) Beats?.Add(new Beat("delay", i, c.Delay, Clock));
            }
            if (c.Guard > 0)
            {
                Guard += c.Guard;
                Beats?.Add(new Beat("guard", -1, c.Guard, Clock));
            }
            Might += c.Might;
            if (c.Heal > 0)
            {
                int before = Life;
                Life = Math.Min(Most, Life + c.Heal);
                Beats?.Add(new Beat("heal", -1, Life - before, Clock));
            }
            Played++;
            if (!c.Spent) Discard.Add(c);
            if (Won) return true;
            Run(c.Cost);
            if (!Over) Draw(c.Draw);
            return true;
        }

        void Strike(int i, int damage)
        {
            ref var f = ref Foes[i];
            if (f.Rust > 0) f.Rust--;
            int stopped = Math.Min(f.Guard, damage);
            f.Guard -= stopped;
            f.Life = Math.Max(0, f.Life - damage + stopped);
            Beats?.Add(new Beat("hit", i, damage - stopped, Clock));
        }

        /// <summary> Lets go of the hand and takes a new one. It takes time too, and the guard is gone when it ends </summary>
        public bool Wind()
        {
            if (Over) return false;
            if (!blind) foreach (var c in Hand) Discard.Add(c);
            Hand.Clear();
            Run(WindCost);
            Guard = 0;
            Wound = Clock;
            Played = 0;
            if (!Over) Draw(HandSize);
            return true;
        }

        // ───────────────────────────── The clock ─────────────────────────────

        void Run(int ticks)
        {
            for (; ticks > 0 && !Over; ticks--)
            {
                Clock++;
                if (Clock % Pulse == 0)
                    for (int i = 0; i < Foes.Length; i++)
                    {
                        if (!Foes[i].Alive || Foes[i].Burn == 0) continue;
                        Beats?.Add(new Beat("burn", i, Foes[i].Burn, Clock));
                        Foes[i].Life = Math.Max(0, Foes[i].Life - Foes[i].Burn);
                        Foes[i].Burn--;
                    }
                for (int i = 0; i < Foes.Length && !Lost; i++)
                    if (Foes[i].Alive && Foes[i].Next <= Clock) Act(i);
            }
        }

        /// <summary> What it would take off with the move it has ready, before guard </summary>
        public int Threat(int i) => Foes[i].Move.Damage == 0 ? 0 : (Foes[i].Move.Damage + Foes[i].Might) * Foes[i].Move.Hits;

        void Act(int i)
        {
            ref var f = ref Foes[i];
            var m = f.Move;
            f.Guard = 0;
            for (int h = 0; h < m.Hits && m.Damage > 0; h++)
            {
                int d = m.Damage + f.Might;
                if (Rust > 0) { d = d * 3 / 2; Rust--; }
                int stopped = Math.Min(Guard, d);
                Guard -= stopped;
                Life = Math.Max(0, Life - d + stopped);
                Hurt += d - stopped;
                Beats?.Add(new Beat(d > stopped ? "hurt" : "held", -1, d > stopped ? d - stopped : d, Clock));
            }
            if (m.Damage > 0) Beats?.Add(new Beat("lunge", i, 0, Clock));
            else Beats?.Add(new Beat(m.Junk > 0 ? "junk" : m.Might > 0 ? "might" : "shield", i, m.Junk + m.Might + m.Guard, Clock));
            f.Guard += m.Guard;
            f.Might += m.Might;
            Rust += m.Rust;
            if (!blind) for (int k = 0; k < m.Junk; k++) Discard.Add(Card.Grit);
            f.Turn++;
            f.Next = Clock + f.Move.Wait;
        }
    }
}
