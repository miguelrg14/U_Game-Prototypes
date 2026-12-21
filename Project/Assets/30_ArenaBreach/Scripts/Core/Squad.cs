// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.ArenaBreach
{
    /// <summary>
    ///     How the robots fight together. They share the last place they saw you, never more than that. Each scores the ground
    ///     it could reach (is it hidden from there, can it shoot from beside it, how far, from which side) and goes from
    ///     cover to cover, stepping out to fire. One tries to get round you while others keep you busy
    /// </summary>
    public sealed class Squad
    {
        const float Crouch = 0.95f, Stand = 1.7f;

        readonly Battle battle;
        readonly System.Random random;
        readonly int[] reach = new int[Arena.Size * Arena.Size], ground;

        /// <summary> Off, they walk up to you and shoot: to see, and measure, what the thinking is worth </summary>
        public bool Tactics = true;
        public Vector3 Known;
        public float KnownAgo = 99f;
        /// <summary> How many may shoot at once, with tactics or without: a courtesy to whoever is on the other end </summary>
        public int MostFiring = 3;

        public Squad(Battle b, System.Random r)
        {
            battle = b;
            random = r;
            ground = b.Arena.Flood(b.Arena.Gates[0]);
        }

        /// <summary> The ground nearest to where they think you are that can be walked to </summary>
        Vector2Int Lead()
        {
            var at = Columns.CellOf(Known);
            for (int far = 0; far < 5; far++)
                for (int z = -far; z <= far; z++)
                    for (int x = -far; x <= far; x++)
                    {
                        var c = at + new Vector2Int(x, z);
                        if (World.Inside(c.x, c.y) && ground[Arena.Index(c)] >= 0) return c;
                    }
            return battle.Arena.Gates[0];
        }

        Columns World => battle.World;
        float Next(float a, float b) => a + (b - a) * (float)random.NextDouble();

        public void HearShot(Vector3 from)
        {
            // A shot says roughly where, not exactly
            if (KnownAgo < 1f) return;
            Known = from + new Vector3(Next(-2f, 2f), 0f, Next(-2f, 2f));
            KnownAgo = 1f;
        }

        public void Struck(Robot r)
        {
            if (KnownAgo > 0.5f)
            {
                Known = battle.Position;
                KnownAgo = 0.5f;
            }
            // Hit where it thought it was safe: this place is no good any more
            if (r.Doing == Doing.Hide && Tactics) r.ThinkIn = 0f;
        }

        public void Step()
        {
            KnownAgo += Battle.Dt;
            var you = battle.Eye;
            foreach (var r in battle.Robots)
            {
                bool sees = r.Doing != Doing.Arrive && Vector3.Angle(r.Facing, Flat(you - r.Eye)) < 75f && World.Sees(r.Eye, you);
                r.SeenAgo = sees ? 0f : r.SeenAgo + Battle.Dt;
                r.Tracking = sees ? Mathf.Min(1f, r.Tracking + Battle.Dt / 1.4f) : Mathf.Max(0f, r.Tracking - Battle.Dt * 0.2f); // behind cover it keeps its sights on where you were
                if (!sees) continue;
                Known = battle.Position;
                KnownAgo = 0f;
            }
            if (KnownAgo > 3f) Search();
            Roles();
            foreach (var r in battle.Robots) Run(r);
            Separate();
        }

        /// <summary> Somebody looks at the place and you are not there: next, some ground nearby that none of them can see </summary>
        void Search()
        {
            bool empty = false;
            var lead = World.Top(Lead());
            foreach (var r in battle.Robots) empty |= r.Doing != Doing.Arrive && ((lead - r.Position).magnitude < 1.2f || World.Sees(r.Eye, Known + Vector3.up));
            if (!empty) return;
            var from = Columns.CellOf(Known);
            for (int k = 0; k < 24; k++)
            {
                int far = 6 + k;
                var c = from + new Vector2Int(random.Next(-far, far + 1), random.Next(-far, far + 1));
                if (!World.Inside(c.x, c.y) || ground[Arena.Index(c)] < 0) continue;
                var at = World.Top(c);
                bool seen = false;
                foreach (var r in battle.Robots) seen |= World.Sees(r.Eye, at + Vector3.up);
                if (seen) continue;
                Known = at;
                foreach (var r in battle.Robots) r.HasSpot = false;
                return;
            }
        }

        /// <summary> Of those that can move well, the one already furthest round your side goes on round it </summary>
        void Roles()
        {
            Robot best = null;
            float most = -1f;
            var facing = Quaternion.Euler(0f, battle.Yaw, 0f) * Vector3.forward;
            foreach (var r in battle.Robots)
            {
                r.Role = r.Kind == Kind.Rusher ? Role.Press : Role.Hold;
                if (r.Kind != Kind.Trooper || battle.Robots.Count < 2) continue;
                float side = Vector3.Angle(facing, Flat(r.Position - Known)) + (r.Id % 3) * 4f;
                if (side <= most) continue;
                most = side;
                best = r;
            }
            if (best != null) best.Role = Role.Flank;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ───────────────────────────── One robot ─────────────────────────────

        void Run(Robot r)
        {
            r.Clock += Battle.Dt;
            r.Flash -= Battle.Dt;
            r.ThinkIn -= Battle.Dt;
            r.NextShot -= Battle.Dt;
            if (r.Doing == Doing.Arrive)
            {
                if (r.Clock > 1f) r.Go(Doing.Move);
                return;
            }
            if (!Tactics)
            {
                Charge(r);
                return;
            }
            var toYou = Flat(Known - r.Position);
            switch (r.Doing)
            {
                case Doing.Move:
                    r.Crouched = false;
                    if (r.ThinkIn <= 0f || !r.HasSpot) Think(r);
                    // On the way it still shoots if you are right there
                    if (r.SeenAgo == 0f && (battle.Position - r.Position).magnitude < (r.Kind == Kind.Rusher ? 7f : 5f) && Firing() < MostFiring)
                    {
                        r.PeekFrom = Columns.CellOf(r.Position);
                        r.Go(Doing.Aim);
                        break;
                    }
                    if (Follow(r, r.Spot, r.Speed))
                    {
                        r.Go(Doing.Hide);
                        r.Bursts = 0;
                    }
                    break;
                case Doing.Hide:
                    r.Crouched = true;
                    Turn(r, toYou, 6f);
                    // You came round to where the cover does not cover
                    bool exposed = World.Sees(battle.Eye, r.Position + Vector3.up * (Crouch - 0.12f));
                    if (exposed && r.SeenAgo < 0.3f && r.Clock > 0.25f)
                    {
                        if (Firing() < MostFiring + 1) r.Go(Doing.Aim);
                        else Think(r);
                        break;
                    }
                    if (r.Bursts >= 2 || KnownAgo > 4f && r.Clock > 2.2f)
                    {
                        r.HasSpot = false;
                        r.Go(Doing.Move);
                        break;
                    }
                    if (Ready(r) && Together(r) && Firing() < MostFiring + (Opening ? 1 : 0)) r.Go(Doing.Peek);
                    break;
                case Doing.Peek:
                    r.Crouched = false;
                    Turn(r, toYou, 8f);
                    var at = World.Top(r.PeekFrom);
                    if (Flat(at - r.Position).magnitude < 0.25f || r.Clock > 1f) r.Go(Doing.Aim);
                    else Walk(r, at, r.Speed * 0.8f);
                    break;
                case Doing.Aim:
                    r.Crouched = false;
                    if (r.SeenAgo == 0f) r.AimAt = battle.Position + Vector3.up * (battle.Height * 0.62f);
                    else r.AimAt = Known + Vector3.up * 1.05f;
                    Turn(r, Flat(r.AimAt - r.Position), 9f);
                    if (r.Clock < (r.Kind == Kind.Marksman ? 0.9f : r.Kind == Kind.Rusher ? 0.32f : 0.4f)) break;
                    // Keeps your head down with a few rounds even if it cannot see you, if it saw you a moment ago
                    if (r.SeenAgo == 0f || KnownAgo < 2.5f && r.Kind == Kind.Trooper)
                    {
                        r.Shots = r.Kind == Kind.Trooper ? 5 + random.Next(4) : r.Kind == Kind.Rusher ? 2 : 1;
                        r.NextShot = 0f;
                        r.Go(Doing.Fire);
                    }
                    else Back(r);
                    break;
                case Doing.Fire:
                    if (r.SeenAgo == 0f && r.Kind != Kind.Marksman) r.AimAt = battle.Position + Vector3.up * (battle.Height * 0.62f);
                    Turn(r, Flat(r.AimAt - r.Position), 6f);
                    if (r.NextShot > 0f) break;
                    if (r.Shots <= 0)
                    {
                        r.Bursts++;
                        Back(r);
                        break;
                    }
                    Shoot(r);
                    break;
            }
            r.Height = Mathf.MoveTowards(r.Height, r.Crouched ? Crouch : Stand, 5f * Battle.Dt);
        }

        void Back(Robot r)
        {
            r.HasSpot = r.HasSpot && r.Kind != Kind.Rusher;
            r.ThinkIn = Mathf.Max(r.ThinkIn, 0.6f);
            r.Go(Doing.Move);
        }

        /// <summary> You are reloading in front of them or badly hurt: the moment to come out </summary>
        bool Opening => KnownAgo < 2f && (battle.Reloading > 0.5f || battle.Health < 35f);

        bool Ready(Robot r) => r.Doing == Doing.Hide && r.Clock > (Opening ? 0.1f : r.Kind == Kind.Marksman ? 1.2f : 0.4f);

        /// <summary> One head at a time is easy to deal with. They wait a moment for each other and come out at once </summary>
        bool Together(Robot r)
        {
            if (Opening || r.Clock > 1.8f || battle.Robots.Count == 1) return true;
            int with = 0;
            foreach (var o in battle.Robots)
                if (o != r && (Ready(o) || o.Doing == Doing.Peek || o.Doing == Doing.Aim)) with++;
            return with > 0;
        }

        int Firing()
        {
            int n = 0;
            foreach (var r in battle.Robots)
                if (r.Doing == Doing.Aim || r.Doing == Doing.Fire || r.Doing == Doing.Peek) n++;
            return n;
        }

        void Shoot(Robot r)
        {
            r.Shots--;
            r.NextShot = r.Kind == Kind.Trooper ? 0.11f : r.Kind == Kind.Rusher ? 0.75f : 0.4f;
            var to = (r.AimAt - r.Eye).normalized;
            // Better the longer it has had you in sight, worse if you move across
            float across = Vector3.Cross(to, Flat(battle.Velocity)).magnitude;
            float off = r.Kind == Kind.Marksman ? 0.4f + across * 0.12f : 1.2f + 2.2f * (1f - r.Tracking) + across * 0.22f;
            int pellets = r.Kind == Kind.Rusher ? 6 : 1;
            for (int k = 0; k < pellets; k++)
            {
                float spread = r.Kind == Kind.Rusher ? 4.5f : off;
                var dir = Quaternion.LookRotation(to) * Quaternion.Euler(Next(-spread, spread), Next(-spread, spread), 0f) * Vector3.forward;
                battle.Launch(r, dir, r.Kind == Kind.Marksman ? 95f : 42f, r.Kind == Kind.Marksman ? 26f : r.Kind == Kind.Rusher ? 5f : 6f, r.Kind == Kind.Marksman);
            }
        }

        /// <summary> Without tactics: straight at you until it sees you from near enough, and fires standing there </summary>
        void Charge(Robot r)
        {
            r.Crouched = false;
            r.Height = Stand;
            float far = Flat(Known - r.Position).magnitude;
            if (r.Doing == Doing.Aim || r.Doing == Doing.Fire)
            {
                r.AimAt = battle.Position + Vector3.up * (battle.Height * 0.62f);
                Turn(r, Flat(r.AimAt - r.Position), 8f);
                if (r.Doing == Doing.Aim && r.Clock > (r.Kind == Kind.Marksman ? 0.9f : 0.4f))
                {
                    r.Shots = r.Kind == Kind.Trooper ? 5 : r.Kind == Kind.Rusher ? 2 : 1;
                    r.Go(Doing.Fire);
                }
                else if (r.Doing == Doing.Fire && r.NextShot <= 0f)
                {
                    if (r.Shots > 0) Shoot(r);
                    else if (r.Clock > 1.1f) r.Go(Doing.Move);
                }
                return;
            }
            if (r.SeenAgo == 0f && far < r.Ideal * 1.3f && Firing() < MostFiring) r.Go(Doing.Aim);
            else Follow(r, Lead(), r.Speed);
        }

        // ───────────────────────────── Choosing ground ─────────────────────────────

        bool Seen(Vector2Int c, float height, Vector3 eye) => World.Sees(eye, World.Top(c) + Vector3.up * (height - 0.12f));

        static readonly Vector2Int[] Beside = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        /// <summary> What a cell is worth to a robot, and where it would step out to shoot from it </summary>
        public float Worth(Robot r, Vector2Int c, int steps, out Vector2Int peek)
        {
            peek = c;
            var eye = Known + Vector3.up * 1.58f;
            var at = World.Top(c);
            var from = Flat(at - Known);
            float far = from.magnitude, worth = 0f;
            // Hidden when crouched
            if (!Seen(c, Crouch, eye)) worth += 5f;
            // Able to shoot by standing up, or from the next cell
            bool shoots = Seen(c, Stand, eye);
            if (!shoots)
                foreach (var b in Beside)
                {
                    var n = c + b;
                    if (Mathf.Abs(World[n] - World[c]) > Arena.Step || !Seen(n, Stand, eye)) continue;
                    peek = n;
                    shoots = true;
                    break;
                }
            if (shoots) worth += 4f;
            worth -= Mathf.Abs(far - r.Ideal) * (r.Role == Role.Press ? 0.45f : 0.22f);
            worth -= steps * 0.16f;
            worth += Mathf.Clamp(World[c], 0f, 2f) * 0.6f; // high ground
            if (far < 3f) worth -= 4f;
            if (r.Role == Role.Flank)
            {
                var facing = Quaternion.Euler(0f, battle.Yaw, 0f) * Vector3.forward;
                worth += Vector3.Angle(facing, from) / 180f * 7f;
            }
            foreach (var o in battle.Robots)
            {
                if (o == r) continue;
                var theirs = o.HasSpot ? World.Top(o.Spot) : o.Position;
                if ((theirs - at).magnitude < 2.6f) worth -= 5f;
                // From another side than the others, so that no cover of yours serves against all
                else if (Vector3.Angle(Flat(theirs - Known), from) < 18f) worth -= 1.2f;
            }
            return worth;
        }

        void Think(Robot r)
        {
            r.ThinkIn = 2.2f + Next(0f, 0.8f);
            if (KnownAgo > 5f)
            {
                // The trail is cold: they go and look
                r.Spot = r.PeekFrom = Lead();
                r.HasSpot = true;
                r.Route = null;
                return;
            }
            battle.Arena.Flood(Columns.CellOf(r.Position), r.Role == Role.Hold ? 16 : 26, reach);
            float best = float.MinValue;
            for (int i = 0; i < reach.Length; i++)
            {
                if (reach[i] < 0) continue;
                var c = new Vector2Int(i % Arena.Size, i / Arena.Size);
                // Half the ground is enough far away
                if (reach[i] > 8 && (c.x + c.y) % 2 == 0) continue;
                float worth = Worth(r, c, reach[i], out var peek);
                if (c == r.Spot && r.Bursts >= 2) worth -= 6f; // not twice in a row from the same place
                if (worth <= best) continue;
                best = worth;
                r.Spot = c;
                r.PeekFrom = peek;
            }
            r.HasSpot = true;
            r.Route = null;
        }

        // ───────────────────────────── Moving ─────────────────────────────

        static void Turn(Robot r, Vector3 to, float speed)
        {
            if (to.sqrMagnitude > 0.001f) r.Facing = Vector3.RotateTowards(r.Facing, to.normalized, speed * Battle.Dt, 0f);
        }

        bool Follow(Robot r, Vector2Int to, float speed)
        {
            var here = Columns.CellOf(r.Position);
            if (r.Route == null || r.Route.Count == 0 || r.Route[r.Route.Count - 1] != to) r.Route = World.Path(here, to, battle.Arena.Climb);
            if (r.Route == null) return true;
            while (r.Route.Count > 1 && here == r.Route[0]) r.Route.RemoveAt(0);
            var next = World.Top(r.Route[0]);
            if (r.Route.Count == 1 && Flat(next - r.Position).magnitude < 0.2f) return true;
            var before = r.Position;
            Walk(r, next, speed);
            if (Flat(r.Position - before).magnitude < speed * Battle.Dt * 0.2f && random.Next(30) == 0) r.Route = null;
            Turn(r, r.SeenAgo < 0.5f ? Flat(Known - r.Position) : Flat(next - r.Position), 8f);
            return false;
        }

        void Walk(Robot r, Vector3 to, float speed)
        {
            var way = Flat(to - r.Position);
            var before = r.Position;
            var next = World.Slide(r.Position, way.normalized * Mathf.Min(way.magnitude, speed * Battle.Dt), 0.33f, Arena.Step);
            float ground = World.Ground(next, 0.25f, Arena.Step);
            next.y = ground < r.Position.y - 0.02f ? Mathf.Max(ground, r.Position.y - 7f * Battle.Dt) : ground;
            r.Position = next;
            r.Stride += Flat(next - before).magnitude;
        }

        void Separate()
        {
            var all = battle.Robots;
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                {
                    var d = Flat(all[j].Position - all[i].Position);
                    float over = 0.8f - d.magnitude;
                    if (over <= 0f) continue;
                    var push = (d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.right) * over * 0.5f;
                    all[i].Position = World.Slide(all[i].Position, -push, 0.33f, Arena.Step);
                    all[j].Position = World.Slide(all[j].Position, push, 0.33f, Arena.Step);
                }
        }
    }
}
