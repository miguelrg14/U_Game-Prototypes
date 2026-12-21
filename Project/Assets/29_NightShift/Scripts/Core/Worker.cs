// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Prototypes.Shared;

namespace Prototypes.NightShift
{
    /// <summary>
    ///     Works the night by itself. It knows the floor plan and where things are, but it only knows where the creature is
    ///     when it can hear its steps or see it
    /// </summary>
    public sealed class Worker
    {
        readonly Night night;
        readonly int[] mine = new int[Basement.Size * Basement.Size], beast = new int[Basement.Size * Basement.Size];
        public string Doing { get; private set; } = "";
        public List<Vector2Int> Route { get; private set; }
        float replan, wait, throwRest;
        Vector2Int goal, lastKnown;
        bool known;
        Vector3 look = Vector3.forward;
        /// <summary> Sneaks and hides; without it, it just goes from fuse to fuse </summary>
        public bool Careful = true;

        public Worker(Night n) => night = n;

        Basement Place => night.Place;

        public Intent Think()
        {
            if (night.Ending != Ending.None) return default;
            replan -= Night.Dt;
            throwRest -= Night.Dt;
            var here = Place.Standing(night.Position);
            // Its steps carry about thirteen metres
            known = night.Apart >= 0 && night.Apart <= 13 || night.Mood == Mood.Chase;
            if (known) lastKnown = Columns.CellOf(night.Beast);

            if (night.Hidden >= 0)
            {
                Doing = "Hiding";
                wait += Night.Dt;
                bool safe = !known && wait > 2f || night.Apart > 9 && wait > 4f || wait > 25f;
                return new Intent { Use = safe && night.Opening <= 0f, Torch = night.Torch, Look = Out(night.Hidden) };
            }
            wait = 0f;

            if (Careful && known)
            {
                if (night.Mood == Mood.Chase || night.Mood == Mood.Dazzled || night.Mood == Mood.Hunt && night.Apart < 9 || night.Apart < 5) return Flee(here);
                if (night.Cans > 0 && throwRest <= 0f && night.Apart > 5 && night.Apart < 11 && night.Mood != Mood.Chase)
                {
                    var side = Away(here);
                    if (side != Vector3.zero)
                    {
                        throwRest = 12f;
                        Doing = "Throwing a can to draw it off";
                        look = side;
                        return new Intent { Throw = true, Look = side };
                    }
                }
            }

            Vector2Int to;
            if (night.PowerOn)
            {
                to = Place.Lift;
                Doing = "Running for the lift";
            }
            else if (night.Fuses.Count == 0)
            {
                to = Place.Panel;
                Doing = "Taking the fuses to the box";
                if (night.AtPanel) return new Intent { Use = true, Look = look };
            }
            else
            {
                Place.Flood(here, mine);
                to = night.Fuses.OrderBy(f => mine[Basement.Index(f)]).First();
                Doing = "Looking for a fuse";
            }
            bool quiet = Careful && known && night.Apart < 11 && !night.PowerOn;
            if (quiet) Doing += ", quietly";
            return Go(here, to, night.PowerOn && night.Stamina > 0.05f, quiet, !quiet);
        }

        /// <summary> A direction with a long clear throw that does not lead where we are going </summary>
        Vector3 Away(Vector2Int here)
        {
            Vector3 best = Vector3.zero;
            float far = 6f;
            var on = Route != null && Route.Count > 3 ? (Place.World.Top(Route[3]) - night.Position).normalized : Vector3.zero;
            for (int k = 0; k < 16; k++)
            {
                var d = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward;
                if (Vector3.Dot(d, on) > 0.3f) continue;
                Place.World.Raycast(night.Eye, d, 12f, out float free, out _);
                if (free <= far) continue;
                far = free;
                best = d;
            }
            return best;
        }

        Vector3 Out(int locker)
        {
            var l = Place.Lockers[locker];
            return new Vector3(l.front.x - l.at.x, 0f, l.front.y - l.at.y);
        }

