// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RuinsQuest
{
    /// <summary> Plays the adventure with the same commands as a person: finds the way, climbs, works out the crate and fights </summary>
    public sealed class Explorer
    {
        readonly Quest quest;
        public List<Vector2Int> Route { get; private set; }
        public List<Vector2Int> Pushes { get; private set; }
        public string Doing { get; private set; } = "";
        Vector2Int goal, pushedFrom;
        int version = -1;
        float age, stuck;
        Vector3 last;

        public Explorer(Quest q) => quest = q;

        Columns World => quest.Ruins.World;

        public Command Think()
        {
            var h = quest.Hero;
            if (h.State == HeroState.Dead || quest.Won) return default;
            var foe = Foe();
            if (foe != null) return Fight(foe);

            foreach (var heart in quest.Hearts)
                if (h.Health < Hero.MaxHealth && (heart.at - h.Position).magnitude < 9f)
                {
                    Doing = "Picking up a heart";
                    return Walk(Columns.CellOf(heart.at), false);
                }
            for (int k = 0; k < Ruins.Keys; k++)
            {
                if (quest.Keys[k]) continue;
                var room = quest.Ruins.KeyRooms[k];
                if (quest.KeyShown(k))
                {
                    Doing = $"Going for the {Quest.KeyName(k).ToLowerInvariant()} key";
                    return Walk(room.KeyAt, true);
                }
                if (room.Kind == RoomKind.Crate && quest.Room == room) return Push(room);
                Doing = room.Kind == RoomKind.Guarded && quest.Room == room ? "Looking for guards" : $"Looking for the {Quest.KeyName(k).ToLowerInvariant()} key";
                var hidden = quest.Guards.Find(g => g.Room == room && g.Alive);
                return Walk(quest.Room == room && hidden != null ? Columns.CellOf(hidden.Position) : Entry(room), true);
            }
            Doing = "Going for the relic";
            return Walk(quest.Ruins.Relic.Middle, true);
        }

        /// <summary> Just inside a room, from the nearest side </summary>
        Vector2Int Entry(Room room)
        {
            var best = room.Middle;
            float near = float.MaxValue;
            for (int i = 0; i < Ruins.Inner; i++)
                foreach (var c in new[] { new Vector2Int(i, 1), new Vector2Int(i, Ruins.Inner - 2), new Vector2Int(1, i), new Vector2Int(Ruins.Inner - 2, i) })
                {
                    var at = room.Corner + c;
                    // In front of a door, where nothing is ever built
                    if (i != Ruins.Inner / 2 || World[at] > 0.1f) continue;
                    float d = (World.Top(at) - quest.Hero.Position).sqrMagnitude;
                    if (d >= near) continue;
                    near = d;
                    best = at;
                }
            return best;
        }

        // ───────────────────────────── Walking ─────────────────────────────

        float Cost(Vector2Int a, Vector2Int b)
        {
            foreach (var d in quest.Ruins.Doors)
                if (!d.Open && System.Array.IndexOf(d.Cells, b) >= 0) return quest.Keys[d.Lock] ? 0f : float.PositiveInfinity;
            float up = World[b] - World[a];
            if (up > Hero.Reach - 0.05f || quest.Ruins.Wall[b.x, b.y] || World[b] >= Ruins.CageHeight && quest.Ruins.Built[b.x, b.y] < World[b]) return float.PositiveInfinity;
            // A cell beside a wall is tight; climbing takes a while
            return up > Hero.Step ? 4f : up < -1f ? 0.5f : 0f;
        }

        Command Walk(Vector2Int to, bool run)
        {
            var h = quest.Hero;
            var here = Columns.CellOf(h.Position);
            age += Quest.Dt;
            stuck = (h.Position - last).magnitude < 0.3f * Quest.Dt && h.State == HeroState.Free ? stuck + Quest.Dt : 0f;
            last = h.Position;
            if (Route == null || goal != to || version != World.Version || age > 2f || stuck > 0.6f)
            {
                goal = to;
                version = World.Version;
                age = stuck = 0f;
                Route = World.Path(here, to, Cost);
            }
            if (Route == null || Route.Count == 0) return default;
            // On to the next cell once this one is under foot
            while (Route.Count > 1 && (Flat(World.Top(Route[0]) - h.Position).magnitude < 0.3f || here == Route[1])) Route.RemoveAt(0);
            var next = World.Top(Route[0]);
            var way = Flat(next - h.Position);
            float up = World[Route[0]] - h.Position.y;
            if (up > Hero.Step && h.Grounded && way.magnitude < 1.3f) return new Command { Move = Straight(way), Jump = way.magnitude < 1.05f };
            return new Command { Move = way.magnitude > 0.05f ? way.normalized : Vector3.zero, Run = run && h.Stamina > 0.35f && up < Hero.Step && Route.Count > 4 };
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static Vector3 Straight(Vector3 v) => Mathf.Abs(v.x) > Mathf.Abs(v.z) ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z));

        // ───────────────────────────── The crate ─────────────────────────────

        Command Push(Room room)
        {
            Doing = "Pushing the crate onto the plate";
            var h = quest.Hero;
            var here = Columns.CellOf(h.Position);
            if (Pushes == null || pushedFrom != room.Crate)
            {
                var plan = room.Has(here) && h.Position.y < 0.3f ? quest.Ruins.Pushes(room, here) : null;
                if (plan == null || plan.Count == 0) return Walk(room.Middle, false);
                Pushes = plan;
                pushedFrom = room.Crate;
            }
            var way = Pushes[0];
            var side = room.Crate - way;
            var to = Flat(World.Top(side) - h.Position);
            var dir = new Vector3(way.x, 0f, way.y);
            // Lined up behind it: lean on it
            float off = Mathf.Abs(Vector3.Dot(to, new Vector3(way.y, 0f, way.x)));
            if (here == side && off < 0.12f || here == side && to.magnitude < 0.15f) return new Command { Move = dir };
            if (here == side) return new Command { Move = to.normalized * 0.5f };
            age += Quest.Dt;
            var path = World.Path(here, side, (a, b) => World[b] > 0.35f || !room.Has(b) ? float.PositiveInfinity : 0f);
            if (path == null || path.Count < 2)
            {
                Pushes = null;
                return Walk(room.Middle, false);
            }
            Route = path;
            goal = side;
            var next = Flat(World.Top(path[1]) - h.Position);
            return new Command { Move = next.normalized };
        }

        // ───────────────────────────── Fighting ─────────────────────────────

        Guard Foe()
        {
            Guard best = null;
            float near = 9f;
            foreach (var g in quest.Guards)
            {
                float d = (g.Position - quest.Hero.Position).magnitude;
                if (!g.Awake || g.Room != quest.Room || d >= near) continue;
                near = d;
                best = g;
            }
            return best;
        }

        Command Fight(Guard foe)
        {
            var h = quest.Hero;
            Doing = foe.Boss ? "Fighting the warden" : "Fighting";
            foreach (var g in quest.Guards)
            {
                if (g.State != GuardState.WindUp || g.Room != quest.Room) continue;
                var from = Flat(h.Position - g.Position);
                float left = g.WindUp - g.Clock;
                if (from.magnitude > g.Range + 0.7f || left > 0.2f) continue;
                // Through the blow, off to the side with more room
                var side = Vector3.Cross(Vector3.up, from.normalized);
                Vector3 a = (from.normalized * 0.4f + side).normalized, b = (from.normalized * 0.4f - side).normalized;
                World.Raycast(h.Position + Vector3.up * 0.5f, a, 4f, out float ra, out _);
                World.Raycast(h.Position + Vector3.up * 0.5f, b, 4f, out float rb, out _);
                return new Command { Move = ra > rb ? a : b, Roll = true, Lock = foe };
            }
            var to = Flat(foe.Position - h.Position);
            bool waits = foe.Boss && foe.State == GuardState.WindUp;
            if (waits) return new Command { Move = to.magnitude < foe.Range + 0.4f ? -to.normalized : Vector3.zero, Lock = foe };
            if (to.magnitude - foe.Radius < 1.4f && Mathf.Abs(foe.Position.y - h.Position.y) < 1.1f) return new Command { Attack = true, Lock = foe };
            if (!World.Sees(h.Position + Vector3.up * 0.4f, foe.Position + Vector3.up * 0.4f) || Mathf.Abs(foe.Position.y - h.Position.y) > 0.4f) return Walk(Columns.CellOf(foe.Position), false);
            return new Command { Move = to.normalized, Lock = foe };
        }
    }
}
