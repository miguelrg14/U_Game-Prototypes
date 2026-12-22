// Miguel Rodríguez Gallego
namespace Prototypes.LateCheckout
{
    /// <summary> The other guests, who gave up long ago and follow the timetable. They see nothing and say nothing </summary>
    public static class Guests
    {
        static readonly int[,] dining = { { 4, 23 }, { 5, 21 }, { 9, 23 }, { 10, 21 }, { 4, 26 }, { 9, 24 } };
        static readonly int[,] terrace = { { 37, 24 }, { 39, 24 }, { 41, 23 }, { 37, 21 }, { 39, 26 }, { 41, 21 } };
        static readonly int[,] theatre = { { 27, 22 }, { 29, 22 }, { 31, 22 }, { 27, 24 }, { 30, 24 }, { 32, 24 } };
        static readonly int[,] free = { { 10, 2 }, { 24, 4 }, { 14, 2 }, { 37, 23 }, { 28, 25 }, { 20, 14 } }, more = { { 25, 3 }, { 41, 14 }, { 10, 18 }, { 15, 4 }, { 13, 24 }, { 33, 18 } };
        static readonly int[] rooms = { 3, 15, 25, 31, 37, 25 };

        public static Employee[] Everybody()
        {
            var all = new Employee[6];
            for (int k = 0; k < 6; k++)
            {
                Stop At(int[,] where, float face) => new Stop(where[k, 0], where[k, 1], 999f, face);
                var bed = new Stop(rooms[k] + (k == 5 ? 1 : 0), 12, 999f, 90f);
                all[k] = new Employee
                {
                    Name = "Guest", Day = new[]
                    {
                        new Shift(7f, 9f, false, At(dining, k % 2 == 0 ? -90f : 90f)), new Shift(9f, 12f, false, new Stop(free[k, 0], free[k, 1], 11f, 90f), new Stop(more[k, 0], more[k, 1], 9f, 0f)),
                        new Shift(12f, 13f, false, At(terrace, 90f)), new Shift(13f, 18f, false, new Stop(more[k, 0], more[k, 1], 14f, 180f), new Stop(free[k, 0], free[k, 1], 10f, -90f), bed),
                        new Shift(18f, 20f, false, At(dining, k % 2 == 0 ? -90f : 90f)), new Shift(20f, 22f, false, At(theatre, 90f)), new Shift(22f, 7f, true, bed),
                    }
                };
            }
            return all;
        }
    }
}
