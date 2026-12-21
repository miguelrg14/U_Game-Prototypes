// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach
{
    /// <summary> Plays the battle with human limits: it takes time to notice, its aim swings and settles, and it fights the kick </summary>
    public sealed class Gunner
    {
        readonly Battle battle;
        readonly System.Random random = new System.Random(9);
        readonly int[] reach = new int[Arena.Size * Arena.Size];
        float yaw, pitch, turnYaw, turnPitch, thinkIn, noticed, wobble, blind;
        Robot target;
        Vector2Int spot;
        List<Vector2Int> route;
        public float Reaction = 0.22f;
        public string Doing { get; private set; } = "";

        public Gunner(Battle b)
        {
            battle = b;
            yaw = b.Yaw;
            pitch = b.Pitch;
        }

        Columns World => battle.World;

        bool Sees(Robot r) => World.Sees(battle.Eye, r.Position + Vector3.up * (r.Height - 0.35f)) || World.Sees(battle.Eye, r.Eye);

        public Orders Think()
        {
            var o = new Orders { Yaw = yaw, Pitch = pitch };
            if (battle.Over) return o;
            Pick();
            Aim(ref o);
            Go(ref o);
            return o;
        }

        void Pick()
        {
            if (target != null && (target.Health <= 0f || !Sees(target)))
            {
                target = null;
                noticed = 0f;
            }
            Robot best = null;
            float least = float.MaxValue;
            var look = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            foreach (var r in battle.Robots)
            {
                if (!Sees(r)) continue;
                var to = r.Position - battle.Position;
                // Near, hurt, about to fire and close to where it already looks
                float cost = to.magnitude + Vector3.Angle(look, to) * 0.09f + r.Health * 0.05f - (r.Doing == ArenaBreach.Doing.Aim || r.Doing == ArenaBreach.Doing.Fire ? 5f : 0f) - (r == target ? 5f : 0f);
                if (cost >= least) continue;
                least = cost;
                best = r;
            }
            if (best == target) return;
            target = best;
            noticed = 0f;
        }

        void Aim(ref Orders o)
        {
            noticed += Battle.Dt;
            Vector3 at;
            if (target != null && noticed > Reaction)
            {
                bool head = target.Crouched || battle.Held == 2 || (target.Position - battle.Position).magnitude < 9f && battle.Held == 0;
                at = target.Position + Vector3.up * (head ? target.Height - 0.15f : target.Height * 0.65f);
            }
            else
            {
                // Watches where the nearest one last could be, or the way ahead
                Robot near = null;
                foreach (var r in battle.Robots)
                    if (near == null || (r.Position - battle.Position).sqrMagnitude < (near.Position - battle.Position).sqrMagnitude) near = r;
                at = near != null ? near.Position + Vector3.up * 1.2f : battle.Eye + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 5f;
            }
            var to = at - battle.Eye;
            float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, wantPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            // Pulls against most of the kick, as a practised hand would
            wantYaw -= battle.Recoil.x * 0.85f;
            wantPitch += battle.Recoil.y * 0.85f;
            wobble += Battle.Dt;
            wantYaw += Mathf.Sin(wobble * 2.3f) * 0.5f + Mathf.Sin(wobble * 5.1f) * 0.25f;
            wantPitch += Mathf.Sin(wobble * 3.1f) * 0.35f;
            // A spring with a top speed: overshoots a little, then settles
            Spring(ref yaw, ref turnYaw, Mathf.DeltaAngle(yaw, wantYaw));
            Spring(ref pitch, ref turnPitch, wantPitch - pitch);
            o.Yaw = yaw;
            o.Pitch = pitch;

            if (target == null || noticed < Reaction)
            {
                Doing = battle.Robots.Count == 0 ? "Waiting for the next wave" : "Looking for them";
                if (battle.Rounds[battle.Held] < battle.Gun.Magazine * 0.6f && battle.FiredAgo > 0.8f) o.Reload = true;
                return;
            }
            float far = to.magnitude;
            Doing = $"On a {target.Kind.ToString().ToLowerInvariant()}, {far:0} m";
            int want = far < 6.5f && battle.Rounds[1] > 0 ? 2 : far > 17f && (battle.Rounds[2] > 0 || battle.RailCells > 0 && battle.Held == 2) ? 3 : 1;
            if (battle.Reloading <= 0f && want - 1 != battle.Held && battle.FiredAgo > 0.25f) o.Weapon = want;
            else if (battle.Rounds[battle.Held] == 0 && battle.Held != 0 && battle.Reloading <= 0f) o.Weapon = 1;
            var aim = Quaternion.Euler(pitch - battle.Recoil.y, yaw + battle.Recoil.x, 0f) * Vector3.forward;
            float off = Vector3.Cross(aim, to).magnitude / Mathf.Max(1f, 1f);
            bool on = Vector3.Dot(aim, to) > 0f && off < (battle.Held == 1 ? 0.7f : battle.Held == 2 ? 0.16f : 0.32f);
            // Taps the ones that need a pull each time
            o.Fire = on && (battle.Gun.Automatic || battle.Cool <= 0f && battle.FiredAgo > 0.05f);
        }

        static void Spring(ref float angle, ref float speed, float gap)
        {
            speed += (gap * 260f - speed * 25f) * Battle.Dt;
            speed = Mathf.Clamp(speed, -620f, 620f);
            angle += speed * Battle.Dt;
        }

        /// <summary> Ground from which few can shoot and at least one can be shot </summary>
        void Go(ref Orders o)
        {
            var here = Columns.CellOf(battle.Position);
            thinkIn -= Battle.Dt;
            blind = target != null ? 0f : blind + Battle.Dt;
            if (thinkIn <= 0f || route == null)
            {
                thinkIn = 0.9f;
                battle.Arena.Flood(here, blind > 4f ? 40 : 13, reach);
                float best = float.MinValue;
                bool weak = battle.Health < 45f, empty = battle.Reloading > 0.4f;
                for (int i = 0; i < reach.Length; i++)
                {
                    if (reach[i] < 0) continue;
                    var c = new Vector2Int(i % Arena.Size, i / Arena.Size);
                    var eye = World.Top(c) + Vector3.up * 1.58f;
                    int open = 0;
                    float worth = -reach[i] * (blind > 4f ? 0.08f : 0.22f) + (float)random.NextDouble() * 0.6f, near = 99f;
                    foreach (var r in battle.Robots)
                    {
                        float far = (r.Position - eye).magnitude;
                        near = Mathf.Min(near, far);
                        if (World.Sees(eye, r.Position + Vector3.up * (blind > 4f ? r.Height - 0.35f : 1.4f))) open++;
                    }
                    worth += open == 0 ? weak || empty ? 4f : 0f : open == 1 ? 3.5f : 3.5f - (open - 1) * (weak ? 4f : 2.4f);
                    if (battle.Robots.Count > 0) worth -= Mathf.Abs(near - (weak ? 16f : 10f)) * 0.22f;
                    foreach (var p in battle.Repairs)
                        if (battle.Health < 80f && (p - World.Top(c)).magnitude < 0.8f) worth += (100f - battle.Health) * 0.09f;
                    if (worth <= best) continue;
                    best = worth;
                    spot = c;
                }
                if (blind > 6f)
                {
                    // Enough waiting: goes to find the nearest
                    float nearest = float.MaxValue;
                    foreach (var r in battle.Robots)
                    {
                        float far = (r.Position - battle.Position).magnitude;
                        if (far >= nearest) continue;
                        nearest = far;
                        spot = Columns.CellOf(r.Position);
                    }
                }
                route = World.Path(here, spot, battle.Arena.Climb);
            }
            Vector3 way = Vector3.zero;
            if (route != null)
            {
                while (route.Count > 1 && here == route[0]) route.RemoveAt(0);
                way = World.Top(route[0]) - battle.Position;
                way.y = 0f;
                way = way.magnitude > 0.2f ? way.normalized : Vector3.zero;
            }
            // Never quite still while somebody aims
            if (way == Vector3.zero && target != null) way = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (Mathf.Sin(wobble * 4f) > 0f ? 1f : -1f);
            o.Move = way;
        }
    }
}
