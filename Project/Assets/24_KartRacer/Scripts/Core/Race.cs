// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prototypes.KartRacer
{
    public enum ItemKind { None, Turbo, Slick, Spark, Shield, Storm }

    public struct KartInput
    {
        public float Steer; // positive turns left
        public bool Gas, Brake, Drift, Use;
    }

    public sealed class Kart
    {
        public int Id;
        public Vector2 Position;
        public float Heading, Speed, S, Lateral, Progress;
        public int DriftDir;
        public float Charge, Boost, Spin, Shield, Slow, Safe;
        public ItemKind Item;
        public float Finish = -1f, LapStart, BestLap = float.MaxValue;
        public int Lap, Hits, Boosts;
        public float Steer;

        public bool Finished => Finish >= 0f;
        public bool OnRoad => Mathf.Abs(Lateral) <= Track.Half + 0.3f;
        public Vector2 Forward => new Vector2(Mathf.Cos(Heading), Mathf.Sin(Heading));

        /// <summary> 0 to 3: what letting go of the drift now would give </summary>
        public int Tier => Charge >= Race.Tiers[2] ? 3 : Charge >= Race.Tiers[1] ? 2 : Charge >= Race.Tiers[0] ? 1 : 0;
    }

    public sealed class Box
    {
        public float S, Lateral, Back;
        public Vector2 Position;
        public bool Up => Back <= 0f;
    }

    public sealed class Hazard
    {
        public bool Moving; // a spark runs along the road, a slick stays
        public int Owner;
        public float S, Lateral, Life, Arm;
        public Vector2 Position;
    }

    public interface IDriver
    {
        KartInput Drive(Race race, Kart kart);
    }

    /// <summary>
    ///     Kart physics and rules. A drift turns harder and charges a boost the longer it is held; boxes hand out items
    ///     whose odds depend on the place in the race, so the leader defends and the last gets the means to catch up
    /// </summary>
    public sealed class Race
    {
        public const float Dt = 1f / 60f, TopSpeed = 22f, TurnRate = 1.5f, BoxBack = 4f, SparkSpeed = 36f;
        public static readonly float[] Tiers = { 0.55f, 1.1f, 1.8f };
        static readonly float[] TierBoost = { 0f, 0.5f, 0.95f, 1.5f };

        public readonly Track Track;
        public readonly int Laps;
        public readonly List<Kart> Karts = new List<Kart>();
        public readonly List<Box> Boxes = new List<Box>();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<Kart> Order;
        public float Time = -3f;
        readonly System.Random random;

        public Race(Track track, int karts, int laps, int seed)
        {
            Track = track;
            Laps = laps;
            random = new System.Random(seed);
            for (int i = 0; i < karts; i++)
            {
                float back = 3f + i * 2.6f, lat = i % 2 == 0 ? 1.8f : -1.8f;
                var k = new Kart { Id = i, S = Mathf.Repeat(-back, track.Length), Lateral = lat, Progress = -back, Position = track.At(-back, lat) };
                var d = track.Direction(-back);
                k.Heading = Mathf.Atan2(d.y, d.x);
                Karts.Add(k);
            }
            Order = Karts.ToList();
            int rows = Mathf.Max(3, Mathf.RoundToInt(track.Length / 90f));
            for (int r = 0; r < rows; r++)
                for (int l = -1; l <= 1; l++)
                {
                    float s = (r + 0.6f) * track.Length / rows;
                    Boxes.Add(new Box { S = s, Lateral = l * 2.8f, Position = track.At(s, l * 2.8f) });
                }
        }

        public int Place(Kart k) => Order.IndexOf(k) + 1;
        public bool Over => Karts.All(k => k.Finished);

        // ───────────────────────────── Step ─────────────────────────────

        public void Step(IReadOnlyList<KartInput> inputs)
        {
            Time += Dt;
            if (Time < 0f) return;
            for (int i = 0; i < Karts.Count; i++) Move(Karts[i], inputs[i]);
            Collide();
            foreach (var b in Boxes)
            {
                b.Back -= Dt;
                if (!b.Up) continue;
                foreach (var k in Karts)
                {
                    if ((k.Position - b.Position).sqrMagnitude > 1.7f * 1.7f) continue;
                    b.Back = BoxBack;
                    if (k.Item == ItemKind.None) k.Item = Draw(Place(k), Karts.Count, random);
                    break;
                }
            }
            MoveHazards();
            // Finished karts keep the order they came in
            Order.Sort((a, b) => a.Finished || b.Finished
                ? (a.Finished ? a.Finish : float.MaxValue).CompareTo(b.Finished ? b.Finish : float.MaxValue)
                : b.Progress.CompareTo(a.Progress));
        }

        void Move(Kart k, KartInput input)
        {
            k.Boost = Mathf.Max(0f, k.Boost - Dt);
            k.Shield = Mathf.Max(0f, k.Shield - Dt);
            k.Slow = Mathf.Max(0f, k.Slow - Dt);
            k.Safe = Mathf.Max(0f, k.Safe - Dt);
            if (k.Spin > 0f)
            {
                k.Spin -= Dt;
                k.Speed = Mathf.MoveTowards(k.Speed, 0f, 26f * Dt);
                k.DriftDir = 0;
                k.Charge = 0f;
                if (k.Spin <= 0f) k.Safe = 1.5f; // a moment without being hit again
            }
            else
            {
                float steer = Mathf.Clamp(input.Steer, -1f, 1f);
                k.Steer = steer;
                if (input.Use) Use(k);
                Drift(k, input, steer);
                float turn = k.DriftDir != 0 ? k.DriftDir * (1.2f + 0.8f * steer * k.DriftDir) : steer * TurnRate * Mathf.Clamp01(k.Speed / 6f);
                k.Heading += turn * Dt;

                float top = TopSpeed;
                if (k.Boost > 0f) top *= 1.35f;
                else
                {
                    if (!k.OnRoad) top *= 0.5f;
                    if (k.DriftDir == 0) top *= 1f - 0.14f * Mathf.Abs(steer); // plain steering scrubs speed, drifting keeps it
                }
                if (k.Slow > 0f) top *= 0.65f;
                if (input.Brake) k.Speed = Mathf.MoveTowards(k.Speed, -4f, 24f * Dt);
                else if (k.Speed > top) k.Speed = Mathf.MoveTowards(k.Speed, top, 18f * Dt);
                else if (input.Gas || k.Boost > 0f) k.Speed = Mathf.MoveTowards(k.Speed, top, (k.Boost > 0f ? 40f : 13f * (1.15f - k.Speed / TopSpeed)) * Dt);
                else k.Speed = Mathf.MoveTowards(k.Speed, 0f, 6f * Dt);
            }
            k.Position += k.Forward * (k.Speed * Dt);
            Settle(k, true);
        }

        void Drift(Kart k, KartInput input, float steer)
        {
            if (k.DriftDir == 0)
            {
                if (input.Drift && Mathf.Abs(steer) > 0.25f && k.Speed > 11f && k.OnRoad)
                {
                    k.DriftDir = steer > 0f ? 1 : -1;
                    k.Charge = 0f;
                }
                return;
            }
            if (!k.OnRoad || k.Speed < 9f)
            {
                k.DriftDir = 0; // the grass takes the charge away
                k.Charge = 0f;
                return;
            }
            if (input.Drift)
            {
                k.Charge += Dt * (0.65f + 0.6f * Mathf.Max(0f, steer * k.DriftDir));
                return;
            }
            int tier = k.Tier;
            if (tier > 0)
            {
                k.Boost = Mathf.Max(k.Boost, TierBoost[tier]);
                k.Boosts++;
            }
            k.DriftDir = 0;
            k.Charge = 0f;
        }

        /// <summary> Finds the kart on the circuit again, keeps it inside the barriers and counts its laps </summary>
        void Settle(Kart k, bool driving)
        {
            var (s, lat) = Track.Locate(k.Position, k.S);
            const float wall = Track.Half + Track.Verge - 0.8f;
            if (Mathf.Abs(lat) > wall)
            {
                lat = Mathf.Sign(lat) * wall;
                k.Position = Track.At(s, lat);
                if (driving)
                {
                    // Turn along the barrier instead of grinding into it
                    k.Speed = Mathf.Min(k.Speed, 12f);
                    k.Heading += Vector2.SignedAngle(k.Forward, Track.Direction(s)) * Mathf.Deg2Rad * 0.12f;
                }
            }
            k.Progress += Track.Gap(k.S, s);
            k.S = s;
            k.Lateral = lat;
            int lap = Mathf.FloorToInt(k.Progress / Track.Length);
            if (lap <= k.Lap || k.Finished) return;
            k.Lap = lap;
            k.BestLap = Mathf.Min(k.BestLap, Time - k.LapStart);
            k.LapStart = Time;
            if (lap >= Laps) k.Finish = Time;
        }

        void Collide()
        {
            const float reach = 1.7f;
            for (int i = 0; i < Karts.Count; i++)
                for (int j = i + 1; j < Karts.Count; j++)
                {
                    var a = Karts[i];
                    var b = Karts[j];
                    var d = b.Position - a.Position;
                    float len = d.magnitude;
                    if (len >= reach || len < 1e-4f) continue;
                    var push = d / len * ((reach - len) * 0.5f);
                    a.Position -= push;
                    b.Position += push;
                    Settle(a, false);
                    Settle(b, false);
                }
        }

        // ───────────────────────────── Items ─────────────────────────────

        /// <summary> Chance weights in the order Turbo, Slick, Spark, Shield, Storm for a place in the race </summary>
        public static float[] Odds(int place, int karts)
        {
            float r = karts > 1 ? (place - 1f) / (karts - 1f) : 0f; // 0 leads, 1 is last
            return new[] { 1f + 2f * r, 3f * (1f - r) + 0.2f, place == 1 ? 0f : 2f, 2f * (1f - r) + 0.3f, r > 0.6f ? 1.5f * r : 0f };
        }

        public static ItemKind Draw(int place, int karts, System.Random random)
        {
            var odds = Odds(place, karts);
            double pick = random.NextDouble() * odds.Sum();
            for (int i = 0; i < odds.Length; i++)
            {
                pick -= odds[i];
                if (pick < 0) return (ItemKind)(i + 1);
            }
            return ItemKind.Turbo;
        }

        void Use(Kart k)
        {
            var item = k.Item;
            k.Item = ItemKind.None;
            switch (item)
            {
                case ItemKind.Turbo:
                    k.Boost = Mathf.Max(k.Boost, 1.6f);
                    break;
                case ItemKind.Slick:
                    float back = Mathf.Repeat(k.S - 2.6f, Track.Length);
                    Hazards.Add(new Hazard { Owner = k.Id, S = back, Lateral = k.Lateral, Life = 40f, Arm = 0.6f, Position = Track.At(back, k.Lateral) });
                    break;
                case ItemKind.Spark:
                    float front = Mathf.Repeat(k.S + 2f, Track.Length);
                    Hazards.Add(new Hazard { Moving = true, Owner = k.Id, S = front, Lateral = k.Lateral, Life = 5f, Arm = 0.4f, Position = Track.At(front, k.Lateral) });
                    break;
                case ItemKind.Shield:
                    k.Shield = 8f;
                    break;
                case ItemKind.Storm:
                    foreach (var o in Karts)
                        if (o.Progress > k.Progress && !o.Finished && o.Shield <= 0f) o.Slow = 3f;
                    break;
            }
        }

        void MoveHazards()
        {
            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                h.Life -= Dt;
                h.Arm -= Dt;
                if (h.Moving)
                {
                    // It follows the road and swings over to the lane of the next kart ahead
                    Kart target = null;
                    float nearest = 45f;
                    foreach (var k in Karts)
                    {
                        float gap = Track.Gap(h.S, k.S);
                        if (k.Id == h.Owner || gap < 0f || gap > nearest) continue;
                        nearest = gap;
                        target = k;
                    }
                    if (target != null) h.Lateral = Mathf.MoveTowards(h.Lateral, target.Lateral, 9f * Dt);
                    h.S = Mathf.Repeat(h.S + SparkSpeed * Dt, Track.Length);
                    h.Position = Track.At(h.S, h.Lateral);
                }
                bool gone = h.Life <= 0f;
                foreach (var k in Karts)
                {
                    if (gone || k.Id == h.Owner && h.Arm > 0f || (k.Position - h.Position).sqrMagnitude > 1.4f * 1.4f) continue;
                    gone = true;
                    if (k.Shield > 0f) k.Shield = 0f;
                    else if (k.Safe <= 0f && k.Spin <= 0f)
                    {
                        k.Spin = 1.1f;
                        k.Hits++;
                        k.Boost = 0f;
                    }
                }
                if (gone) Hazards.RemoveAt(i);
            }
        }
    }
}
