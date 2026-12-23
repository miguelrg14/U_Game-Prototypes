// Miguel Rodríguez Gallego
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.RainySunday
{
    public enum Doing { Play, Ask, Come, Together, Wait, Trouble, Hide, Afraid }

    /// <summary> What does not change in a child </summary>
    public class Temper
    {
        public string Name; public int Age; public float Drain, AsksBelow, Patience, Start, Bold; public float[] Likes; public Vector2 Stand; public Vector2[] Plays; public string Mischief;

        public static readonly Temper[] All = {
            new Temper { Name = "Nilo", Age = 4, Drain = 0.0070f, AsksBelow = 0.50f, Patience = 28f, Start = 0.75f, Bold = 1f, Likes = new[] { 0.5f, 0.4f, 1f, 0.6f, 0.9f }, Mischief = "I want to catch the rain",
                Stand = new Vector2(2.4f, 8.1f), Plays = new[] { new Vector2(2.3f, 7.2f), new Vector2(3.1f, 6.6f), new Vector2(2f, 6.4f) } },
            new Temper { Name = "Vera", Age = 6, Drain = 0.0050f, AsksBelow = 0.45f, Patience = 38f, Start = 0.62f, Bold = 0.5f, Likes = new[] { 1f, 0.6f, 0.7f, 0.4f, 0.7f }, Mischief = "The hall wall needs a horse",
                Stand = new Vector2(1.6f, 5f), Plays = new[] { new Vector2(2.2f, 1.8f), new Vector2(4.6f, 2.4f), new Vector2(2.6f, 3.6f) } },
            new Temper { Name = "Iris", Age = 9, Drain = 0.0035f, AsksBelow = 0.40f, Patience = 55f, Start = 0.62f, Bold = 0.2f, Likes = new[] { 0.6f, 1f, 0.5f, 0.7f, 0.4f }, Mischief = "I am running a bath. A deep one",
                Stand = new Vector2(9.9f, 7.1f), Plays = new[] { new Vector2(1.6f, 2.3f), new Vector2(7.2f, 2.6f), new Vector2(5.3f, 3.4f) } } };
    }

    public class Child
    {
        public int Index; public Temper Temper; public string Name => Temper.Name;
        public Vector2 At; public float Yaw, Attention, Mood = 0.3f, Trust = 0.6f, Fear, Patience, Progress, PromiseLeft, Waiting;
        public Doing Doing; public Task Wants; public readonly int[] Times = new int[5]; public int Praises;
        public Job Unfinished; public bool Moving, Arrived, Promised; public float Walked, Idle, PraiseLeft, LastScore, AskedAt; public int Spot; public string Says = ""; public float SaysFor, Cheer;

        public void Say(string text, float seconds = 3.5f) { Says = text; SaysFor = seconds; }
        public float Full => Temper.Patience * (0.5f + Trust);

        /// <summary> Where the child takes you for each job </summary>
        public static Vector2 Station(Task t) => t == Task.Window ? new Vector2(4.2f, 0.95f) : t == Task.Glasses ? new Vector2(7.7f, 3.1f) : new Vector2(4.35f, 2.7f);

        /// <summary> One step along the floor; true on arrival </summary>
        public bool Go(Flat flat, Vector2 to, float near, float dt, float speed = Rules.ChildWalk)
        {
            float d = Vector2.Distance(At, to);
            if (d <= near && (d < 0.45f || flat.Sees(At, to))) { Moving = false; return true; }
            var next = d < 0.45f ? to : flat.Next(flat.Field(to), At, 2);
            if (Vector2.Distance(next, At) < 0.05f) next = to;
            var way = (next - At).normalized; float step = Mathf.Min(speed * dt, Vector2.Distance(next, At));
            At = flat.Push(At + way * step, 0.16f); Walked += step; Moving = true;
            if (step > 0f) Turn(way, dt);
            // They open the doors on their way
            for (int i = 0; i < 5; i++) if (!flat.Openings[i].Open && Vector2.Distance(At, flat.Openings[i].Nearest(At)) < 0.4f) flat.Set(i, true);
            return false;
        }

        public void Turn(Vector2 way, float dt)
        {
            if (way.sqrMagnitude < 1e-6f) return;
            Yaw = Mathf.MoveTowardsAngle(Yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 360f * dt);
        }
    }
}
