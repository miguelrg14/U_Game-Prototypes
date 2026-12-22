// Miguel Rodríguez Gallego
using System;

namespace Prototypes.LateCheckout
{
    public struct Stop
    {
        public int X, Y;
        public float Wait, Face; // seconds there, and where to look, in degrees
        public Stop(int x, int y, float wait, float face) { X = x; Y = y; Wait = wait; Face = face; }
    }

    /// <summary> What somebody does between two hours of the day: a round of places, over and over. Asleep, one sees nothing </summary>
    public sealed class Shift
    {
        public float From, To;
        public bool Asleep;
        public Stop[] Round;
        public Shift(float from, float to, bool asleep, params Stop[] round) { From = from; To = to; Asleep = asleep; Round = round; }
        public bool Covers(float hour) => From < To ? hour >= From && hour < To : hour >= From || hour < To;
    }

    public enum Mood { Routine, Chasing, Searching }

    /// <summary>
    ///     One of the staff. Without anybody to chase, where they will be is a function of where they are: the same steps in the game and in
    ///     somebody's head, which is what makes it possible to plan around them
    /// </summary>
    public sealed class Employee
    {
        public const float Reach = 8f, HalfAngle = 40f, Pace = 1.9f, Hurry = 4.7f;

        public string Name;
        public Shift[] Day;
        public float X, Y, Face, Waited, Suspicion, Lost, Walked;
        public int Shift, Stop;
        public Mood Mood;
        public int Target; // the square where the guest was last seen
        public bool Asleep => Mood == Mood.Routine && Day[Shift].Asleep && Waited > 0f;

        public Employee Copy() => (Employee)MemberwiseClone();

        public void Start(float hour)
        {
            Shift = Array.FindIndex(Day, s => s.Covers(hour));
            var at = Day[Shift].Round[0];
            X = at.X + 0.5f;
            Y = at.Y + 0.5f;
            Face = at.Face;
        }

        /// <summary> A step of the routine </summary>
        public void Step(Hotel h, float hour, float dt)
        {
            if (!Day[Shift].Covers(hour)) { Shift = Array.FindIndex(Day, s => s.Covers(hour)); Stop = 0; Waited = 0f; }
            var round = Day[Shift].Round;
            var to = round[Stop];
            if (Waited > 0f || Go(h, to.X + Hotel.Wide * to.Y, Pace, dt))
            {
                Waited += dt;
                // Looks from side to side while there
                float want = to.Face + (Day[Shift].Asleep ? 0f : 50f * (float)Math.Sin(Waited * 1.1f));
                Face += Turn(Face, want) * Math.Min(1f, dt * 5f);
                if (Waited < to.Wait || round.Length == 1) return;
                Waited = 0f;
                Stop = (Stop + 1) % round.Length;
            }
        }

        public static float Turn(float from, float to)
        {
            float d = (to - from) % 360f;
            return d > 180f ? d - 360f : d < -180f ? d + 360f : d;
        }

        /// <summary> Walks towards a square; true once there </summary>
        public bool Go(Hotel h, int cell, float pace, float dt)
        {
            var field = h.To(cell);
            int x = (int)X, y = (int)Y, here = x + Hotel.Wide * y;
            float gx = cell % Hotel.Wide + 0.5f, gy = cell / Hotel.Wide + 0.5f;
            if (here != cell)
            {
                // Keeps straight on while straight on is as short as any other way
                int best = -1;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + Hotel.Dx[k], ny = y + Hotel.Dy[k];
                    if (!h.Walk(nx, ny) || field[nx + Hotel.Wide * ny] >= field[here]) continue;
                    if (best < 0 || Math.Abs(Turn(Face, Angle(k))) < Math.Abs(Turn(Face, Angle(best)))) best = k;
                }
                if (best < 0) return true;
                gx = x + Hotel.Dx[best] + 0.5f;
                gy = y + Hotel.Dy[best] + 0.5f;
            }
            float dx = gx - X, dy = gy - Y, far = (float)Math.Sqrt(dx * dx + dy * dy), step = pace * dt;
            Walked += step;
            if (far <= step) { X = gx; Y = gy; return here == cell; }
            X += dx / far * step;
            Y += dy / far * step;
            Face += Turn(Face, (float)(Math.Atan2(dy, dx) * 180 / Math.PI)) * Math.Min(1f, dt * 9f);
            return false;
        }

        static float Angle(int k) => k == 0 ? 0f : k == 1 ? 180f : k == 2 ? 90f : -90f;

