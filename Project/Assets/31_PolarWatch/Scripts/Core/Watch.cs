// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototypes.PolarWatch
{
    /// <summary> What came out of the ice, each with one sense </summary>
    public enum Kind
    {
        /// <summary> Moves only while nobody looks at it </summary>
        Rime,
        /// <summary> Goes to the brightest lamp, and breaks it </summary>
        Lantern,
        /// <summary> Goes to the last loud noise </summary>
        Echo,
        /// <summary> Goes to the warmth of the heater, and backs away from the cold </summary>
        Thaw
    }

    public enum Ending { None, Taken, Frozen, Dawn }

    public sealed class Thing
    {
        public Kind Kind;
        public int Room, To = -1;
        public float Share, Wait, Knock;
        public bool Frozen, Retreat;
        public bool Moving => To >= 0;
        public bool AtDoor => !Moving && Room >= Station.West && Room <= Station.East;
    }

    /// <summary>
    ///     A night at the controls. Everything runs off one small generator: hatches, lamps, the heater and the monitor share
    ///     its load and its fuel, and too much at once trips it. Shutting all three hatches is never affordable, so each thing
    ///     has to be answered with what it cares about
    /// </summary>
    public sealed class Watch
    {
        public const float Dt = 1f / 30f, Length = 240f, Capacity = 6f, Fuel = 100f, Burn = 0.09f;
        /// <summary> How long something stands at an open hatch before it comes in </summary>
        public const float Patience = 6f;
        public const float SpeakerCost = 1.5f, SpeakerRest = 7f, BlackoutTime = 5f, TripAfter = 2f, Freezing = -20f;

        public readonly Station Place;
        public readonly List<Thing> Things = new List<Thing>();
        public readonly bool[] Shut = new bool[3], Lamp = new bool[Station.Rooms];
        public readonly float[] LampBroken = new float[Station.Rooms];
        public readonly List<string> News = new List<string>();
        public readonly int Night;

        public bool Monitor, Heater = true;
        public int Camera = Station.North;
        public float Left = Fuel, Warmth = 12f, Time, Overload, Blackout, SpeakerWait, NoiseAge = 99f;
        public int NoiseRoom = -1, Trips;
        public Ending Ending;
        public Thing Taker;

        readonly System.Random random;

        public Watch(Station place, int night, int seed)
        {
            Place = place;
            Night = Mathf.Clamp(night, 1, 5);
            random = new System.Random(seed * 7919 + night);
            // One more thing each night until all four are out
            var order = new[] { Kind.Rime, Kind.Echo, Kind.Lantern, Kind.Thaw };
            for (int k = 0; k < Mathf.Min(4, Night + 1); k++) Things.Add(new Thing { Kind = order[k], Room = Lair(order[k]), Wait = Period(order[k]) * (1.5f + (float)random.NextDouble()) });
        }

        // ───────────────────────────── The controls ─────────────────────────────

        public bool Powered => Left > 0f && Blackout <= 0f;

        public float Load
        {
            get
            {
                if (!Powered) return 0f;
                float load = 1f + (Monitor ? 1f : 0f) + (Heater ? 2f : 0f);
                foreach (bool s in Shut) load += s ? 2f : 0f;
                foreach (bool l in Lamp) load += l ? 1f : 0f;
                return load;
            }
        }

        public float Hour => Mathf.Clamp01(Time / Length);

        /// <summary> Hatches fall shut with a bang that carries, and open without a sound </summary>
        public void Hatch(int side)
        {
            if (!Powered || Ending != Ending.None) return;
            Shut[side] = !Shut[side];
            if (Shut[side]) Noise(side + 1);
            News.Add(Shut[side] ? "shut" + side : "open" + side);
        }

        public void ToggleLamp(int room)
        {
            if (!Powered || Ending != Ending.None || room == Station.Watch || LampBroken[room] > 0f) return;
            Lamp[room] = !Lamp[room];
            News.Add("lamp");
        }

        public void ToggleHeater()
        {
            if (!Powered || Ending != Ending.None) return;
            Heater = !Heater;
            News.Add("heater");
        }

        public void Speak(int room)
        {
            if (!Powered || Ending != Ending.None || room == Station.Watch || SpeakerWait > 0f) return;
            Left = Mathf.Max(0f, Left - SpeakerCost);
            SpeakerWait = SpeakerRest;
            Noise(room);
            News.Add("speaker");
        }

        void Noise(int room)
        {
            NoiseRoom = room;
            NoiseAge = 0f;
        }

        /// <summary> True while a lit screen shows the thing </summary>
        public bool Seen(Thing t) => Monitor && Powered && WhereIs(t) == Camera;

        public Vector3 Position(Thing t, out Vector3 facing)
        {
            if (t.Moving) return Place.Along(t.Room, t.To, t.Share, out facing);
            var p = Place.World.Top(Place.Room[t.Room].Spot);
            facing = t.AtDoor ? (Place.World.Top(Place.Hatches[t.Room - 1]) - p).normalized : (Place.Room[t.Room].Camera - p);
            facing.y = 0f;
            facing = facing.normalized;
            return p + (t.AtDoor ? Vector3.zero : Offset(t.Kind));
        }

        // They share rooms without standing in each other
        static Vector3 Offset(Kind k) => k == Kind.Rime ? new Vector3(-0.5f, 0f, 0.5f) : k == Kind.Lantern ? new Vector3(0.6f, 0f, 0.7f) : k == Kind.Echo ? new Vector3(-0.6f, 0f, -0.6f) : new Vector3(0.6f, 0f, -0.4f);

        public int WhereIs(Thing t) => t.Moving ? Place.RoomAt(Place.Along(t.Room, t.To, t.Share, out _)) : t.Room;

        // ───────────────────────────── The night ─────────────────────────────

        /// <summary> Seconds between two moves; they hurry on later nights and as dawn gets near </summary>
        public float Period(Kind k)
        {
            float slow = k == Kind.Rime ? 9f : k == Kind.Lantern ? 8f : k == Kind.Echo ? 8f : 10f;
            return slow * Mathf.Lerp(1.6f, 0.8f, (Night - 1) / 4f) * Mathf.Lerp(1f, 0.75f, Hour);
        }

        public void Step()
        {
            News.Clear();
            if (Ending != Ending.None) return;
            Time += Dt;
            NoiseAge += Dt;
            SpeakerWait -= Dt;
            Power();
            Warmth = Mathf.Clamp(Warmth + (Heater && Powered ? 0.75f : -0.5f) * Dt, Freezing, 22f);
            if (Warmth <= Freezing) End(Ending.Frozen, "frozen");
            for (int r = 0; r < Station.Rooms; r++) LampBroken[r] -= Dt;
            foreach (var t in Things)
            {
                Think(t);
                if (Ending != Ending.None) return;
            }
            if (Time >= Length) End(Ending.Dawn, "dawn");
        }

        void End(Ending e, string news)
        {
            Ending = e;
            News.Add(news);
        }

        void Power()
        {
            if (Blackout > 0f)
            {
                Blackout -= Dt;
                if (Blackout <= 0f && Left > 0f) News.Add("back");
                return;
            }
            if (Left <= 0f) return;
            float load = Load;
            Left = Mathf.Max(0f, Left - load * Burn * Dt);
            if (Left <= 0f)
            {
                Off();
                News.Add("empty");
                return;
            }
            Overload = load > Capacity ? Overload + Dt : 0f;
            if (Overload < TripAfter) return;
            Overload = 0f;
            Blackout = BlackoutTime;
            Trips++;
            Off();
            News.Add("trip");
        }

        void Off()
        {
            Monitor = Heater = false;
            Array.Clear(Shut, 0, 3);
            Array.Clear(Lamp, 0, Lamp.Length);
        }

        void Think(Thing t)
        {
            t.Frozen = t.Kind == Kind.Rime && Seen(t);
            if (t.Frozen) return;
            if (t.Moving)
            {
                t.Share += Dt * Speed(t.Kind) / Place.Length(t.Room, t.To);
                if (t.Share < 1f) return;
                t.Room = t.To;
                t.To = -1;
                t.Wait = (t.Retreat ? 0.2f : 1f) * Period(t.Kind) * (0.8f + 0.4f * (float)random.NextDouble());
                t.Knock = 0f;
                if (t.AtDoor) News.Add("scratch" + (t.Room - 1));
                return;
            }
            if (t.Retreat && t.Room == Lair(t.Kind)) t.Retreat = false;
            int goal = t.Retreat ? Lair(t.Kind) : Goal(t);
            if (t.Room == goal && t.Kind == Kind.Lantern && Lamp[t.Room])
            {
                // It climbs to the lamp and breaks it
                t.Knock += Dt;
                if (t.Knock < 9f) return;
                t.Knock = 0f;
                Lamp[t.Room] = false;
                LampBroken[t.Room] = 40f;
                News.Add("smash");
                return;
            }
            if (t.AtDoor && goal == Station.Watch)
            {
                t.Knock += Dt;
                if (t.Knock < Patience) return;
                if (!Shut[t.Room - 1])
                {
                    Taker = t;
                    End(Ending.Taken, "taken");
                    return;
                }
                // It gives up on this side, and is a long way off before it tries again
                t.Retreat = true;
                Go(t, Towards(t.Room, Lair(t.Kind)));
                return;
            }
            t.Wait -= Dt * (t.AtDoor ? 4f : 1f);
            if (t.Wait > 0f || goal == t.Room) return;
            Go(t, Towards(t.Room, goal));
        }

        static float Speed(Kind k) => k == Kind.Rime ? 3.2f : k == Kind.Lantern ? 1.8f : k == Kind.Echo ? 2.6f : 1.3f;

        void Go(Thing t, int to)
        {
            if (t.AtDoor)
            {
                News.Add("leaves" + (t.Room - 1));
                // Whoever else is still there goes on scratching
                foreach (var o in Things)
                    if (o != t && o.AtDoor && o.Room == t.Room) News.Add("scratch" + (t.Room - 1));
            }
            t.To = to;
            t.Share = 0f;
        }

        /// <summary> The room each one wants to be in: the watch room, unless something it cares about more is somewhere else </summary>
        public int Goal(Thing t)
        {
            switch (t.Kind)
            {
                case Kind.Lantern:
                    int best = Station.Watch;
                    for (int r = 1; r < Station.Rooms; r++)
                        if (Lamp[r] && (best == Station.Watch || Place.Steps[t.Room, r] < Place.Steps[t.Room, best])) best = r;
                    return best;
                case Kind.Echo:
                    // A bang at a hatch brings it to that hatch, and once there it knows who made it
                    return NoiseAge > 16f || NoiseRoom <= Station.East ? Station.Watch : NoiseRoom;
                case Kind.Thaw:
                    return Heater || !Powered ? Station.Watch : 9;
                default: return Station.Watch;
            }
        }

        /// <summary> The next room on a shortest way; between equals it tosses a coin, and Echo makes for the hatch that banged </summary>
        int Towards(int from, int goal)
        {
            int pick = -1, ties = 0, least = int.MaxValue;
            foreach (int n in Place.Room[from].Next)
            {
                if (n == Station.Watch) continue;
                int d = Place.Steps[n, goal];
                if (d < 0 || d > least) continue;
                ties = d < least ? 1 : ties + 1;
                least = d;
                if (random.Next(ties) == 0) pick = n;
            }
            return pick;
        }

        /// <summary> Where each one came in, and where it goes back to when a hatch stays shut </summary>
        static int Lair(Kind k) => k == Kind.Rime ? 8 : k == Kind.Lantern ? 7 : k == Kind.Echo ? 6 : 9;
    }
}
