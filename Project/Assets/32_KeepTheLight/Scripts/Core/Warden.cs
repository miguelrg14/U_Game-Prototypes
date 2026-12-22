// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.KeepTheLight
{
    /// <summary>
    ///     Plays by itself. For every free cell it asks two things: how much of the way a tower there would reach, and how much
    ///     longer the way would get. The kind it buys is the one it lacks for what the next waves bring
    /// </summary>
    public sealed class Warden
    {
        readonly Siege siege;
        readonly List<int> way = new List<int>(), changed = new List<int>();
        readonly bool[] near = new bool[Coast.Width * Coast.Depth];
        readonly List<TowerKind> basket = new List<TowerKind>();
        float wait;

        /// <summary> For measuring: leave the lamp still, do not lengthen the way, or buy only one kind </summary>
        public bool UseBeam = true, UseMaze = true;
        public TowerKind? Only;
        public string Doing = "Looking at the shore";

        public Warden(Siege siege) => this.siege = siege;

        public void Think()
        {
            if (siege.Ending != Ending.None) return;
            if (UseBeam) Aim();
            wait -= Siege.Dt;
            if (wait > 0f) return;
            wait = 0.4f;
            Spend();
        }

        /// <summary> At whoever is in most danger of arriving, counting everybody the beam would catch with it </summary>
        void Aim()
        {
            var light = siege.Coast; var from = Coast.Middle(light.Goal);
            float best = 0f;
            foreach (var c in siege.Creatures)
            {
                var way = c.At - from;
                float worth = 0f;
                foreach (var o in siege.Creatures)
                    if (Vector2.Angle(way, o.At - from) < Siege.BeamHalf && Covered(o.At)) worth += o.Life / (4f + light.Distance[o.To]);
                if (worth > best) { best = worth; siege.BeamWant = way.normalized; }
            }
        }

        bool Covered(Vector2 at)
        {
            foreach (var t in siege.Towers) if (t.Kind != TowerKind.Spray && (Coast.Middle(t.Cell) - at).sqrMagnitude < t.Range * t.Range) return true;
            return false;
        }

        void Spend()
        {
            var want = Only ?? Wanted();
            Tower raise = null;
            // From the eighth tower on, a better one is worth more than another one
            if (siege.Towers.Count >= 8 && siege.Towers.Count > 2 * Raised())
            {
                foreach (var t in siege.Towers)
                    if (t.UpgradeCost > 0 && (raise == null || t.Dealt / t.UpgradeCost > raise.Dealt / raise.UpgradeCost)) raise = t;
            }
            if (raise != null)
            {
                Doing = $"Saving to raise a {raise.Type.Name}";
                siege.Upgrade(raise);
                return;
            }
            Doing = $"Saving for a {TowerType.All[(int)want].Name}";
            if (siege.Gold < TowerType.All[(int)want].Cost) return;
            int cell = Best(want);
            if (cell >= 0) siege.Build(cell, want);
        }

        int Raised()
        {
            int n = 0;
            foreach (var t in siege.Towers) n += t.Level - 1;
            return n;
        }

        static readonly TowerKind[] Order =
        {
            TowerKind.Harpoon, TowerKind.Harpoon, TowerKind.Harpoon, TowerKind.Mortar, TowerKind.Spray, TowerKind.Coil, TowerKind.Lens, TowerKind.Harpoon,
            TowerKind.Coil, TowerKind.Mortar, TowerKind.Lens, TowerKind.Coil, TowerKind.Spray, TowerKind.Lens, TowerKind.Mortar, TowerKind.Coil,
        };

        TowerKind Wanted()
        {
            // The first of the list that is not there yet
            basket.Clear();
            foreach (var t in siege.Towers) basket.Add(t.Kind);
            for (int k = 0; ; k++) if (!basket.Remove(Order[k % Order.Length])) return Order[k % Order.Length];
        }

        int Best(TowerKind kind)
        {
            var coast = siege.Coast;
            float now = coast.Length, best = 0f, range = TowerType.All[(int)kind].Range, least = TowerType.All[(int)kind].Least;
            int cell = -1;
            // Only a tower on the way or touching it can change it; for all the others the way is known already
            coast.Path(-1, way);
            for (int i = 0; i < near.Length; i++) near[i] = false;
            foreach (int p in way)
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (Coast.Inside(p % Coast.Width + dx, p / Coast.Width + dz)) near[p + dx + dz * Coast.Width] = true;
            for (int c = 0; c < Coast.Width * Coast.Depth; c++)
            {
                if (coast.Closed(c) || near[c] && !coast.Path(c, changed)) continue;
                var path = near[c] ? changed : way;
                float longer = path.Count - 1, seen = 0f;
                var at = Coast.Middle(c);
                foreach (int p in path)
                {
                    float d = (Coast.Middle(p) - at).magnitude;
                    if (d > range || d < least) continue;
                    // Where others reach too is worth more: slowed and wet there, it is hit by all of them
                    int others = 0;
                    foreach (var t in siege.Towers) if ((Coast.Middle(t.Cell) - Coast.Middle(p)).sqrMagnitude < t.Range * t.Range) others++;
                    seen += 1f + 0.25f * Mathf.Min(others, 4);
                }
                float worth = seen * (UseMaze ? 1f + 0.12f * (longer - now) : 1f) + 0.001f * (c % 7);
                if (!UseMaze && longer > now + 0.5f) continue;
                if (worth > best && siege.CanBuild(c)) { best = worth; cell = c; }
            }
            return cell;
        }
    }
}
