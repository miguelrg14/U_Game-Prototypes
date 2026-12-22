// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.PolarWatch
{
    /// <summary>
    ///     Plays the night with what a person has: the picture on the screen and the scratching at the hatches. It never reads
    ///     where a thing is unless the camera it is looking through shows it. Careless, it only slams the hatch that is scratched
    /// </summary>
    public sealed class Keeper
    {
        readonly Watch watch;
        readonly bool careful;
        readonly float[] scratch = { -1f, -1f, -1f };
        readonly int[] who = { -1, -1, -1 };
        readonly float[] shutFor = new float[3];
        float look, act;
        int lure = -1, round;
        public string Doing = "";

        public Keeper(Watch watch, bool careful = true)
        {
            this.watch = watch;
            this.careful = careful;
        }

        /// <summary> Call after each step of the night, with its news still there </summary>
        public void Think()
        {
            foreach (string n in watch.News)
            {
                if (n.StartsWith("scratch"))
                {
                    scratch[n[7] - '0'] = 0f;
                    who[n[7] - '0'] = -1;
                }
                if (n.StartsWith("leaves")) scratch[n[6] - '0'] = -1f;
            }
            for (int s = 0; s < 3; s++)
                if (scratch[s] >= 0f) scratch[s] += Watch.Dt;
                else shutFor[s] += Watch.Dt;
            act -= Watch.Dt;
            look -= Watch.Dt;
            if (act > 0f || !watch.Powered) return;

            // A shut hatch with nobody behind it is load for nothing
            for (int s = 0; s < 3; s++)
                if (careful && watch.Shut[s] && scratch[s] < 0f)
                {
                    int side = s;
                    Hand(() => watch.Hatch(side));
                    return;
                }
            Heat();
            int door = Oldest();
            if (door < 0)
            {
                Doing = "Going round the cameras";
                for (int s = 0; s < 3; s++)
                    if (watch.Shut[s]) Hand(() => watch.Hatch(s));
                Round();
                return;
            }
            if (!careful)
            {
                if (watch.Monitor) watch.Monitor = false;
                for (int s = 0; s < 3; s++)
                    if (watch.Shut[s] != scratch[s] >= 0f)
                    {
                        int side = s;
                        Hand(() => watch.Hatch(side));
                        return;
                    }
                return;
            }
            Answer(door);
        }

        void Hand(System.Action press)
        {
            press();
            act = 0.35f;
        }

        void Heat()
        {
            // Warm up while it is quiet, let it cool while there is trouble
            bool want = watch.Heater ? watch.Warmth < (careful ? 14f : 20f) : watch.Warmth < (careful ? -8f : 0f);
            if (want && careful && watch.Load + 2f > Watch.Capacity) return;
            if (want != watch.Heater) Hand(watch.ToggleHeater);
        }

        /// <summary> Finds the generator some room, letting go first of what is missed the least </summary>
        bool Spare(float load)
        {
            if (watch.Load + load > Watch.Capacity && watch.Heater) watch.ToggleHeater();
            for (int r = 0; r < Station.Rooms && watch.Load + load > Watch.Capacity; r++)
                if (watch.Lamp[r]) watch.ToggleLamp(r);
            return watch.Load + load <= Watch.Capacity;
        }

        int Oldest()
        {
            int best = -1;
            for (int s = 0; s < 3; s++)
                if (scratch[s] >= 0f && (best < 0 || watch.Shut[best] && !watch.Shut[s] || watch.Shut[best] == watch.Shut[s] && scratch[s] > scratch[best])) best = s;
            return best;
        }

        void Round()
        {
            if (!careful) return;
            if (!watch.Monitor) Hand(() => watch.Monitor = true);
            if (look > 0f) return;
            look = 1.2f;
            round = (round + 1) % 7;
            watch.Camera = 4 + round;
        }

        void Answer(int door)
        {
            int room = door + 1;
            Doing = "Who is at the " + new[] { "west", "north", "east" }[door] + " hatch?";
            if (watch.Shut[door])
            {
                // Rime only gives up while nobody looks, and nothing gets through, so the eyes go elsewhere
                Doing = "Waiting for it to give up";
                if (who[door] == (int)Kind.Rime) watch.Monitor = false;
                return;
            }
            if (!watch.Monitor) Hand(() => watch.Monitor = true);
            if (watch.Camera != room)
            {
                Hand(() => watch.Camera = room);
                return;
            }
            who[door] = -1;
            int there = 0;
            foreach (var t in watch.Things)
                if (t.AtDoor && watch.Seen(t))
                {
                    there++;
                    if (who[door] != (int)Kind.Rime) who[door] = (int)t.Kind;
                }
            if (who[door] < 0)
            {
                scratch[door] = -1f;
                return;
            }
            var kind = (Kind)who[door];
            // Whatever has been there for long gets the hatch. Rime cannot be waited out by looking for ever, so it always does
            if ((kind == Kind.Rime || there > 1 || scratch[door] > 3.2f) && !watch.Shut[door])
            {
                Doing = $"{kind}: shut it out";
                Spare(2f);
                Hand(() => watch.Hatch(door));
                return;
            }
            switch (kind)
            {
                case Kind.Lantern:
                    Doing = "Lantern: a lamp far away";
                    for (int r = 0; r < Station.Rooms; r++)
                        if (watch.Lamp[r]) return;
                    lure = Lure(room, r => watch.LampBroken[r] <= 0f);
                    if (Spare(1f)) Hand(() => watch.ToggleLamp(lure));
                    break;
                case Kind.Echo:
                    Doing = "Echo: a voice far away";
                    if (watch.SpeakerWait <= 0f) Hand(() => watch.Speak(Lure(room, r => true)));
                    break;
                case Kind.Thaw:
                    Doing = "Thaw: let it get cold";
                    if (watch.Heater && watch.Warmth > -12f) Hand(watch.ToggleHeater);
                    break;
            }
        }

        int Lure(int from, System.Func<int, bool> able)
        {
            int best = 4;
            for (int r = 4; r < Station.Rooms; r++)
                if (able(r) && (!able(best) || watch.Place.Steps[from, r] > watch.Place.Steps[from, best])) best = r;
            return best;
        }
    }
}
