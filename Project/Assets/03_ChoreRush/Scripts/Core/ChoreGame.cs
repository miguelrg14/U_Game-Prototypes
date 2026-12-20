// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.ChoreRush
{
    public sealed class Station
    {
        public string Name;
        public char Symbol;
        public Vector2Int Cell;
        public Color Color;
    }

    public sealed class Chore
    {
        public Station Station;
        public float Work;      // seconds of work still needed
        public float TotalWork;
        public float Deadline;  // game time it must be done by
        public float Appeared;
    }

    /// <summary>
    ///     The house: a grid of floor and walls with stations (sink, washer, plants, bin, desk, bed). Travel times
    ///     come from a breadth-first search from every station, done once
    /// </summary>
    public sealed class House
    {
        public const string Plan = @"
###################
#S....#.....#....W#
#.....#.....#.....#
#.....D.....D.....#
#..........P#.....#
###D#########..####
#.....#..........B#
#.....D.....#.....#
#E....#.....D....T#
#.....#.....#.....#
###################";

        public readonly int Width, Height;
        readonly bool[,] floor;
        public readonly List<Station> Stations = new List<Station>();
        public readonly Vector2Int Start;
        readonly Dictionary<Vector2Int, int[,]> distanceFrom = new Dictionary<Vector2Int, int[,]>();

        static readonly Dictionary<char, (string name, Color color)> Kinds = new Dictionary<char, (string, Color)>
        {
            ['S'] = ("Sink", new Color(0.4f, 0.75f, 1f)),
            ['W'] = ("Washer", new Color(0.75f, 0.6f, 1f)),
            ['P'] = ("Plants", new Color(0.45f, 0.85f, 0.45f)),
            ['B'] = ("Bed", new Color(1f, 0.6f, 0.7f)),
            ['T'] = ("Bin", new Color(0.8f, 0.7f, 0.45f)),
            ['E'] = ("Desk", new Color(1f, 0.8f, 0.35f)),
        };

        public House(string plan = Plan)
        {
            var rows = plan.Replace("\r", "").Trim('\n').Split('\n');
            Height = rows.Length;
            Width = rows[0].Length;
            floor = new bool[Width, Height];
            for (int row = 0; row < Height; row++)
                for (int x = 0; x < Width; x++)
                {
                    int y = Height - 1 - row;
                    char c = rows[row][x];
                    floor[x, y] = c != '#';
                    if (Kinds.TryGetValue(c, out var kind))
                        Stations.Add(new Station { Name = kind.name, Symbol = c, Cell = new Vector2Int(x, y), Color = kind.color });
                }
            // The player starts in the middle of the hall
            Start = new Vector2Int(9, 4);
            foreach (var s in Stations) distanceFrom[s.Cell] = Flood(s.Cell);
            distanceFrom[Start] = Flood(Start);
        }

        public bool IsFloor(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height && floor[c.x, c.y];
        public bool IsDoor(Vector2Int c) => IsFloor(c) && (!IsFloor(c + Vector2Int.left) && !IsFloor(c + Vector2Int.right) || !IsFloor(c + Vector2Int.up) && !IsFloor(c + Vector2Int.down));

        static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        int[,] Flood(Vector2Int from)
        {
            var distance = new int[Width, Height];
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++) distance[x, y] = -1;
            var queue = new Queue<Vector2Int>();
            distance[from.x, from.y] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var s in Steps)
                {
                    var n = c + s;
                    if (!IsFloor(n) || distance[n.x, n.y] >= 0) continue;
                    distance[n.x, n.y] = distance[c.x, c.y] + 1;
                    queue.Enqueue(n);
                }
            }
            return distance;
        }

        /// <summary> Steps between a cell and a station (or the start), walking round walls </summary>
        public int Distance(Vector2Int cell, Vector2Int station)
        {
            if (!distanceFrom.TryGetValue(station, out var map)) distanceFrom[station] = map = Flood(station);
            return map[cell.x, cell.y];
        }

        /// <summary> Cells from <paramref name="from"/> to the station, not including the first, following the distance map downhill </summary>
        public List<Vector2Int> Path(Vector2Int from, Vector2Int station)
        {
            var path = new List<Vector2Int>();
            var c = from;
            int d = Distance(c, station);
            if (d < 0) return path;
            while (d > 0)
            {
                foreach (var s in Steps)
                {
                    var n = c + s;
                    if (IsFloor(n) && Distance(n, station) == d - 1)
                    {
                        c = n;
                        break;
                    }
                }
                d--;
                path.Add(c);
            }
            return path;
        }
    }

    public enum ChoreState { Playing, Over }

    /// <summary>
    ///     Chores appear at stations with a deadline. The player walks to a station and works there while standing on
    ///     it. A chore that runs out of time leaves a mess; five messes and the day is over. Chores come more often as
    ///     the day goes on
    /// </summary>
    public sealed class ChoreGame
    {
        public const float WalkSpeed = 4.5f; // cells per second
        public const int MessLimit = 5;

        public readonly House House;
        public readonly List<Chore> Chores = new List<Chore>();
        public ChoreState State { get; private set; } = ChoreState.Playing;
        public float Time { get; private set; }
        public int Done { get; private set; }
        public int Mess { get; private set; }
        public Vector2 Position;           // continuous, in cells
        public Vector2Int Cell;            // the cell the player is on or last reached
        public Station Target { get; private set; }
        readonly Queue<Vector2Int> path = new Queue<Vector2Int>();
        public event Action<Chore> Finished, Missed;

        readonly System.Random random;
        float untilChore = 1f;

        public ChoreGame(int seed, House house = null)
        {
            House = house ?? new House();
            random = new System.Random(seed);
            Cell = House.Start;
            Position = Cell;
        }

        public float Interval => Mathf.Lerp(5f, 1.6f, 1f - Mathf.Exp(-Time / 90f));

        public Chore ChoreAt(Station s)
        {
            foreach (var c in Chores)
                if (c.Station == s) return c;
            return null;
        }

        public IEnumerable<Vector2Int> RemainingPath => path;

        /// <summary> Walk to a station; the walk starts from the cell the player is heading for </summary>
        public void GoTo(Station station)
        {
            Target = station;
            var from = path.Count > 0 ? path.Peek() : NextCell();
            path.Clear();
            foreach (var c in House.Path(from, station.Cell)) path.Enqueue(c);
            if (from != Cell) PushFront(from);
        }

        Vector2Int NextCell() => Vector2Int.RoundToInt(Position);

        void PushFront(Vector2Int c)
        {
            var rest = path.ToArray();
            path.Clear();
            path.Enqueue(c);
            foreach (var r in rest) path.Enqueue(r);
        }

        public void Spawn(Station station, float work, float patience)
        {
            Chores.Add(new Chore { Station = station, Work = work, TotalWork = work, Deadline = Time + patience, Appeared = Time });
        }

        public void Step(float dt)
        {
            if (State != ChoreState.Playing) return;
            Time += dt;

            untilChore -= dt;
            if (untilChore <= 0f)
            {
                untilChore = Interval * (0.7f + 0.6f * (float)random.NextDouble());
                var free = House.Stations.FindAll(s => ChoreAt(s) == null);
                if (free.Count > 0)
                {
                    var station = free[random.Next(free.Count)];
                    Spawn(station, 1.5f + (float)random.NextDouble() * 2f, 14f + (float)random.NextDouble() * 8f);
                }
            }

            // Walk
            float budget = WalkSpeed * dt;
            while (budget > 0f && path.Count > 0)
            {
                Vector2 next = path.Peek();
                float d = Vector2.Distance(Position, next);
                if (d <= budget)
                {
                    Position = next;
                    Cell = path.Dequeue();
                    budget -= d;
                }
                else
                {
                    Position = Vector2.MoveTowards(Position, next, budget);
                    budget = 0f;
                }
            }

            // Work while standing on a station that has a chore
            if (path.Count == 0)
                foreach (var chore in Chores)
                    if (chore.Station.Cell == Cell)
                    {
                        chore.Work -= dt;
                        break;
                    }

            for (int i = Chores.Count - 1; i >= 0; i--)
            {
                var chore = Chores[i];
                if (chore.Work <= 0f)
                {
                    Chores.RemoveAt(i);
                    Done++;
                    Finished?.Invoke(chore);
                }
                else if (Time >= chore.Deadline)
                {
                    Chores.RemoveAt(i);
                    Mess++;
                    Missed?.Invoke(chore);
                    if (Mess >= MessLimit) State = ChoreState.Over;
                }
            }
        }

        public bool Idle => path.Count == 0 && ChoreAt(StationHere) == null;

        Station StationHere
        {
            get
            {
                foreach (var s in House.Stations)
                    if (s.Cell == Cell) return s;
                return null;
            }
        }

        public float TravelTime(Station s) => House.Distance(Cell, s.Cell) / WalkSpeed;
    }

    public enum Policy { Nearest, EarliestDeadline, LeastSlack, NearestInTime }

    /// <summary>
    ///     Picks the next chore when the player is idle. Nearest: least walking. Earliest deadline: the most urgent.
    ///     Least slack: the one with least time to spare once the walk and the work are counted, skipping any that can
    ///     no longer be finished in time. Nearest in time: the nearest of the chores that can still be finished
    /// </summary>
    public static class Scheduler
    {
        public static Station Pick(ChoreGame game, Policy policy)
        {
            Chore best = null;
            float bestScore = float.MaxValue;
            foreach (var chore in game.Chores)
            {
                float travel = game.TravelTime(chore.Station);
                float slack = chore.Deadline - game.Time - travel - chore.Work;
                float score = policy switch
                {
                    Policy.Nearest => travel,
                    Policy.EarliestDeadline => chore.Deadline,
                    Policy.LeastSlack => slack < 0f ? float.MaxValue / 2f : slack,
                    _ => slack < 0f ? float.MaxValue / 2f : travel,
                };
                if (score < bestScore)
                {
                    bestScore = score;
                    best = chore;
                }
            }
            return best?.Station;
        }

        /// <summary> Plays a whole day with a policy and returns chores done and how long it lasted </summary>
        public static (int done, float time) Play(int seed, Policy policy, float limit = 600f)
        {
            var game = new ChoreGame(seed);
            const float dt = 1f / 30f;
            while (game.State == ChoreState.Playing && game.Time < limit)
            {
                if (game.Idle)
                {
                    var next = Pick(game, policy);
                    if (next != null) game.GoTo(next);
                }
                game.Step(dt);
            }
            return (game.Done, game.Time);
        }
    }
}
