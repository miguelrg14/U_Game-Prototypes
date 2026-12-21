// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.KartRacer
{
    /// <summary>
    ///     Steers towards a point ahead on the road, drifts through bends long enough to charge a boost, goes out of its
    ///     way a little for boxes and around slicks, and uses each item when it does something
    /// </summary>
    public sealed class Driver : IDriver
    {
        public bool Drifts = true, UsesItems = true;
        readonly float lane, patience;
        float held;

        public Driver(int seed = 0)
        {
            var r = new System.Random(seed);
            lane = (float)r.NextDouble() * 2f - 1f;
            patience = 0.4f + (float)r.NextDouble() * 1.5f;
        }

        public KartInput Drive(Race race, Kart k)
        {
            var t = race.Track;
            var input = new KartInput { Gas = true };
            float look = 5f + Mathf.Max(0f, k.Speed) * 0.4f;
            float bend = t.MeanBend(k.S + 2f, 22f);

            // Cut towards the inside of the bend that is coming; on a straight keep to a lane of its own
            float lateral = Mathf.Clamp(bend * 60f, -2.6f, 2.6f) + lane * 1.2f;
            if (UsesItems && k.Item == ItemKind.None)
            {
                float best = 26f;
                foreach (var b in race.Boxes)
                {
                    float gap = t.Gap(k.S, b.S);
                    if (!b.Up || gap < 2f) continue;
                    float cost = gap + 3f * Mathf.Abs(b.Lateral - k.Lateral);
                    if (cost >= best) continue;
                    best = cost;
                    lateral = b.Lateral;
                }
            }
            foreach (var h in race.Hazards)
            {
                float gap = t.Gap(k.S, h.S);
                if (h.Moving || gap < 0f || gap > 18f || Mathf.Abs(h.Lateral - lateral) > 2.2f) continue;
                lateral = h.Lateral > 0f ? h.Lateral - 2.6f : h.Lateral + 2.6f;
            }
            lateral = Mathf.Clamp(lateral, -Track.Half + 1f, Track.Half - 1f);

            // Pure pursuit: the turn that carries the kart along an arc through the target
            var to = t.At(k.S + look, lateral) - k.Position;
            float angle = Vector2.SignedAngle(k.Forward, to) * Mathf.Deg2Rad;
            float turn = 2f * Mathf.Max(4f, k.Speed) * Mathf.Sin(Mathf.Clamp(angle, -1.5f, 1.5f)) / to.magnitude;
            input.Steer = Mathf.Clamp(turn / Race.TurnRate, -1f, 1f);

            if (Drifts)
            {
                if (k.DriftDir != 0)
                {
                    float into = turn * k.DriftDir;
                    input.Steer = Mathf.Clamp((into - 1.2f) / 0.8f, -1f, 1f) * k.DriftDir;
                    // Let go at the best boost, or as soon as the bend is over
                    input.Drift = k.Tier < 3 && into > 0.25f;
                }
                else if (Mathf.Abs(turn) > 0.55f && Mathf.Abs(bend) * k.Speed > 0.55f && Mathf.Sign(bend) == Mathf.Sign(turn))
                {
                    input.Drift = true;
                    input.Steer = Mathf.Sign(turn) * Mathf.Max(0.3f, Mathf.Abs(input.Steer));
                }
            }

            if (UsesItems && k.Item != ItemKind.None)
            {
                held += Race.Dt;
                if (held > patience && Wants(race, k, bend))
                {
                    input.Use = true;
                    held = 0f;
                }
            }
            return input;
        }

        bool Wants(Race race, Kart k, float bend)
        {
            float ahead = float.MaxValue, behind = float.MaxValue;
            foreach (var o in race.Karts)
            {
                if (o == k) continue;
                float gap = race.Track.Gap(k.S, o.S);
                if (gap > 0f) ahead = Mathf.Min(ahead, gap);
                else behind = Mathf.Min(behind, -gap);
            }
            switch (k.Item)
            {
                case ItemKind.Turbo: return Mathf.Abs(bend) * k.Speed < 0.35f && k.Boost <= 0f;
                case ItemKind.Slick: return behind < 14f || held > 8f;
                case ItemKind.Spark: return ahead < 30f;
                case ItemKind.Shield:
                    foreach (var h in race.Hazards)
                    {
                        float gap = race.Track.Gap(h.S, k.S);
                        if (h.Moving && h.Owner != k.Id && gap > 0f && gap < 25f) return true;
                    }
                    return held > 6f;
                default: return true;
            }
        }
    }
}
