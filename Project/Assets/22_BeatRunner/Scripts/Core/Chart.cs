// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.BeatRunner
{
    public enum NoteKind { Orb, Hurdle, Bar }

    public struct Note
    {
        public float Time;
        public int Lane;
        public NoteKind Kind;
    }

    /// <summary>
    ///     The course built from a song. Kicks near the beat grid become hurdles to jump, strong high hits on the beat
    ///     become bars to slide under, and the other onsets, snapped to eighth notes, become orbs whose lane follows
    ///     how bright the sound is. Gaps keep every obstacle readable and nothing ever sits on an orb
    /// </summary>
    public sealed class Chart
    {
        public const int Lanes = 3;
        public const float ObstacleGap = 0.42f, OrbGap = 0.14f;
        public readonly List<Note> Notes = new List<Note>();
        public float Bpm, Offset, Duration;

        public static Chart Build(Analysis a, int seed)
        {
            var random = new Random(seed);
            var c = new Chart { Bpm = a.Bpm, Offset = a.Offset, Duration = a.Duration };
            float lead = 2.5f; // nothing in the first seconds: time to get ready
            int lastLane = 1;
            var taken = new List<Note>();

            // Obstacles first, strongest onsets first so the best hits win the room
            foreach (var o in a.Onsets.Where(o => o.Band != 0 && o.Time > lead && o.Time < a.Duration - 1f).OrderByDescending(o => o.Strength))
            {
                if (o.Strength < 0.3f || a.GridDistance(o.Time, 2) > 0.07f) continue;
                float t = a.Snap(o.Time, 2);
                if (taken.Any(n => Math.Abs(n.Time - t) < ObstacleGap)) continue;
                var kind = o.Band == 1 ? NoteKind.Hurdle : NoteKind.Bar;
                taken.Add(new Note { Time = t, Lane = random.Next(Lanes), Kind = kind });
            }
            taken.Sort((p, q) => p.Time.CompareTo(q.Time));
            // Two obstacles in a row in the same lane would ask for two actions at once: move the second over
            for (int i = 1; i < taken.Count; i++)
                if (taken[i].Lane == taken[i - 1].Lane && taken[i].Time - taken[i - 1].Time < 0.7f)
                {
                    var n = taken[i];
                    n.Lane = (n.Lane + 1 + random.Next(2)) % Lanes;
                    taken[i] = n;
                }
            c.Notes.AddRange(taken);

            // Orbs on the remaining onsets, on eighth notes, lane by brightness
            foreach (var o in a.Onsets.Where(o => o.Band == 0 && o.Time > lead && o.Time < a.Duration - 1f).OrderBy(o => o.Time))
            {
                if (o.Strength < 0.15f) continue;
                float t = a.Snap(o.Time, 2);
                if (c.Notes.Any(n => Math.Abs(n.Time - t) < OrbGap)) continue;
                int lane = o.Centroid < 0.08f ? 0 : o.Centroid < 0.16f ? 1 : 2;
                // Never more than one lane away from the last orb, so a run of orbs can be followed
                lane = Math.Max(lastLane - 1, Math.Min(lastLane + 1, lane));
                lastLane = lane;
                c.Notes.Add(new Note { Time = t, Lane = lane, Kind = NoteKind.Orb });
            }
            c.Notes.Sort((p, q) => p.Time.CompareTo(q.Time));
            return c;
        }
    }

    public struct Judgement
    {
        public Note Note;
        public bool Good;
        public string Text;
    }

    /// <summary> The runner: a lane, a jump or slide in progress, and the score. Notes are judged as the run passes them </summary>
    public sealed class Runner
    {
        public const float Air = 0.5f, Duck = 0.5f, Settle = 0.04f;
        public int Lane = 1, Score, Combo, BestCombo, Hits, Orbs, OrbsSeen, Health = 10;
        public float JumpAt = -9f, SlideAt = -9f;
        int next;

        public bool Airborne(float t) => t - JumpAt > Settle && t - JumpAt < Air;
        public bool Sliding(float t) => t - SlideAt > Settle && t - SlideAt < Duck;
        bool Busy(float t) => t - JumpAt < Air || t - SlideAt < Duck;

        public void Jump(float t)
        {
            if (!Busy(t)) JumpAt = t;
        }

        public void Slide(float t)
        {
            if (!Busy(t)) SlideAt = t;
        }

        public void Move(int dir) => Lane = Math.Max(0, Math.Min(Chart.Lanes - 1, Lane + dir));

        public int Multiplier => 1 + Math.Min(Combo / 10, 3);

        /// <summary> Judges every note the run has reached by time t </summary>
        public void Advance(Chart c, float t, List<Judgement> results)
        {
            for (; next < c.Notes.Count && c.Notes[next].Time <= t; next++)
            {
                var n = c.Notes[next];
                bool here = n.Lane == Lane;
                var j = new Judgement { Note = n };
                switch (n.Kind)
                {
                    case NoteKind.Orb:
                        OrbsSeen++;
                        if (here)
                        {
                            Orbs++;
                            Combo++;
                            Score += 100 * Multiplier;
                            j.Good = true;
                        }
                        break;
                    case NoteKind.Hurdle:
                    case NoteKind.Bar:
                        bool clear = !here || (n.Kind == NoteKind.Hurdle ? Airborne(n.Time) : Sliding(n.Time));
                        if (clear)
                        {
                            if (here)
                            {
                                Score += 50 * Multiplier;
                                j.Good = true;
                                j.Text = n.Kind == NoteKind.Hurdle ? "Over!" : "Under!";
                            }
                        }
                        else
                        {
                            Hits++;
                            Health = Math.Max(0, Health - 1);
                            Combo = 0;
                            j.Text = "Ouch";
                        }
                        break;
                }
                BestCombo = Math.Max(BestCombo, Combo);
                if (j.Good || j.Text != null) results.Add(j);
            }
        }

        public bool Done(Chart c) => next >= c.Notes.Count;
    }

    /// <summary> Plays a chart perfectly by reading ahead: lanes towards the next orb, a jump or slide just before an obstacle in its lane </summary>
    public sealed class Bot
    {
        public float Lead = 0.18f;

        public void Act(Runner r, Chart c, float t)
        {
            // An obstacle about to arrive in this lane: deal with it
            foreach (var n in c.Notes)
            {
                if (n.Time < t) continue;
                if (n.Time > t + Lead + 0.05f) break;
                if (n.Kind == NoteKind.Orb || n.Lane != r.Lane) continue;
                if (n.Time - t <= Lead)
                {
                    if (n.Kind == NoteKind.Hurdle) r.Jump(t);
                    else r.Slide(t);
                }
            }
            // Head for the next orb, unless that lane holds an obstacle arriving first
            foreach (var n in c.Notes)
            {
                if (n.Time < t || n.Kind != NoteKind.Orb) continue;
                if (n.Lane == r.Lane) break;
                int step = Math.Sign(n.Lane - r.Lane);
                int to = r.Lane + step;
                bool blocked = c.Notes.Any(o => o.Kind != NoteKind.Orb && o.Lane == to && o.Time >= t && o.Time <= t + 0.35f);
                if (!blocked) r.Move(step);
                break;
            }
        }
    }
}
