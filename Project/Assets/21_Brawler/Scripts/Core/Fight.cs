// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.Brawler
{
    public enum Act { Idle, Walk, Crouch, Jump, Attack, Hitstun, Blockstun, Knockdown, KO }
    public enum Height { High, Mid, Low, Overhead }

    /// <summary> One frame of a controller: direction in screen terms (-1 left, +1 right; -1 down, +1 up) and three buttons </summary>
    public struct Pad
    {
        public int X, Y;
        public bool Light, Heavy, Kick;

        public Pad(int x, int y, bool light = false, bool heavy = false, bool kick = false)
        {
            X = x;
            Y = y;
            Light = light;
            Heavy = heavy;
            Kick = kick;
        }

        /// <summary> The direction as a number-pad digit seen from a fighter facing right (6 forward, 2 down, 3 down-forward) </summary>
        public int Numpad(int facing) => 5 + X * facing + Y * 3;
    }

    /// <summary>
    ///     A move's frame data. Startup frames come before the hitbox, active frames carry it, recovery frames leave the
    ///     fighter open. The hitbox runs from the body forwards to Reach, between Low and High above the feet
    /// </summary>
    public sealed class Move
    {
        public string Name;
        public int Startup, Active, Recovery, Damage, Hitstun, Blockstun, Invulnerable;
        public Height Height;
        public float Reach, Low, High, Push = 0.25f, Rise;
        public bool Cancelable, Knockdown, Launch, Projectile, Special, Air;
        public float ProjectileSpeed;
        public int Total => Startup + Active + Recovery;

        public static readonly Move Jab = new Move { Name = "Jab", Startup = 4, Active = 2, Recovery = 7, Damage = 5, Hitstun = 15, Blockstun = 11, Height = Height.High, Reach = 1.25f, Low = 1.2f, High = 1.6f, Cancelable = true };
        public static readonly Move Strong = new Move { Name = "Strong punch", Startup = 7, Active = 3, Recovery = 16, Damage = 10, Hitstun = 20, Blockstun = 14, Height = Height.High, Reach = 1.45f, Low = 0.95f, High = 1.55f, Push = 0.4f };
        public static readonly Move Kick = new Move { Name = "Mid kick", Startup = 8, Active = 3, Recovery = 15, Damage = 9, Hitstun = 18, Blockstun = 13, Height = Height.Mid, Reach = 1.65f, Low = 0.5f, High = 1.0f, Push = 0.35f };
        public static readonly Move LowJab = new Move { Name = "Low jab", Startup = 4, Active = 2, Recovery = 8, Damage = 4, Hitstun = 14, Blockstun = 10, Height = Height.Mid, Reach = 1.2f, Low = 0.55f, High = 0.9f, Cancelable = true };
        public static readonly Move Sweep = new Move { Name = "Sweep", Startup = 8, Active = 3, Recovery = 21, Damage = 9, Hitstun = 20, Blockstun = 12, Height = Height.Low, Reach = 1.7f, Low = 0f, High = 0.35f, Knockdown = true };
        public static readonly Move Upper = new Move { Name = "Crouching upper", Startup = 6, Active = 4, Recovery = 18, Damage = 9, Hitstun = 18, Blockstun = 12, Height = Height.Mid, Reach = 1.05f, Low = 1.0f, High = 2.2f };
        public static readonly Move AirKick = new Move { Name = "Air kick", Startup = 5, Active = 30, Recovery = 0, Damage = 8, Hitstun = 18, Blockstun = 12, Height = Height.Overhead, Reach = 1.2f, Low = -0.3f, High = 0.7f, Air = true };
        public static readonly Move Bolt = new Move { Name = "Bolt", Startup = 12, Active = 1, Recovery = 26, Damage = 8, Hitstun = 18, Blockstun = 13, Height = Height.Mid, Low = 0.9f, High = 1.3f, Projectile = true, Special = true, ProjectileSpeed = 0.12f };
        public static readonly Move FastBolt = new Move { Name = "Fast bolt", Startup = 12, Active = 1, Recovery = 30, Damage = 8, Hitstun = 18, Blockstun = 13, Height = Height.Mid, Low = 0.9f, High = 1.3f, Projectile = true, Special = true, ProjectileSpeed = 0.19f };
        public static readonly Move Rising = new Move { Name = "Rising strike", Startup = 3, Active = 10, Recovery = 28, Damage = 13, Hitstun = 30, Blockstun = 16, Height = Height.Mid, Reach = 1.05f, Low = 0.5f, High = 2.6f, Invulnerable = 7, Launch = true, Special = true, Rise = 0.17f };

        public static readonly Move[] All = { Jab, Strong, Kick, LowJab, Sweep, Upper, AirKick, Bolt, FastBolt, Rising };
    }

    public sealed class Fighter
    {
        public const float Width = 0.8f, StandHeight = 1.8f, CrouchHeight = 1.1f, WalkForward = 0.05f, WalkBack = 0.038f, JumpSpeed = 0.2f, Gravity = 0.011f;
        public string Name;
        public float X, Y, Vx, Vy;
        public int Facing = 1, Hp = 100, Frame, Stun, Combo, Invulnerable;
        public Act Act;
        public Move Move;
        public bool Connected, Crouching;
        public Pad Pad, Previous, Buffered;
        public readonly List<Pad> History = new List<Pad>();

        public bool Airborne => Y > 0f || Act == Act.Jump;
        public float Height => Crouching ? CrouchHeight : StandHeight;

        /// <summary> Free to start something: standing, walking or crouching </summary>
        public bool Free => Act == Act.Idle || Act == Act.Walk || Act == Act.Crouch;

        public bool Pressed(Func<Pad, bool> button) => button(Pad) && !button(Previous) || button(Buffered);

        public bool Active => Act == Act.Attack && Move != null && !Move.Projectile && Frame >= Move.Startup && Frame < Move.Startup + Move.Active;
        public bool Recovering => Act == Act.Attack && Move != null && Frame >= Move.Startup + Move.Active;

        /// <summary> Did the last frames hold these directions in order, as the fighter faces? Gaps are allowed </summary>
        public bool Motion(params int[] steps)
        {
            int k = steps.Length - 1;
            for (int i = History.Count - 1; i >= 0 && i >= History.Count - 16; i--)
                if (History[i].Numpad(Facing) == steps[k] && --k < 0) return true;
            return false;
        }

        public Fighter Clone()
        {
            var f = (Fighter)MemberwiseClone();
            return f;
        }
    }

    public sealed class Bolt
    {
        public int Owner;
        public float X, Y, Vx;
        public Move Move;
        public bool Alive = true;
    }

    public sealed class FightEvent
    {
        public string Kind; // "hit", "block", "ko", "round", "whiff"
        public int Attacker;
        public float X, Y;
        public int Damage;
        public string Move;
    }

    /// <summary>
    ///     Two fighters at sixty steps a second. Each step reads both pads, starts moves, applies motion, checks hitboxes
    ///     against bodies, and settles hits and blocks. A hit freezes both for a few frames so it reads as a hit
    /// </summary>
    public sealed class Match
    {
        public const int Fps = 60, RoundFrames = 60 * Fps, HitStopFrames = 7;
        public const float StageHalf = 6.5f, MaxGap = 8.4f;
        public readonly Fighter[] F = new Fighter[2];
        public readonly List<Bolt> Bolts = new List<Bolt>();
        public readonly List<FightEvent> Events = new List<FightEvent>();
        public readonly int[] Wins = new int[2];
        public int Round = 1, Timer = RoundFrames, HitStop, RoundEnd = -1, MatchWinner = -1, Frame;
        public string LastAdvantage = "";

        public Match(string a = "Vesna", string b = "Koru")
        {
            F[0] = new Fighter { Name = a };
            F[1] = new Fighter { Name = b };
            ResetRound();
        }

        public void ResetRound()
        {
            for (int i = 0; i < 2; i++)
            {
                var f = F[i];
                f.X = i == 0 ? -2f : 2f;
                f.Y = f.Vx = f.Vy = 0f;
                f.Facing = i == 0 ? 1 : -1;
                f.Hp = 100;
                f.Act = Act.Idle;
                f.Move = null;
                f.Frame = f.Stun = f.Combo = f.Invulnerable = 0;
                f.History.Clear();
            }
            Bolts.Clear();
            Timer = RoundFrames;
            HitStop = 0;
            RoundEnd = -1;
        }

        public bool Over => MatchWinner >= 0;

        public void Step(Pad p0, Pad p1)
        {
            Events.Clear();
            Frame++;
            for (int i = 0; i < 2; i++)
            {
                var f = F[i];
                f.Previous = f.Pad;
                f.Pad = i == 0 ? p0 : p1;
                // Presses during a hit freeze are kept for the first frame after it, so cancels can be typed in time
                if (HitStop > 0)
                {
                    f.Buffered.Light |= f.Pad.Light && !f.Previous.Light;
                    f.Buffered.Heavy |= f.Pad.Heavy && !f.Previous.Heavy;
                    f.Buffered.Kick |= f.Pad.Kick && !f.Previous.Kick;
                }
                f.History.Add(f.Pad);
                if (f.History.Count > 30) f.History.RemoveAt(0);
            }
            if (Over) return;
            if (RoundEnd >= 0)
            {
                // Hold the end of a round for a moment, then the next round or the end of the match
                if (++RoundEnd > 100)
                {
                    if (Wins[0] >= 2 || Wins[1] >= 2) MatchWinner = Wins[0] >= 2 ? 0 : 1;
                    else
                    {
                        Round++;
                        ResetRound();
                    }
                }
                Settle(F[0]);
                Settle(F[1]);
                return;
            }
            if (HitStop > 0)
            {
                HitStop--;
                return;
            }
            for (int i = 0; i < 2; i++) Control(i);
            F[0].Buffered = F[1].Buffered = default;
            for (int i = 0; i < 2; i++) Physics(F[i]);
            Separate();
            for (int i = 0; i < 2; i++) CheckHit(i);
            MoveBolts();
            if (--Timer <= 0) EndRound(F[0].Hp == F[1].Hp ? -1 : F[0].Hp > F[1].Hp ? 0 : 1);
        }

        void Settle(Fighter f)
        {
            // After the round ends fighters only fall and stand
            if (f.Y > 0f || f.Vy != 0f)
            {
                f.Vy -= Fighter.Gravity;
                f.Y = Math.Max(0f, f.Y + f.Vy);
                f.X = Clamp(f.X + f.Vx);
                if (f.Y <= 0f) f.Vy = f.Vx = 0f;
            }
        }

        static float Clamp(float x) => Math.Max(-StageHalf, Math.Min(StageHalf, x));

        // ───────────────────────────── Input to action ─────────────────────────────

        void Control(int i)
        {
            var f = F[i];
            var o = F[1 - i];
            if (f.Invulnerable > 0) f.Invulnerable--;
            switch (f.Act)
            {
                case Act.Hitstun:
                case Act.Blockstun:
                    if (--f.Stun <= 0 && !f.Airborne) Stand(f);
                    if (f.Act != Act.Hitstun) f.Combo = 0;
                    return;
                case Act.Knockdown:
                    if (f.Airborne) return;
                    if (--f.Stun <= 0)
                    {
                        Stand(f);
                        f.Invulnerable = 12; // getting up is safe for a moment
                        f.Combo = 0;
                    }
                    return;
                case Act.KO:
                    return;
                case Act.Attack:
                    f.Frame++;
                    if (f.Move.Air) return; // an air attack lasts until landing
                    if (f.Frame == f.Move.Startup && f.Move.Projectile) Fire(i);
                    if (f.Move.Rise > 0f && f.Frame == f.Move.Startup)
                    {
                        f.Vy = f.Move.Rise;
                        f.Vx = 0.03f * f.Facing;
                    }
                    // A connected light attack can be cancelled into a special or a heavier normal
                    if (f.Connected && f.Move.Cancelable && f.Frame >= f.Move.Startup && TryStart(f, o, true)) return;
                    if (f.Frame >= f.Move.Total && !f.Airborne) Stand(f);
                    return;
                case Act.Jump:
                    if (f.Pressed(p => p.Light) || f.Pressed(p => p.Heavy) || f.Pressed(p => p.Kick)) Begin(f, Move.AirKick);
                    return;
            }

            // Free: face the opponent, then start a move, jump, crouch or walk
            f.Facing = o.X >= f.X ? 1 : -1;
            if (TryStart(f, o, false)) return;
            var pad = f.Pad;
            if (pad.Y > 0)
            {
                f.Act = Act.Jump;
                f.Crouching = false;
                f.Vy = Fighter.JumpSpeed;
                f.Vx = pad.X * 0.06f;
                return;
            }
            f.Crouching = pad.Y < 0;
            if (f.Crouching)
            {
                f.Act = Act.Crouch;
                f.Vx = 0f;
            }
            else if (pad.X != 0)
            {
                f.Act = Act.Walk;
                f.Vx = pad.X == f.Facing ? Fighter.WalkForward * pad.X : Fighter.WalkBack * pad.X;
            }
            else
            {
                f.Act = Act.Idle;
                f.Vx = 0f;
            }
        }

        bool TryStart(Fighter f, Fighter o, bool cancel)
        {
            bool light = f.Pressed(p => p.Light), heavy = f.Pressed(p => p.Heavy), kick = f.Pressed(p => p.Kick);
            if (!light && !heavy && !kick) return false;
            Move m = null;
            // Specials first: forward, down, down-forward is the rising strike; down, down-forward, forward the bolt
            // Ending on forward after down, down-forward reads as the bolt even if forward was held before it
            bool bolt = (light || heavy) && f.Motion(2, 3, 6) && f.Pad.Numpad(f.Facing) == 6;
            if (!bolt && (light || heavy) && f.Motion(6, 2, 3)) m = Move.Rising;
            else if ((light || heavy) && f.Motion(2, 3, 6))
            {
                if (Bolts.Exists(b => b.Owner == Array.IndexOf(F, f))) return false; // one bolt on screen at a time
                m = heavy ? Move.FastBolt : Move.Bolt;
            }
            else if (cancel)
            {
                // Chains: a light attack that landed can roll into a heavier one
                if (heavy) m = f.Crouching ? Move.Upper : Move.Strong;
                else if (kick) m = f.Crouching ? Move.Sweep : Move.Kick;
                else return false;
            }
            else if (f.Pad.Y < 0) m = light ? Move.LowJab : heavy ? Move.Upper : Move.Sweep;
            else m = light ? Move.Jab : heavy ? Move.Strong : Move.Kick;
            f.Crouching = f.Pad.Y < 0 && !m.Special;
            Begin(f, m);
            return true;
        }

        static void Begin(Fighter f, Move m)
        {
            f.Act = Act.Attack;
            f.Move = m;
            f.Frame = 0;
            f.Connected = false;
            if (!m.Air) f.Vx = 0f;
            if (m.Invulnerable > 0) f.Invulnerable = m.Invulnerable;
        }

        static void Stand(Fighter f)
        {
            f.Act = f.Crouching ? Act.Crouch : Act.Idle;
            f.Move = null;
            f.Frame = 0;
            f.Vx = 0f;
        }

        void Fire(int i)
        {
            var f = F[i];
            Bolts.Add(new Bolt { Owner = i, X = f.X + f.Facing * 0.7f, Y = 1.1f, Vx = f.Move.ProjectileSpeed * f.Facing, Move = f.Move });
        }

        // ───────────────────────────── Motion ─────────────────────────────

        void Physics(Fighter f)
        {
            if (f.Act == Act.KO && f.Y <= 0f) return;
            if (f.Airborne || f.Vy != 0f)
            {
                f.Vy -= Fighter.Gravity;
                f.Y += f.Vy;
                if (f.Y <= 0f)
                {
                    f.Y = 0f;
                    f.Vy = 0f;
                    Land(f);
                }
            }
            f.X = Clamp(f.X + f.Vx);
            if ((f.Act == Act.Hitstun || f.Act == Act.Blockstun) && !f.Airborne) f.Vx *= 0.8f; // pushback slides to a stop
        }

        static void Land(Fighter f)
        {
            switch (f.Act)
            {
                case Act.Jump:
                    Stand(f);
                    break;
                case Act.Attack:
                    if (f.Move.Air)
                    {
                        // Landing after an air attack costs a few frames
                        f.Move = Move.AirKick;
                        f.Act = Act.Blockstun;
                        f.Stun = 4;
                    }
                    else if (f.Frame >= f.Move.Total) Stand(f);
                    break;
                case Act.Hitstun:
                    // Hit in the air: fall down
                    f.Act = Act.Knockdown;
                    f.Stun = 36;
                    break;
            }
            f.Vx = f.Act == Act.Attack ? f.Vx : 0f;
        }

        /// <summary> Bodies do not overlap: when they meet, both are pushed apart </summary>
        void Separate()
        {
            var a = F[0];
            var b = F[1];
            // Neither can walk away further than the camera shows: both are drawn back towards the middle
            float spread = Math.Abs(b.X - a.X) - MaxGap;
            if (spread > 0f)
            {
                float toward = Math.Sign(b.X - a.X) * spread / 2f;
                a.X += toward;
                b.X -= toward;
            }
            if (a.Act == Act.Knockdown || b.Act == Act.Knockdown) return;
            float dy = Math.Abs(a.Y - b.Y);
            if (dy > 1.4f) return;
            float dx = b.X - a.X, gap = Fighter.Width - Math.Abs(dx);
            if (gap <= 0f) return;
            float dir = dx == 0f ? (a.Facing > 0 ? 1f : -1f) : Math.Sign(dx);
            a.X = Clamp(a.X - dir * gap / 2f);
            b.X = Clamp(b.X + dir * gap / 2f);
            // Against the edge of the stage the other one is pushed the whole way
            if (Math.Abs(b.X - a.X) < Fighter.Width - 0.01f)
            {
                if (Math.Abs(a.X) >= StageHalf) b.X = a.X + dir * Fighter.Width;
                else a.X = b.X - dir * Fighter.Width;
            }
        }

        // ───────────────────────────── Hits ─────────────────────────────

        /// <summary> Does a box from the body forwards overlap the other's body? </summary>
        public static bool Overlaps(Fighter a, Move m, Fighter d)
        {
            float x0 = a.X + a.Facing * 0.2f, x1 = a.X + a.Facing * m.Reach;
            float lo = Math.Min(x0, x1), hi = Math.Max(x0, x1);
            float bodyLo = d.X - Fighter.Width / 2f, bodyHi = d.X + Fighter.Width / 2f;
            if (hi < bodyLo || lo > bodyHi) return false;
            float y0 = a.Y + m.Low, y1 = a.Y + m.High;
            return y1 >= d.Y && y0 <= d.Y + d.Height;
        }

        void CheckHit(int i)
        {
            var a = F[i];
            var d = F[1 - i];
            if (!a.Active || a.Connected) return;
            if (d.Invulnerable > 0 || d.Act == Act.Knockdown || d.Act == Act.KO) return;
            if (!Overlaps(a, a.Move, d)) return;
            a.Connected = true;
            Resolve(i, a.Move, a.Facing, a.X + a.Facing * a.Move.Reach * 0.8f, a.Y + (a.Move.Low + a.Move.High) / 2f);
            if (!a.Move.Air && !a.Move.Special)
            {
                // Frame advantage: the defender's stun against what the attacker still has to recover
                int left = a.Move.Total - a.Frame;
                int stun = d.Stun;
                LastAdvantage = $"{a.Name}'s {a.Move.Name}: {(stun - left >= 0 ? "+" : "")}{stun - left} on {(d.Act == Act.Blockstun ? "block" : "hit")}";
            }
        }

        /// <summary> Can this fighter guard an attack of this height coming from that side? </summary>
        public static bool Blocks(Fighter d, Height h, int attackFacing)
        {
            if (!(d.Free || d.Act == Act.Blockstun) || d.Airborne) return false;
            bool holdingBack = d.Pad.X == attackFacing; // back means away from the attacker, which is the attacker's facing
            if (!holdingBack) return false;
            bool crouch = d.Pad.Y < 0;
            if (h == Height.Low) return crouch;
            if (h == Height.Overhead) return !crouch;
            return true;
        }

        void Resolve(int attacker, Move m, int facing, float x, float y)
        {
            var d = F[1 - attacker];
            if (Blocks(d, m.Height, facing))
            {
                d.Act = Act.Blockstun;
                d.Crouching = d.Pad.Y < 0;
                d.Stun = m.Blockstun;
                d.Vx = facing * m.Push * 0.35f;
                d.Move = null;
                if (m.Special) Damage(d, 1, attacker);
                Events.Add(new FightEvent { Kind = "block", Attacker = attacker, X = x, Y = y, Move = m.Name });
                HitStop = HitStopFrames / 2;
                return;
            }
            d.Combo++;
            // Each hit after the second in a combo does a little less
            float scale = Math.Max(0.4f, 1f - 0.12f * Math.Max(0, d.Combo - 2));
            int dmg = Math.Max(1, (int)Math.Round(m.Damage * scale));
            Damage(d, dmg, attacker);
            Events.Add(new FightEvent { Kind = "hit", Attacker = attacker, X = x, Y = y, Damage = dmg, Move = m.Name });
            HitStop = HitStopFrames;
            if (d.Act == Act.KO) return;
            d.Move = null;
            d.Vx = facing * m.Push * 0.35f;
            if (m.Launch || d.Airborne)
            {
                d.Act = Act.Hitstun;
                d.Vy = Math.Max(d.Vy, m.Launch ? 0.16f : 0.08f);
                d.Vx = facing * 0.04f;
                d.Stun = m.Hitstun;
            }
            else if (m.Knockdown)
            {
                d.Act = Act.Knockdown;
                d.Stun = 40;
                d.Crouching = false;
            }
            else
            {
                d.Act = Act.Hitstun;
                d.Stun = m.Hitstun;
            }
        }

        void Damage(Fighter d, int amount, int attacker)
        {
            d.Hp = Math.Max(0, d.Hp - amount);
            if (d.Hp > 0) return;
            d.Act = Act.KO;
            d.Vy = Math.Max(d.Vy, 0.1f);
            d.Vx = F[attacker].Facing * 0.05f;
            Events.Add(new FightEvent { Kind = "ko", Attacker = attacker, X = d.X, Y = d.Y + 1f });
            EndRound(attacker);
        }

        void EndRound(int winner)
        {
            if (RoundEnd >= 0) return;
            if (winner >= 0) Wins[winner]++;
            RoundEnd = 0;
            Events.Add(new FightEvent { Kind = "round", Attacker = winner });
        }

        void MoveBolts()
        {
            foreach (var b in Bolts)
            {
                if (!b.Alive) continue;
                b.X += b.Vx;
                if (Math.Abs(b.X) > StageHalf + 1f) b.Alive = false;
                // Two bolts meeting cancel out
                foreach (var o in Bolts)
                    if (o != b && o.Alive && o.Owner != b.Owner && Math.Abs(o.X - b.X) < 0.4f)
                    {
                        o.Alive = b.Alive = false;
                        Events.Add(new FightEvent { Kind = "block", Attacker = b.Owner, X = b.X, Y = b.Y });
                    }
                if (!b.Alive) continue;
                var d = F[1 - b.Owner];
                if (d.Invulnerable > 0 || d.Act == Act.Knockdown || d.Act == Act.KO) continue;
                if (Math.Abs(d.X - b.X) < Fighter.Width / 2f + 0.25f && b.Y >= d.Y && b.Y <= d.Y + d.Height)
                {
                    b.Alive = false;
                    Resolve(b.Owner, b.Move, Math.Sign(b.Vx), b.X, b.Y);
                }
            }
            Bolts.RemoveAll(b => !b.Alive);
        }
    }
}