        /// <summary> How well a point is seen, from 0 to 1. Very near one is noticed from behind too </summary>
        public float Sight(Hotel h, float x, float y, float reach)
        {
            if (Asleep) return 0f;
            float dx = x - X, dy = y - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > reach) return 0f;
            if (d > 1.1f && Math.Abs(Turn(Face, (float)(Math.Atan2(dy, dx) * 180 / Math.PI))) > HalfAngle) return 0f;
            return h.Sees(X, Y, x, y) ? 1f - 0.7f * d / reach : 0f;
        }

        static Stop S(int x, int y, float wait, float face) => new Stop(x, y, wait, face);

        public static Employee[] Everybody()
        {
            return new[]
            {
                new Employee { Name = "Manager", Day = new[]
                {
                    new Shift(7f, 9f, false, S(12, 24, 9f, 180f), S(6, 21, 7f, 90f)),
                    new Shift(9f, 12f, false, S(22, 4, 5f, 90f), S(20, 12, 3f, 90f), S(29, 17, 3f, 0f), S(41, 12, 3f, -90f), S(12, 5, 5f, -90f)),
                    new Shift(12f, 13f, false, S(37, 25, 20f, -45f)),
                    new Shift(13f, 18f, false, S(30, 4, 14f, -90f), S(31, 8, 3f, 180f), S(20, 13, 4f, 90f), S(24, 4, 4f, 180f)),
                    new Shift(18f, 20f, false, S(7, 21, 9f, 90f), S(12, 24, 9f, 180f)),
                    new Shift(20f, 22f, false, S(25, 25, 14f, -30f), S(33, 25, 14f, -150f)),
                    new Shift(22f, 7f, true, S(33, 4, 999f, -90f)),
                } },
                new Employee { Name = "Day porter", Day = new[]
                {
                    new Shift(7f, 22f, false, S(2, 18, 2f, 0f), S(20, 17, 2f, 0f), S(41, 18, 2f, -90f), S(41, 8, 2f, 180f), S(20, 8, 2f, 180f), S(2, 8, 2f, 0f), S(20, 9, 1f, 90f)),
                    new Shift(22f, 7f, true, S(41, 2, 999f, 180f)),
                } },
                new Employee { Name = "Night porter", Day = new[]
                {
                    new Shift(7f, 14f, true, S(38, 5, 999f, 0f)),
                    new Shift(14f, 22f, false, S(3, 4, 6f, 180f), S(12, 8, 2f, 180f), S(39, 5, 6f, -90f), S(31, 5, 4f, -90f)),
                    new Shift(22f, 7f, false, S(2, 7, 3f, 0f), S(3, 4, 3f, -90f), S(20, 7, 3f, 90f), S(39, 5, 3f, -90f), S(41, 17, 3f, 180f), S(39, 21, 3f, 90f), S(20, 18, 3f, 180f), S(2, 17, 3f, 0f), S(19, 21, 3f, 90f), S(20, 13, 2f, -90f)),
                } },
                new Employee { Name = "Concierge", Day = new[]
                {
                    new Shift(6f, 13f, false, S(20, 1, 999f, 70f)),
                    new Shift(13f, 15f, false, S(29, 5, 12f, -90f), S(20, 1, 12f, 70f)),
                    new Shift(15f, 1f, false, S(20, 1, 999f, 70f)),
                    new Shift(1f, 6f, true, S(20, 1, 999f, 70f)),
                } },
                new Employee { Name = "Cook", Day = new[]
                {
                    new Shift(5f, 14f, false, S(18, 24, 7f, 90f), S(21, 25, 5f, 0f), S(18, 21, 6f, -90f)),
                    new Shift(14f, 16f, false, S(13, 21, 10f, 135f), S(41, 22, 14f, 0f)),
                    new Shift(16f, 21f, false, S(18, 24, 7f, 90f), S(21, 25, 5f, 0f), S(17, 21, 6f, -90f)),
                    new Shift(21f, 5f, true, S(17, 25, 999f, 90f)),
                } },
                new Employee { Name = "Maid", Day = new[]
                {
                    new Shift(7f, 9f, false, S(38, 5, 6f, -90f), S(41, 2, 5f, 90f)),
                    new Shift(9f, 12f, false, S(3, 12, 6f, 90f), S(9, 12, 6f, 90f), S(15, 12, 6f, 90f), S(25, 12, 6f, 90f), S(31, 12, 6f, 90f), S(37, 12, 6f, 90f)),
                    new Shift(12f, 17f, false, S(38, 5, 12f, -90f), S(31, 24, 8f, 90f), S(12, 2, 8f, 0f)),
                    new Shift(17f, 22f, false, S(4, 4, 7f, -90f), S(38, 5, 9f, -90f)),
                    new Shift(22f, 7f, true, S(30, 5, 999f, 0f)),
                } },
            };
        }
    }
}
