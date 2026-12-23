// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.LongWayRound
{
    /// <summary> Flight round the planet by velocity Verlet. The prediction and the game both use this, so they are the same numbers </summary>
    public static class Orbit
    {
        public const float Dt = 1f / 60f;

        public static void Step(Planet w, ref Vector3 p, ref Vector3 v, ref Vector3 a, float dt)
        {
            float h = dt * dt / 2f, half = dt / 2f;
            p.x += v.x * dt + a.x * h; p.y += v.y * dt + a.y * h; p.z += v.z * dt + a.z * h;
            var b = w.Gravity(p);
            v.x += (a.x + b.x) * half; v.y += (a.y + b.y) * half; v.z += (a.z + b.z) * half;
            a = b;
        }

        /// <summary> The path from here: the start, every few steps, and where it meets the ground if it does </summary>
        public static int Predict(Planet w, Vector3 p, Vector3 v, float seconds, List<Vector3> into, int every = 3)
        {
            into.Clear(); into.Add(p);
            var a = w.Gravity(p); int n = (int)(seconds / Dt);
            for (int i = 1; i <= n; i++)
            {
                Step(w, ref p, ref v, ref a, Dt);
                bool down = p.sqrMagnitude < w.Highest * w.Highest && w.Altitude(p) < 0f;
                if (down || i % every == 0) into.Add(p);
                if (down) return i;
            }
            return n;
        }
    }
}
