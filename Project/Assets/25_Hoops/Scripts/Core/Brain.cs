// Miguel Rodríguez Gallego
using UnityEngine;

namespace Prototypes.Hoops
{
    public interface IPlayerBrain
    {
        PlayerInput Think(Match m, Player me);
    }

    /// <summary>
    ///     Attacks by driving at the hoop, stopping to shoot where nobody bothers it; defends by staying between the rival
    ///     and the hoop. It sees with a delay and lets the ball go with an error, both smaller the higher its skill
    /// </summary>
    public sealed class Brain : IPlayerBrain
    {
        readonly System.Random random;
        readonly float skill;
        float spot, release, seenJump, exposed;
        bool hadBall, bites;

        public string Doing = "";

        public Brain(int seed, float skill = 0.7f)
        {
            random = new System.Random(seed);
            this.skill = Mathf.Clamp01(skill);
        }

        float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

        public PlayerInput Think(Match m, Player me)
        {
            if (!hadBall && me.HasBall)
            {
                spot = Range(2.5f, 8.5f);
                NewRelease();
            }
            hadBall = me.HasBall;
            if (me.HasBall) return Attack(m, me);
            return m.Ball.Holder < 0 ? Chase(m, me) : Defend(m, me);
        }

        void NewRelease() => release = Range(-1f, 1f) * Mathf.Lerp(0.55f, 0.14f, skill);

        PlayerInput Attack(Match m, Player me)
        {
            int way = Match.Way(me.Team);
            float d = Mathf.Abs(Match.HoopX(me.Team) - me.Position.x);
            var rival = m.Rival(me);
            float ahead = (rival.Position.x - me.Position.x) * way;
            if (!me.Grounded)
            {
                Doing = me.Charging ? "shoots" : "";
                // Close in, keep the ball and reach for the rim; otherwise let go near the top of the jump
                bool dunking = d < 1.6f && Mathf.Abs(me.Velocity.x) > 1.5f;
                return new PlayerInput { Move = dunking ? way : 0f, Shoot = dunking ? Match.Timing(me) > -0.75f : Match.Timing(me) > release };
            }
            bool open = ahead < -0.2f || ahead > 2f || rival.Stagger > 0.1f;
            if (d < 2.3f && Mathf.Abs(me.Velocity.x) > 2f || d < 1f)
            {
                Doing = "goes up";
                return new PlayerInput { Move = way, Shoot = true };
            }
            if (open && d < spot && d > 2.6f && (ahead > 2f || d > 5f) || m.ShotClock < 1.5f && d < 11f)
            {
                NewRelease();
                Doing = "pulls up";
                return new PlayerInput { Shoot = true };
            }
            Doing = "drives";
            // A hand reaching for the ball: turn the back to it for a moment
            if (ahead > 0f && ahead < 1.2f && me.Exposed && skill > 0.5f && rival.StealWait <= 0f && random.NextDouble() < 0.05 * skill) return new PlayerInput { Move = -way };
            return new PlayerInput { Move = way };
        }

        PlayerInput Defend(Match m, Player me)
        {
            var rival = m.Rival(me);
            int way = Match.Way(rival.Team);
            float d = rival.Position.x - me.Position.x;
            var input = new PlayerInput();
            if (!rival.Grounded)
            {
                if (seenJump <= 0f) bites = random.NextDouble() < 0.45 + 0.5 * skill;
                seenJump += Match.Dt;
                Doing = "contests";
                if (bites && seenJump > Mathf.Lerp(0.3f, 0.12f, skill) && Mathf.Abs(d) < 1.8f && me.Grounded) input.Jump = true;
                input.Move = Mathf.Abs(d) > 0.5f ? Mathf.Sign(d) : 0f;
                return input;
            }
            seenJump = 0f;
            Doing = "guards";
            float hoop = Match.HoopX(rival.Team);
            float want = rival.Position.x + way * 1f;
            want = way > 0 ? Mathf.Min(want, hoop) : Mathf.Max(want, hoop);
            float off = want - me.Position.x;
            input.Move = Mathf.Abs(off) > 0.15f ? Mathf.Clamp(off * 3f, -1f, 1f) : 0f;
            if (Mathf.Abs(d) < Match.StealReach && me.StealWait <= 0f)
            {
                exposed = rival.Exposed ? exposed + Match.Dt : 0f;
                if (exposed > Mathf.Lerp(0.16f, 0.06f, skill) && random.NextDouble() < 0.012 + 0.02 * skill)
                {
                    input.Steal = true;
                    input.Move = Mathf.Sign(d);
                    exposed = 0f;
                }
            }
            return input;
        }

        PlayerInput Chase(Match m, Player me)
        {
            Doing = "rebounds";
            float x = m.Landing();
            float off = x - me.Position.x;
            bool reach = Mathf.Abs(m.Ball.Position.x - me.Position.x) < 0.6f && m.Ball.Velocity.y < 0f && m.Ball.Position.y > 2.6f && m.Ball.Position.y < 3.6f;
            return new PlayerInput { Move = Mathf.Abs(off) > 0.1f ? Mathf.Clamp(off * 4f, -1f, 1f) : 0f, Jump = reach && skill > 0.3f };
        }
    }

    /// <summary> Presses buttons at random, to measure the brain against </summary>
    public sealed class RandomBrain : IPlayerBrain
    {
        readonly System.Random random;
        PlayerInput held;
        float left;

        public RandomBrain(int seed) => random = new System.Random(seed);

        public PlayerInput Think(Match m, Player me)
        {
            left -= Match.Dt;
            if (left > 0f) return held;
            left = 0.1f + (float)random.NextDouble() * 0.4f;
            held = new PlayerInput { Move = random.Next(3) - 1, Jump = random.Next(5) == 0, Shoot = random.Next(4) == 0, Steal = random.Next(4) == 0 };
            return held;
        }
    }
}
