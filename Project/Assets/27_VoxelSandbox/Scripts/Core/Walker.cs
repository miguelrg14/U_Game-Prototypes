// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.VoxelSandbox
{
    /// <summary> A box that walks, jumps, swims and flies through the world, one axis at a time so it slides along walls </summary>
    public sealed class Walker
    {
        public const float Half = 0.3f, Tall = 1.8f, Eye = 1.62f, Gravity = 28f, JumpSpeed = 8.6f, WalkSpeed = 4.6f, RunSpeed = 7.2f, FlySpeed = 11f;

        public Vector3 Position, Velocity; // the middle of its feet
        public bool Grounded, Flying;
        readonly World world;

        public Walker(World w, Vector3 at)
        {
            world = w;
            Position = at;
        }

        public Vector3 Head => Position + Vector3.up * Eye;
        public bool Swimming => world.Get(Vector3Int.FloorToInt(Position + Vector3.up * 0.7f)) == Block.Water;

        /// <summary> Whether the box would overlap a cell, to refuse a block placed on oneself </summary>
        public bool Touches(Vector3Int c) =>
            Position.x + Half > c.x && Position.x - Half < c.x + 1 && Position.y + Tall > c.y && Position.y < c.y + 1 && Position.z + Half > c.z && Position.z - Half < c.z + 1;

        public void Step(float dt, Vector3 wish, bool jump, bool run)
        {
            float speed = Flying ? FlySpeed : Swimming ? 3f : run ? RunSpeed : WalkSpeed;
            var want = Vector3.ClampMagnitude(wish, 1f) * speed;
            float grip = Grounded || Flying || Swimming ? 60f : 18f;
            Velocity.x = Mathf.MoveTowards(Velocity.x, want.x, grip * dt);
            Velocity.z = Mathf.MoveTowards(Velocity.z, want.z, grip * dt);
            if (Flying) Velocity.y = Mathf.MoveTowards(Velocity.y, want.y, grip * dt);
            else if (Swimming) Velocity.y = Mathf.MoveTowards(Velocity.y, jump ? 3.6f : -1.4f, 20f * dt);
            else
            {
                Velocity.y = Mathf.Max(-45f, Velocity.y - Gravity * dt);
                if (jump && Grounded) Velocity.y = JumpSpeed;
            }
            Grounded = false;
            // Never more than part of a block at once, so nothing is jumped over
            int parts = Mathf.CeilToInt(Velocity.magnitude * dt / 0.4f);
            for (int k = 0; k < parts; k++)
                for (int axis = 0; axis < 3; axis++) Move(axis, Velocity[axis] * dt / parts);
        }

        void Move(int axis, float by)
        {
            if (by == 0f) return;
            Position[axis] += by;
            float low = axis == 1 ? 0f : Half, high = axis == 1 ? Tall : Half;
            const float skin = 0.001f;
            var from = Vector3Int.FloorToInt(Position - new Vector3(Half - skin, -skin, Half - skin));
            var to = Vector3Int.FloorToInt(Position + new Vector3(Half - skin, Tall - skin, Half - skin));
            // Only the side that moves can hit something
            if (by > 0f) from[axis] = to[axis] = Mathf.FloorToInt(Position[axis] + high);
            else from[axis] = to[axis] = Mathf.FloorToInt(Position[axis] - low);
            for (int x = from.x; x <= to.x; x++)
                for (int y = from.y; y <= to.y; y++)
                    for (int z = from.z; z <= to.z; z++)
                    {
                        var c = new Vector3Int(x, y, z);
                        bool wall = c.x < 0 || c.z < 0 || c.x >= World.Width || c.z >= World.Width || c.y < 0;
                        if (!wall && !Blocks.Solid(world.Get(c))) continue;
                        Position[axis] = by > 0f ? c[axis] - high - skin : c[axis] + 1 + low;
                        if (axis == 1 && by < 0f) Grounded = true;
                        Velocity[axis] = 0f;
                        return;
                    }
        }
    }
}
