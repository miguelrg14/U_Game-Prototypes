// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.NightShift
{
    /// <summary>
    ///     What the creature thinks: for every cell, how likely it is that you are there. It spreads as you could have
    ///     walked, a look empties the cells it sees, and a noise gathers it round where it seemed to come from
    /// </summary>
    public sealed class Belief
    {
        readonly Basement place;
        public readonly float[] P = new float[Basement.Size * Basement.Size];
        readonly float[] next = new float[Basement.Size * Basement.Size];
        readonly bool[] locker = new bool[Basement.Size * Basement.Size], open = new bool[Basement.Size * Basement.Size];

        public Belief(Basement b)
        {
            place = b;
            for (int i = 0; i < P.Length; i++) open[i] = b.World[Basement.Cell(i)] < 0.1f;
            foreach (var l in b.Lockers) locker[Basement.Index(l.at)] = true;
            Forget();
        }

        /// <summary> Anywhere at all </summary>
        public void Forget()
        {
            for (int i = 0; i < P.Length; i++) P[i] = open[i] || locker[i] ? 1f : 0f;
            Normalise();
        }

        public void Certain(Vector2Int c)
        {
            System.Array.Clear(P, 0, P.Length);
            P[Basement.Index(c)] = 1f;
        }

        /// <summary> Lets time pass for somebody who may walk <paramref name="metres"/> </summary>
        public void Spread(float metres)
        {
            // Each pass moves at most a cell; the share that leaves a cell gives the speed
            int passes = Mathf.Max(1, Mathf.CeilToInt(metres / 0.6f));
            float share = Mathf.Clamp(metres / passes, 0f, 0.8f);
            const int S = Basement.Size;
            for (int k = 0; k < passes; k++)
            {
                System.Array.Clear(next, 0, next.Length);
                for (int i = S; i < P.Length - S; i++)
                {
                    float p = P[i];
                    if (p <= 0f) continue;
                    int ways = 0;
                    for (int d = 0; d < 4; d++)
                        if (Leads(i, i + Way(d))) ways++;
                    // Whoever is in a locker tends to stay in it
                    float go = ways == 0 ? 0f : p * share * (locker[i] ? 0.06f : 1f);
                    next[i] += p - go;
                    for (int d = 0; d < 4 && ways > 0; d++)
                        if (Leads(i, i + Way(d))) next[i + Way(d)] += go / ways;
                }
                System.Array.Copy(next, P, P.Length);
            }
        }

        static int Way(int d) => d == 0 ? 1 : d == 1 ? -1 : d == 2 ? Basement.Size : -Basement.Size;

        bool Leads(int a, int b)
        {
            if (open[a] && open[b]) return true;
            if (!locker[a] && !locker[b]) return false;
            foreach (var l in place.Lockers)
            {
                int at = Basement.Index(l.at), front = Basement.Index(l.front);
                if (a == at && b == front || a == front && b == at) return true;
            }
            return false;
        }

        /// <summary> Empties what can be seen from the eye. The inside of a locker cannot, so doubt gathers there </summary>
        public void Look(Vector3 eye, Vector3 facing, float reach, float halfAngle)
        {
            float cos = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            int r = Mathf.CeilToInt(reach), cx = Mathf.FloorToInt(eye.x), cz = Mathf.FloorToInt(eye.z);
            for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(Basement.Size - 1, cz + r); z++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(Basement.Size - 1, cx + r); x++)
                {
                    int i = z * Basement.Size + x;
                    if (P[i] <= 0f || locker[i]) continue;
                    var to = new Vector3(x + 0.5f - eye.x, 0f, z + 0.5f - eye.z);
                    float d = to.magnitude;
                    if (d > reach || d > 1.5f && Vector3.Dot(to / d, facing) < cos) continue;
                    if (place.World.Sees(eye, new Vector3(x + 0.5f, 0.6f, z + 0.5f))) P[i] = 0f;
                }
            Normalise();
        }

        public void Empty(Vector2Int c)
        {
            P[Basement.Index(c)] = 0f;
            Normalise();
        }

        /// <summary> A noise from about there: the further it was heard from, the less sure of the place </summary>
        public void Hear(Vector2Int from, float error, float trust)
        {
            float sum = 0f;
            for (int i = 0; i < next.Length; i++)
            {
                next[i] = 0f;
                if (!open[i] && !locker[i]) continue;
                var c = Basement.Cell(i) - from;
                sum += next[i] = Mathf.Exp(-c.sqrMagnitude / (2f * error * error));
            }
            if (sum <= 0f) return;
            for (int i = 0; i < P.Length; i++) P[i] = P[i] * (1f - trust) + next[i] / sum * trust;
            Normalise();
        }

        void Normalise()
        {
            float sum = 0f;
            foreach (float p in P) sum += p;
            if (sum < 1e-9f)
            {
                // Everything searched and nothing found: starts again from nothing
                for (int i = 0; i < P.Length; i++) sum += P[i] = open[i] || locker[i] ? 1f : 0f;
            }
            for (int i = 0; i < P.Length; i++) P[i] /= sum;
        }

        /// <summary> Where to look next: likely places first, but not across the building for a little more </summary>
        public Vector2Int Best(int[] distance)
        {
            const int S = Basement.Size;
            float best = -1f;
            int at = 0;
            for (int i = S; i < P.Length - S; i++)
            {
                if (!open[i] || distance[i] < 0) continue;
                float around = P[i];
                for (int d = 0; d < 4; d++) around += P[i + Way(d)];
                float worth = around / (distance[i] + 5f);
                if (worth <= best) continue;
                best = worth;
                at = i;
            }
            return Basement.Cell(at);
        }

        public float At(Vector2Int c) => P[Basement.Index(c)];
    }
}
