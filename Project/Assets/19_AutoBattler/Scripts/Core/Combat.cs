// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.AutoBattler
{
    /// <summary> A unit in a fight, with its numbers after stars and trait bonuses </summary>
    public sealed class Fighter
    {
        public Piece Piece;
        public int Team, Col, Row;
        public float Hp, MaxHp, Damage, Interval, Armor, Mana, ManaMax, Shield, Burn;
        public int Range;
        public float AttackTimer, MoveTimer, StunTimer;
        public Fighter Target;
        public bool Alive => Hp > 0f;
        // For drawing: where the unit was a moment ago, and a flash when it acts
        public float PrevCol, PrevRow, Flash, CastFlash;
    }

    public sealed class CombatEvent
    {
        public Fighter From, To;
        public string Kind; // "hit", "cast", "die"
        public float Amount;
    }

    /// <summary>
    ///     The fight runs by itself. Each unit picks the nearest enemy, steps one hex towards it along a shortest free
    ///     path, and hits it once in range. Hits and being hit fill mana; a full bar casts the unit's ability. Armour
    ///     takes off a share of damage: armour / (armour + 100)
    /// </summary>
    public sealed class Combat
    {
        public const float Dt = 0.05f, StepTime = 0.45f, TimeLimit = 40f;

        /// <summary> Health in a fight is a share of the roster number, so a round lasts seconds rather than half a minute </summary>
        public const float HpScale = 0.6f;
        public readonly List<Fighter> Fighters = new List<Fighter>();
        public readonly List<CombatEvent> Events = new List<CombatEvent>();
        public float Time;
        public int Winner = -1; // 0, 1, or 2 for a draw at the time limit

        /// <summary> Puts a player's board into the fight; team 1 is mirrored to the top half </summary>
        public void Add(IEnumerable<(Piece piece, int col, int row)> board, int team)
        {
            var list = new List<(Piece piece, int col, int row)>(board);
            var traits = TraitCounts(list.ConvertAll(b => b.piece));
            foreach (var (p, c, r) in list)
            {
                var d = p.Def;
                var f = new Fighter
                {
                    Piece = p, Team = team,
                    Col = team == 0 ? c : Hex.Cols - 1 - c,
                    Row = team == 0 ? r : Hex.Rows - 1 - r,
                    MaxHp = d.Hp * p.Multiplier * HpScale, Damage = d.Damage * p.Multiplier, Interval = d.Interval, Armor = d.Armor,
                    Range = d.Range, ManaMax = d.Mana,
                };
                f.Hp = f.MaxHp;
                int guard = Roster.TraitLevel(traits[(int)Trait.Guard]), swift = Roster.TraitLevel(traits[(int)Trait.Swift]);
                int arcane = Roster.TraitLevel(traits[(int)Trait.Arcane]), blaze = Roster.TraitLevel(traits[(int)Trait.Blaze]);
                f.Armor += guard == 1 ? 25 : guard == 2 ? 60 : 0;
                f.Interval /= swift == 1 ? 1.2f : swift == 2 ? 1.45f : 1f;
                f.Mana = arcane == 1 ? 30 : arcane == 2 ? 60 : 0;
                f.Burn = blaze == 1 ? 0.03f : blaze == 2 ? 0.06f : 0f;
                f.PrevCol = f.Col;
                f.PrevRow = f.Row;
                f.AttackTimer = f.Interval * 0.5f;
                Fighters.Add(f);
            }
        }

        /// <summary> How many different units of each trait a board has </summary>
        public static int[] TraitCounts(IEnumerable<Piece> pieces)
        {
            var counts = new int[4];
            var seen = new HashSet<int>();
            foreach (var p in pieces)
            {
                if (!seen.Add(p.Def.Id)) continue;
                counts[(int)p.Def.A]++;
                counts[(int)p.Def.B]++;
            }
            return counts;
        }

        public bool Over => Winner >= 0;

        public void Step()
        {
            if (Over) return;
            Events.Clear();
            Time += Dt;
            foreach (var f in Fighters)
            {
                if (!f.Alive) continue;
                f.Flash = Math.Max(0f, f.Flash - Dt * 4f);
                f.CastFlash = Math.Max(0f, f.CastFlash - Dt * 2f);
                if (f.StunTimer > 0f)
                {
                    f.StunTimer -= Dt;
                    continue;
                }
                if (f.Target == null || !f.Target.Alive) f.Target = Nearest(f);
                if (f.Target == null) continue;
                int dist = Hex.Distance(f.Col, f.Row, f.Target.Col, f.Target.Row);
                if (dist <= f.Range)
                {
                    f.AttackTimer -= Dt;
                    if (f.AttackTimer <= 0f)
                    {
                        f.AttackTimer += f.Interval;
                        Hit(f, f.Target, f.Damage, true);
                        f.Mana += 10f;
                        if (f.Mana >= f.ManaMax)
                        {
                            f.Mana = 0f;
                            Cast(f);
                        }
                    }
                }
                else
                {
                    f.MoveTimer -= Dt;
                    if (f.MoveTimer <= 0f)
                    {
                        f.MoveTimer = StepTime;
                        StepTowards(f, f.Target);
                    }
                }
            }
            int alive0 = 0, alive1 = 0;
            foreach (var f in Fighters)
                if (f.Alive)
                {
                    if (f.Team == 0) alive0++;
                    else alive1++;
                }
            if (alive0 == 0 || alive1 == 0) Winner = alive0 > 0 ? 0 : alive1 > 0 ? 1 : 2;
            else if (Time >= TimeLimit) Winner = 2;
        }

        public int Survivors(int team)
        {
            int n = 0;
            foreach (var f in Fighters)
                if (f.Alive && f.Team == team) n++;
            return n;
        }

        Fighter Nearest(Fighter f)
        {
            Fighter best = null;
            int bestDist = int.MaxValue;
            foreach (var o in Fighters)
            {
                if (!o.Alive || o.Team == f.Team) continue;
                int d = Hex.Distance(f.Col, f.Row, o.Col, o.Row);
                // Ties go to the weaker one, so focus fire happens on its own
                if (d < bestDist || d == bestDist && best != null && o.Hp < best.Hp)
                {
                    bestDist = d;
                    best = o;
                }
            }
            return best;
        }

        bool Occupied(int c, int r)
        {
            foreach (var o in Fighters)
                if (o.Alive && o.Col == c && o.Row == r) return true;
            return false;
        }

        /// <summary> Breadth-first search over free hexes from the target outwards; step to the neighbour closest along it </summary>
        void StepTowards(Fighter f, Fighter target)
        {
            var dist = new int[Hex.Cols, Hex.Rows];
            for (int c = 0; c < Hex.Cols; c++)
                for (int r = 0; r < Hex.Rows; r++)
                    dist[c, r] = -1;
            var queue = new Queue<(int, int)>();
            dist[target.Col, target.Row] = 0;
            queue.Enqueue((target.Col, target.Row));
            while (queue.Count > 0)
            {
                var (c, r) = queue.Dequeue();
                foreach (var (nc, nr) in Hex.Neighbours(c, r))
                {
                    if (dist[nc, nr] >= 0) continue;
                    bool self = nc == f.Col && nr == f.Row;
                    if (!self && Occupied(nc, nr)) continue;
                    dist[nc, nr] = dist[c, r] + 1;
                    if (!self) queue.Enqueue((nc, nr));
                }
            }
            (int c, int r) best = (f.Col, f.Row);
            int bestD = dist[f.Col, f.Row] < 0 ? int.MaxValue : dist[f.Col, f.Row];
            foreach (var (nc, nr) in Hex.Neighbours(f.Col, f.Row))
            {
                if (Occupied(nc, nr) || dist[nc, nr] < 0) continue;
                if (dist[nc, nr] < bestD)
                {
                    bestD = dist[nc, nr];
                    best = (nc, nr);
                }
            }
            if (best == (f.Col, f.Row))
            {
                // Path blocked: at least move to a free hex nearer as the crow flies
                int now = Hex.Distance(f.Col, f.Row, target.Col, target.Row);
                foreach (var (nc, nr) in Hex.Neighbours(f.Col, f.Row))
                    if (!Occupied(nc, nr) && Hex.Distance(nc, nr, target.Col, target.Row) < now)
                    {
                        best = (nc, nr);
                        break;
                    }
            }
            f.PrevCol = f.Col;
            f.PrevRow = f.Row;
            (f.Col, f.Row) = best;
        }

        void Hit(Fighter from, Fighter to, float amount, bool attack)
        {
            if (!to.Alive) return;
            float dealt = amount * 100f / (100f + to.Armor);
            if (attack && from.Burn > 0f) dealt += to.MaxHp * from.Burn;
            if (to.Shield > 0f)
            {
                float absorbed = Math.Min(to.Shield, dealt);
                to.Shield -= absorbed;
                dealt -= absorbed;
            }
            to.Hp -= dealt;
            to.Mana += 5f;
            to.Flash = 1f;
            Events.Add(new CombatEvent { From = from, To = to, Kind = attack ? "hit" : "spell", Amount = dealt });
            if (!to.Alive) Events.Add(new CombatEvent { From = from, To = to, Kind = "die" });
        }

        void Cast(Fighter f)
        {
            f.CastFlash = 1f;
            float power = f.Piece.Multiplier;
            Events.Add(new CombatEvent { From = f, To = f.Target, Kind = "cast" });
            switch (f.Piece.Def.Ability)
            {
                case Ability.Shield:
                    f.Shield += 120f * power;
                    break;
                case Ability.Fireball:
                    // The target and every enemy next to it
                    foreach (var o in Fighters)
                        if (o.Alive && o.Team != f.Team && Hex.Distance(o.Col, o.Row, f.Target.Col, f.Target.Row) <= 1)
                            Hit(f, o, 180f * power, false);
                    break;
                case Ability.Flurry:
                    for (int i = 0; i < 3; i++) Hit(f, f.Target, f.Damage * 0.8f, true);
                    break;
                case Ability.Heal:
                {
                    Fighter weakest = null;
                    foreach (var o in Fighters)
                        if (o.Alive && o.Team == f.Team && (weakest == null || o.Hp / o.MaxHp < weakest.Hp / weakest.MaxHp)) weakest = o;
                    if (weakest != null) weakest.Hp = Math.Min(weakest.MaxHp, weakest.Hp + 130f * power);
                    break;
                }
                case Ability.Stun:
                    Hit(f, f.Target, 120f * power, false);
                    f.Target.StunTimer = 1.5f + 0.5f * f.Piece.Stars;
                    break;
                case Ability.Quake:
                    foreach (var o in Fighters)
                        if (o.Alive && o.Team != f.Team && Hex.Distance(o.Col, o.Row, f.Col, f.Row) <= 2)
                        {
                            Hit(f, o, 110f * power, false);
                            o.StunTimer = Math.Max(o.StunTimer, 0.6f);
                        }
                    break;
            }
        }

        /// <summary> Runs a whole fight; returns the winner (2 for a draw) </summary>
        public int Run()
        {
            while (!Over) Step();
            return Winner;
        }
    }
}