        Intent Go(Vector2Int here, Vector2Int to, bool run, bool sneak, bool light)
        {
            if (replan <= 0f || goal != to || Route == null)
            {
                goal = to;
                replan = 0.5f;
                if (known) Place.Flood(lastKnown, beast);
                Route = Place.World.Path(here, to, (a, b) =>
                {
                    if (Place.World[b] > 0.1f) return float.PositiveInfinity;
                    int d = known && Careful ? beast[Basement.Index(b)] : 99;
                    return d >= 0 && d < 9 ? (9 - d) * 1.6f : 0f;
                });
            }
            if (Route == null) return new Intent { Look = look };
            while (Route.Count > 1 && here == Route[0]) Route.RemoveAt(0);
            var way = Place.World.Top(Route[0]) - night.Position;
            way.y = 0f;
            // Looks a few steps ahead, not at its feet
            var ahead = Place.World.Top(Route[Mathf.Min(Route.Count - 1, 3)]) - night.Position;
            ahead.y = 0f;
            if (ahead.magnitude > 0.5f) look = Vector3.RotateTowards(look, ahead.normalized + Vector3.down * 0.12f, 3.2f * Night.Dt, 1f).normalized;
            bool wantLight = light && night.Battery > 0.02f;
            return new Intent { Move = way.magnitude > 0.05f ? way.normalized : Vector3.zero, Look = look, Run = run, Sneak = sneak, Torch = wantLight != night.Torch && (night.Battery > 0f || night.Torch) };
        }

        /// <summary> To a locker if it can be reached unseen, or to wherever it would arrive much later than us </summary>
        Intent Flee(Vector2Int here)
        {
            Place.Flood(here, mine);
            Place.Flood(lastKnown, beast);
            bool chased = night.Mood == Mood.Chase;
            var to = night.BeastEye - night.Eye;
            if (chased && to.magnitude < 6f && night.Battery >= Night.FlashCost && night.SeesYou)
            {
                Doing = "Dazzling it";
                look = Vector3.RotateTowards(look, to.normalized, 9f * Night.Dt, 1f).normalized;
                return new Intent { Flash = Vector3.Angle(look, to) < 8f, Look = look, Move = new Vector3(-to.x, 0f, -to.z).normalized };
            }
            // So close to the end, only the lift matters
            if (night.PowerOn && mine[Basement.Index(Place.Lift)] < beast[Basement.Index(Place.Lift)])
            {
                Doing = "Running for the lift";
                return Go(here, Place.Lift, true, false, false);
            }
            // Straight after it loses sight it still knows where we went: a locker then is a trap
            if (!night.SeesYou && (!chased || night.Unseen > 0.7f))
            {
                int at = night.NearLocker;
                if (at >= 0 && night.Apart > 3) return new Intent { Use = true, Look = look };
                int best = -1, near = 14;
                for (int k = 0; k < Place.Lockers.Count; k++)
                {
                    int f = Basement.Index(Place.Lockers[k].front);
                    // Unless it would get there first
                    if (mine[f] < 0 || mine[f] >= near || mine[f] + 4 > beast[f]) continue;
                    near = mine[f];
                    best = k;
                }
                if (best >= 0)
                {
                    Doing = "Making for a locker";
                    return Go(here, Place.Lockers[best].front, night.Mood == Mood.Dazzled, !chased && night.Apart > 4 && night.Apart < 8, false);
                }
            }
            if (replan <= 0f || !Doing.StartsWith("Running a"))
            {
                float bestWorth = float.MinValue;
                int spot = Basement.Index(here);
                for (int i = 0; i < mine.Length; i++)
                {
                    if (mine[i] < 0 || mine[i] > 30) continue;
                    float worth = beast[i] - mine[i] * 0.9f + Mathf.Min(beast[i], 25) * 0.4f;
                    if (worth <= bestWorth || beast[i] <= mine[i]) continue;
                    bestWorth = worth;
                    spot = i;
                }
                fleeTo = Basement.Cell(spot);
            }
            if (night.Mood == Mood.Dazzled && night.FlashAge < 0.5f) return new Intent { Look = look, Move = new Vector3(-look.x, 0f, -look.z).normalized };
            Doing = chased ? "Running away" : "Backing away";
            bool dash = chased || night.Mood == Mood.Dazzled;
            return Go(here, fleeTo, dash, !dash && night.Apart > 4 && night.Apart < 8, false);
        }

        Vector2Int fleeTo;
    }
}
