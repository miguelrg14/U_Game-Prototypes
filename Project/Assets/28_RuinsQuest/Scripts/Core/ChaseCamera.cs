// Miguel Rodríguez Gallego
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.RuinsQuest
{
    /// <summary> Follows from behind at arm's length. The arm shortens at once when stone gets in the way and grows back slowly </summary>
    public sealed class ChaseCamera
    {
        public const float Clearance = 0.25f;
        public float Yaw, Pitch = 18f, Distance = 5.5f;
        public float Arm { get; private set; } = 5.5f;
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        Vector3 pivot;
        bool started;

        /// <summary> <paramref name="look"/>: degrees to turn by. With a foe locked the camera turns by itself to keep both in sight </summary>
        public void Step(Columns world, Vector3 hero, Vector3? foe, Vector2 look, float dt)
        {
            if (foe.HasValue)
            {
                var to = foe.Value - hero;
                // A little to one side, or the hero would hide the foe
                Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - 24f, 1f - Mathf.Exp(-6f * dt));
                Pitch = Mathf.Lerp(Pitch, 24f, 1f - Mathf.Exp(-4f * dt));
            }
            else
            {
                Yaw = Mathf.Repeat(Yaw + look.x, 360f);
                Pitch = Mathf.Clamp(Pitch + look.y, -25f, 70f);
            }
            // Height is followed more softly than the rest, or steps would shake it
            var head = hero + Vector3.up * 1.6f;
            if (!started)
            {
                pivot = head;
                started = true;
            }
            pivot = new Vector3(head.x, Mathf.Lerp(pivot.y, head.y, 1f - Mathf.Exp(-9f * dt)), head.z);
            if (Mathf.Abs(pivot.y - head.y) > 1.2f) pivot.y = head.y + Mathf.Sign(pivot.y - head.y) * 1.2f;

            Rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            var back = Rotation * Vector3.back;
            float free = Clear(world, back);
            Arm = free < Arm ? free : Mathf.MoveTowards(Arm, free, 4f * dt);
            Position = pivot + back * Arm;
        }

        /// <summary> How far back the camera and a little room around it fit </summary>
        float Clear(Columns world, Vector3 back)
        {
            float free = Distance;
            Vector3 right = Rotation * Vector3.right * Clearance, up = Rotation * Vector3.up * Clearance;
            for (int i = 0; i < 5; i++)
            {
                var off = i == 0 ? Vector3.zero : i == 1 ? right : i == 2 ? -right : i == 3 ? up : -up;
                // From the head itself, so that a wall beside it does not count as a hit at once
                var to = pivot + back * Distance + off - pivot;
                if (world.Raycast(pivot, to, to.magnitude, out float d, out _)) free = Mathf.Min(free, Mathf.Max(0.3f, d * Distance / to.magnitude - Clearance));
            }
            return free;
        }
    }
}
