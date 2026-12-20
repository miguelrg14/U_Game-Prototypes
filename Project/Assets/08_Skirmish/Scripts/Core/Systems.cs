// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.Skirmish
{
    /// <summary> Anything that can see and be seen on the ground plane </summary>
    public interface IVisionAgent
    {
        Vector2 Position { get; }
        float VisionRadius { get; }
    }

    /// <summary>
    ///     The squared distance between every unit of team A and every unit of team B, kept as a matrix (rows A,
    ///     columns B), so each pair is measured once per update for both sides and allies are never tested. It reports
    ///     when an enemy comes into or goes out of a unit's sight; a cheap per-axis test skips pairs too far apart
    /// </summary>
    public sealed class VisionMatrix<T> where T : class, IVisionAgent
    {
        public const float Far = float.MaxValue;
        readonly List<T> teamA = new List<T>(), teamB = new List<T>();
        readonly List<List<float>> distances = new List<List<float>>();

        /// <summary> (observer, enemy) </summary>
        public event Action<T, T> Entered, Left;

        public int PairsMeasured { get; private set; }
        public int Count => teamA.Count + teamB.Count;

        public void Add(T unit, int team)
        {
            if (teamA.Contains(unit) || teamB.Contains(unit)) return;
            if (team == 0)
            {
                teamA.Add(unit);
                var row = new List<float>(teamB.Count);
                for (int i = 0; i < teamB.Count; i++) row.Add(Far);
                distances.Add(row);
            }
            else
            {
                teamB.Add(unit);
                foreach (var row in distances) row.Add(Far);
            }
        }

        /// <summary> Every enemy that could see the unit is told it left their sight </summary>
        public void Remove(T unit)
        {
            int r = teamA.IndexOf(unit);
            if (r >= 0)
            {
                for (int c = 0; c < teamB.Count; c++) Removed(unit, teamB[c], distances[r][c]);
                teamA.RemoveAt(r);
                distances.RemoveAt(r);
                return;
            }
            int col = teamB.IndexOf(unit);
            if (col < 0) return;
            for (int row = 0; row < teamA.Count; row++)
            {
                Removed(unit, teamA[row], distances[row][col]);
                distances[row].RemoveAt(col);
            }
            teamB.RemoveAt(col);
        }

        void Removed(T unit, T observer, float d2)
        {
            if (d2 <= observer.VisionRadius * observer.VisionRadius) Left?.Invoke(observer, unit);
        }

        public void Update()
        {
            PairsMeasured = 0;
            for (int r = 0; r < teamA.Count; r++)
            for (int c = 0; c < teamB.Count; c++)
            {
                T a = teamA[r], b = teamB[c];
                float before = distances[r][c];
                float reach = Mathf.Max(a.VisionRadius, b.VisionRadius);
                Vector2 d = a.Position - b.Position;
                float now = Far;
                if (Mathf.Abs(d.x) <= reach && Mathf.Abs(d.y) <= reach)
                {
                    now = d.sqrMagnitude;
                    PairsMeasured++;
                }
                distances[r][c] = now;
                Notify(a, b, before, now);
                Notify(b, a, before, now);
            }
        }

        void Notify(T observer, T target, float before, float now)
        {
            float range = observer.VisionRadius * observer.VisionRadius;
            bool saw = before <= range, sees = now <= range;
            if (!saw && sees) Entered?.Invoke(observer, target);
            else if (saw && !sees) Left?.Invoke(observer, target);
        }
    }

    /// <summary>
    ///     A fixed number of places to work around a resource. Whoever finds them all taken waits in a
    ///     first-come, first-served queue and gets the next spot that frees up
    /// </summary>
    public sealed class HarvestSpots<T> where T : class
    {
        readonly T[] occupants;
        readonly List<T> queue = new List<T>();

        public HarvestSpots(int count) => occupants = new T[Math.Max(1, count)];

        public int Count => occupants.Length;
        public int Waiting => queue.Count;
        public T Occupant(int spot) => occupants[spot];

        public int SpotOf(T who) => Array.IndexOf(occupants, who);
        public int PlaceInQueue(T who) => queue.IndexOf(who);

        /// <summary> A free spot, or −1 and a place at the back of the queue </summary>
        public int Request(T who)
        {
            int own = SpotOf(who);
            if (own >= 0) return own;
            for (int i = 0; i < occupants.Length; i++)
            {
                if (occupants[i] != null) continue;
                occupants[i] = who;
                return i;
            }
            if (!queue.Contains(who)) queue.Add(who);
            return -1;
        }

        /// <summary> Gives up a spot or a place in the queue; the head of the queue takes a freed spot </summary>
        public T Leave(T who)
        {
            queue.Remove(who);
            int spot = SpotOf(who);
            if (spot < 0) return null;
            occupants[spot] = null;
            if (queue.Count == 0) return null;
            T next = queue[0];
            queue.RemoveAt(0);
            occupants[spot] = next;
            return next;
        }
    }

    public static class Selection
    {
        /// <summary> Units of the team inside the box spanned by two corners, dragged in any direction; never the base </summary>
        public static List<Unit> Box(IEnumerable<Unit> units, int team, Vector2 a, Vector2 b)
        {
            var min = Vector2.Min(a, b);
            var max = Vector2.Max(a, b);
            var picked = new List<Unit>();
            foreach (var u in units)
            {
                if (u.Team != team || u.Kind == UnitKind.Base || u.Dead) continue;
                Vector2 p = u.Position;
                if (p.x >= min.x - u.Radius && p.x <= max.x + u.Radius && p.y >= min.y - u.Radius && p.y <= max.y + u.Radius) picked.Add(u);
            }
            return picked;
        }
    }
}
