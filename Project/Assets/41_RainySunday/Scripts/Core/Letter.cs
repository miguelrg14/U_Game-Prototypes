// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Prototypes.RainySunday
{
    /// <summary> A line of the letter and the things in the log it speaks of </summary>
    public struct Note { public string Text; public int[] From; public int Child; }

    /// <summary> What the three of them write to their parents. Every number in it is counted from the log </summary>
    public static class Letter
    {
        // {0} is the number of each kind of thing, {1} the task
        static readonly string[][] Broke = {
            new[] { "I waited. {0} seconds. That is NOT a minute.", "You said a minute. I counted {0}. LIAR minute.", "{0} seconds for {1}. I am STILL cross." },
            new[] { "We were told a minute and waited {0} seconds for {1}.", "I timed it: {0} seconds for {1}. A minute has 60.", "Waiting for {1}: {0} seconds. Please explain minutes to them." },
            new[] { "Their minute lasts {0} seconds. I have noted it.", "I was promised {1}. {0} seconds later I stopped believing in minutes.", "{0} seconds. So much for 'in a minute'." } };
        static readonly string[][] Trouble = {
            new[] { "I opened the window to catch rain. After that candles went out: {0}. It was the WINDOW.", "I got SOME rain! Candles that went out after: {0}. Not me.", "The window wanted to be open. I HELPED. Candles out afterwards: {0}." },
            new[] { "I drew a horse on the hall wall. It has {0} legs, which is correct.", "The hall wall has a horse now. {0} legs, 1 tail.", "Nobody was busy with me, so the wall got a horse with {0} legs." },
            new[] { "I ran a bath. A deep one. You will see.", "The bathroom is a lake. I consider this a comment on the service.", "I took up water engineering. The floor was part of the experiment." } };
        static readonly string[][] Scared = {
            new[] { "It was DARK. I cried {0} time.", "The dark came. I was not scared. I was VERY scared.", "Dark is BAD. Crying: {0}." },
            new[] { "The lights went and I cried, {0} time.", "I was scared in the dark. Times: {0}.", "It was dark for too long. I cried {0} time, precisely." },
            new[] { "I was not crying in the dark. It happened {0} time.", "Fine, the dark got to me. {0} time. Do not mention it.", "There was a power cut and, {0} time, a small collapse of mine." } };
        static readonly string[][] Fell = {
            new[] { "The tower went CRASH. {0} times. Best part.", "Mr Penguin FLEW. Crashes: {0}.", "BOOM went the pan. Times: {0}." },
            new[] { "The lookout fell. Falls so far: {0}.", "Mr Penguin fell. I counted: {0}.", "Our tower came down, number of times: {0}." },
            new[] { "The structural failures numbered {0}. The penguin is unhurt.", "Gravity won {0} time. The penguin has complaints.", "The tower fell ({0}). I had warned them about the shoe box." } };
        static readonly string[][] Finished = {
            new[] { "We did {1}! It was {0} out of 100 GOOD.", "{1}! I did it! {0} points of 100, BIG.", "We made {1}. {0} out of 100. I want it AGAIN." },
            new[] { "We finished {1}. I give it {0} out of 100.", "{1}: done, and I marked it {0} out of 100.", "For {1} the result was {0} out of 100. I checked twice." },
            new[] { "We got through {1}. {0} out of 100, I have seen worse.", "{1} was completed. Call it {0} out of 100.", "I allowed them {1}. Quality: {0} out of 100. Acceptable." } };
        // A second or third game finished, said shorter
        static readonly string[][] More = {
            new[] { "AND {1}: {0}!", "Also {1}! {0}!" },
            new[] { "Then {1}: {0} points.", "After that {1}, {0} points." },
            new[] { "Also {1}, for the record: {0}.", "And {1}, if you must know: {0}." } };
        static readonly string[][] Left = {
            new[] { "They WENT AWAY in the middle of {1}.", "We were doing {1} and then NOBODY.", "{1} is half done. I kept it for you. It is SAD." },
            new[] { "We stopped half way through {1}. That is 1 half too few.", "They left during {1}. I waited at the exact spot.", "{1} was abandoned in the middle. I did not move." },
            new[] { "They walked out on {1}. I pretended to prefer it.", "{1} was left unfinished, like most things today.", "Half of {1} happened. I will not say which half was better." } };
        static readonly string[][] Found = {
            new[] { "I was HIDDEN. They looked {0} times!", "Hide and seek! Looks: {0}. I am the BEST hider.", "They looked {0} times and I only giggled A BIT." },
            new[] { "Hide and seek: found after {0} looks and {2} seconds.", "I was found in {2} seconds, looks: {0}.", "They needed {0} looks to find me. I counted {2} seconds." },
            new[] { "They found me in {0} looks. I was getting bored.", "Hide and seek lasted {2} seconds. Looks: {0}. I read most of that time.", "Found after {0} looks. I was not trying very hard." } };
        static readonly string[][] Kept = {
            new[] { "They said a minute and it WAS a minute!", "A promise came TRUE.", "I asked, they promised, and then we DID it." },
            new[] { "A promise was made and kept, 1 of them at least mine.", "They said later, and later happened.", "I was promised {1} and got {1}. Correct." },
            new[] { "Against expectations, they kept their word about {1}.", "A minute was promised and, oddly, delivered.", "They remembered {1}. I had not prepared for that." } };

        static string Name(Task t, int i) => t == Task.Window ? "the drawing" : t == Task.Glasses ? "the glasses" : t == Task.Tower ? "the tower" : t == Task.Lights ? "the candles" : "hide and seek";
        public static string Clock(float minutes) { int m = (int)minutes; return (m / 60).ToString(CultureInfo.InvariantCulture) + ":" + (m % 60).ToString("00", CultureInfo.InvariantCulture); }
        static string N(float v) => Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);

        static float Weight(Event ev) => ev.What == What.Broke ? 1f : ev.What == What.TroubleDone || ev.What == What.Scared ? 0.9f : ev.What == What.Fell ? 0.3f + 0.2f * ev.Count
            : ev.What == What.Finished ? ev.Value : ev.What == What.Left ? 0.7f : ev.What == What.Found ? 0.6f : ev.What == What.Kept ? 0.5f : -1f;

        public static List<Note> Write(Evening e)
        {
            var log = e.Log; var lines = new List<Note>(); var random = new System.Random(e.Seed * 131 + 7);
            var report = e.Judge();
            List<int> All(Func<Event, bool> what) { var l = new List<int>(); for (int i = 0; i < log.Count; i++) if (what(log[i])) l.Add(i); return l; }
            void Add(string text, int child, params int[] from) => lines.Add(new Note { Text = text, From = from, Child = child });
            string One(params string[] s) => s[random.Next(s.Length)];
            int end = log.Count - 1;

            var cut = All(v => v.What == What.Cut);
            if (cut.Count > 0)
            {
                string at = Clock(16f * 60f + log[cut[0]].Time / Rules.Evening * 120f);
                Add("Dear Mum and Dad. " + One("It rained all the time, and at " + at + " the lights went out.", "Rain, rain, and at " + at + " no electricity.", "It poured. The power left us at " + at + "."), -1, cut[0]);
            }
            else Add("Dear Mum and Dad. It rained all afternoon.", -1, end);

            var used = new List<Task>();
            for (int c = 0; c < 3; c++)
            {
                var mine = All(v => v.Child == c && Weight(v) >= 0f);
                if (mine.Count == 0) { Add(c == 0 ? "I played by myself." : c == 1 ? "I have nothing to report." : "I read. Nobody noticed.", c, end); continue; }
                mine.Sort((a, b) => Weight(log[b]) != Weight(log[a]) ? Weight(log[b]).CompareTo(Weight(log[a])) : a.CompareTo(b));
                int first = mine[0];
                if (used.Contains(log[first].Task))
                    foreach (int i in mine) if (!used.Contains(log[i].Task) && Weight(log[i]) >= Weight(log[mine[0]]) - 0.2f) { first = i; break; }
                used.Add(log[first].Task);

                // The one thing that mattered most, then what else there was: another kind of thing, or another game
                var picks = new List<int> { first };
                var rest = new List<int>(mine.Where(i => log[i].What != What.Finished)); rest.AddRange(mine.Where(i => log[i].What == What.Finished));
                foreach (int i in rest)
                    if (picks.Count < 3 && !picks.Exists(j => log[j].What == log[i].What && (log[i].What != What.Finished || log[j].Task == log[i].Task))) picks.Add(i);
                picks.Sort(1, picks.Count - 1, null);   // those in the order they happened

                var texts = new List<string>(); var from = new List<int>();
                foreach (int pick in picks) texts.Add(Tell(pick, c, from));
                Add(string.Join(" ", texts), c, from.ToArray());
            }

            // A sentence about one event, and the events its numbers are counted from
            string Tell(int pick, int c, List<int> from)
            {
                var ev = log[pick]; from.Add(pick);
                string number = "", seconds = ""; string[][] bank;
                switch (ev.What)
                {
                    case What.Broke:
                        bank = Broke; number = N(ev.Value);
                        for (int i = pick - 1; i >= 0; i--) if (log[i].What == What.Asked && log[i].Child == c) { from.Add(i); number = N(ev.Time - log[i].Time); break; }
                        break;
                    case What.TroubleDone:
                        bank = Trouble; number = "4";
                        if (c == 0) { var blown = All(v => v.What == What.Blown && v.Time >= ev.Time); from.AddRange(blown); number = N(blown.Count); }
                        break;
                    case What.Scared: bank = Scared; var scared = All(v => v.What == What.Scared && v.Child == c); from.AddRange(scared.Where(i => i != pick)); number = N(scared.Count); break;
                    case What.Fell: bank = Fell; number = N(ev.Count); break;
                    case What.Finished: bank = from.Exists(j => j != pick && log[j].What == What.Finished) ? More : Finished; number = N(ev.Value * 100f); break;
                    case What.Left: bank = Left; break;
                    case What.Found: bank = Found; number = N(ev.Count); seconds = N(ev.Value); break;
                    default: bank = Kept; break;
                }
                string text = string.Format(CultureInfo.InvariantCulture, bank[c][random.Next(bank[c].Length)], number, Name(ev.Task, c), seconds);
                if (number == "1") text = text.Replace("1 times", "1 time").Replace("1 looks", "1 look");
                else if (number != "") text = text.Replace(number + " time.", number + " times.").Replace(number + " time,", number + " times,");
                return char.ToUpperInvariant(text[0]) + text.Substring(1);
            }

            // How the house is left
            var wrong = new List<string>(); var why = new List<int>();
            void Wrong(string text, Func<Event, bool> cause) { wrong.Add(text); var l = All(cause); why.Add(l.Count > 0 ? l[l.Count - 1] : end); }
            bool open = false; foreach (var o in e.Flat.Openings) if (o.Window && o.Open) open = true;
            if (open) Wrong("a window is still open", v => v.What == What.Gust || v.What == What.TroubleDone && v.Child == 0);
            if (e.Wall > 0f) Wrong("the hall wall has a horse", v => v.What == What.TroubleDone && v.Child == 1);
            if (e.Flood > 0.1f) Wrong("there is water on the bathroom floor", v => v.What == What.TroubleDone && v.Child == 2);
            if (wrong.Count == 0) Add(One("The house is dry, shut and clean.", "You will find the house as you left it.", "Nothing in the house needs explaining."), -1, end);
            else Add(One("About the house: ", "Before you look: ", "You should know that ") + string.Join(" and ", wrong) + ".", -1, why.ToArray());

            var promises = All(v => v.What == What.Kept || v.What == What.Broke);
            if (promises.Count > 0)
            {
                int kept = 0; foreach (int i in promises) if (log[i].What == What.Kept) kept++;
                Add(One("Promises kept: ", "Promises that came true: ", "We counted the promises kept: ") + N(kept) + " of " + N(promises.Count) + ".", -1, promises.ToArray());
            }
            string[][] closing = {
                new[] { "Please do not leave us with them again.", "Come home early next time." },
                new[] { "It was a long afternoon.", "They tried. We saw them try." },
                new[] { "It was all right, for a Sunday.", "Nobody is very upset." },
                new[] { "We had a good time.", "They can come again." },
                new[] { "It was a really good Sunday.", "Can they come next week?" },
                new[] { "Best rain we ever had.", "Please be late next Sunday too." } };
            Add(closing[report.Stars][random.Next(2)], -1, end);
            return lines;
        }
    }
}
