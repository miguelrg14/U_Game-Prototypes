// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Prototypes.StoryEngine
{
    public enum Op { Say, Choice, Jump, JumpIf, Set, Scene, Show, Hide, End }

    /// <summary> One line of script, turned into a command </summary>
    public sealed class Command
    {
        public Op Op;
        public int Line;               // line in the source, for error messages
        public string Speaker, Text;   // Say, Choice text
        public string Target;          // Jump, JumpIf, Choice: a label
        public Condition If;           // JumpIf, Choice: shown only when true
        public string Variable;        // Set
        public char SetOp;             // '=', '+', '-'
        public int Value;
        public string Name, Mood, Place; // Scene, Show, Hide
    }

    public sealed class Condition
    {
        public string Variable, Op;
        public int Value;

        public bool Test(IReadOnlyDictionary<string, int> vars)
        {
            int v = vars.TryGetValue(Variable, out int x) ? x : 0;
            return Op switch
            {
                ">=" => v >= Value,
                "<=" => v <= Value,
                ">" => v > Value,
                "<" => v < Value,
                "!=" => v != Value,
                _ => v == Value,
            };
        }

        public override string ToString() => $"{Variable} {Op} {Value}";
    }

    /// <summary>
    ///     A small script language of my own for branching stories, one command per line:
    ///     <c>name: text</c> says a line, a line without a name is narration, <c>? text -> label</c> offers a choice
    ///     (optionally <c>[if trust >= 2]</c>), <c>: label</c> marks a place, <c>=> label</c> jumps,
    ///     <c>@if flag >= 1 -> label</c> jumps on a condition, <c>~ trust += 1</c> changes a number,
    ///     <c>@scene</c>, <c>@show name place mood</c>, <c>@hide name</c> set the stage and <c>@end</c> ends.
    ///     Text may include <c>{variable}</c>
    /// </summary>
    public sealed class Script
    {
        public readonly List<Command> Commands = new List<Command>();
        public readonly Dictionary<string, int> Labels = new Dictionary<string, int>();
        public readonly List<string> Errors = new List<string>();

        static readonly Regex ConditionRx = new Regex(@"^\s*([A-Za-z_]\w*)\s*(>=|<=|==|!=|>|<)\s*(-?\d+)\s*$");
        static readonly Regex SetRx = new Regex(@"^~\s*([A-Za-z_]\w*)\s*(\+=|-=|=)\s*(-?\d+)\s*$");

        public static Script Parse(string source)
        {
            var s = new Script();
            var lines = source.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                s.ParseLine(line, i + 1);
            }
            // A choice set is the run of choice lines together; nothing to do here but check every jump lands
            foreach (var c in s.Commands)
                if (c.Target != null && !s.Labels.ContainsKey(c.Target))
                    s.Errors.Add($"line {c.Line}: no label '{c.Target}'");
            return s;
        }

        void ParseLine(string line, int number)
        {
            var c = new Command { Line = number };
            if (line.StartsWith(":"))
            {
                string label = line.Substring(1).Trim();
                if (Labels.ContainsKey(label)) Errors.Add($"line {number}: label '{label}' used twice");
                Labels[label] = Commands.Count;
                return;
            }
            if (line.StartsWith("=>"))
            {
                c.Op = Op.Jump;
                c.Target = line.Substring(2).Trim();
            }
            else if (line.StartsWith("?"))
            {
                c.Op = Op.Choice;
                int arrow = line.LastIndexOf("->", StringComparison.Ordinal);
                if (arrow < 0)
                {
                    Errors.Add($"line {number}: a choice needs '-> label'");
                    return;
                }
                c.Target = line.Substring(arrow + 2).Trim();
                string text = line.Substring(1, arrow - 1).Trim();
                int open = text.IndexOf("[if ", StringComparison.Ordinal);
                if (open >= 0)
                {
                    int close = text.IndexOf(']', open);
                    if (close < 0)
                    {
                        Errors.Add($"line {number}: '[if' without ']'");
                        return;
                    }
                    c.If = ParseCondition(text.Substring(open + 4, close - open - 4), number);
                    text = (text.Substring(0, open) + text.Substring(close + 1)).Trim();
                }
                c.Text = text;
            }
            else if (line.StartsWith("~"))
            {
                var m = SetRx.Match(line);
                if (!m.Success)
                {
                    Errors.Add($"line {number}: write '~ name += 1', '-=' or '='");
                    return;
                }
                c.Op = Op.Set;
                c.Variable = m.Groups[1].Value;
                c.SetOp = m.Groups[2].Value[0];
                c.Value = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            }
            else if (line.StartsWith("@"))
            {
                var parts = line.Substring(1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string word = parts.Length > 0 ? parts[0] : "";
                switch (word)
                {
                    case "end": c.Op = Op.End; break;
                    case "scene":
                        c.Op = Op.Scene;
                        c.Name = parts.Length > 1 ? parts[1] : "";
                        break;
                    case "show":
                        c.Op = Op.Show;
                        c.Name = parts.Length > 1 ? parts[1] : "";
                        c.Place = parts.Length > 2 ? parts[2] : "centre";
                        c.Mood = parts.Length > 3 ? parts[3] : "calm";
                        break;
                    case "hide":
                        c.Op = Op.Hide;
                        c.Name = parts.Length > 1 ? parts[1] : "";
                        break;
                    case "if":
                    {
                        int arrow = line.LastIndexOf("->", StringComparison.Ordinal);
                        if (arrow < 0)
                        {
                            Errors.Add($"line {number}: '@if' needs '-> label'");
                            return;
                        }
                        c.Op = Op.JumpIf;
                        c.If = ParseCondition(line.Substring(3, arrow - 3), number);
                        c.Target = line.Substring(arrow + 2).Trim();
                        break;
                    }
                    default:
                        Errors.Add($"line {number}: unknown '@{word}'");
                        return;
                }
            }
            else
            {
                c.Op = Op.Say;
                int colon = line.IndexOf(':');
                // "name: text" when the part before the colon is a single word
                int space = line.IndexOf(' ');
                if (colon > 0 && (space < 0 || space > colon))
                {
                    c.Speaker = line.Substring(0, colon).Trim();
                    c.Text = line.Substring(colon + 1).Trim();
                }
                else c.Text = line;
            }
            Commands.Add(c);
        }

        Condition ParseCondition(string text, int number)
        {
            var m = ConditionRx.Match(text);
            if (m.Success) return new Condition { Variable = m.Groups[1].Value, Op = m.Groups[2].Value, Value = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) };
            Errors.Add($"line {number}: can't read the condition '{text.Trim()}'");
            return new Condition { Variable = "_", Op = "==", Value = 0 };
        }
    }

    /// <summary> Who stands where, and with which face </summary>
    public sealed class Actor
    {
        public string Name, Place, Mood;
    }

    /// <summary> What the reader sees at a stop: a line, or a set of choices </summary>
    public sealed class Beat
    {
        public string Speaker, Text;
        public readonly List<(string text, int index)> Choices = new List<(string, int)>();
        public bool Ended;
    }

    /// <summary> Runs a script: steps to the next line or choice, keeps the numbers and the stage, saves and loads </summary>
    public sealed class StoryRunner
    {
        public readonly Script Script;
        public readonly Dictionary<string, int> Vars = new Dictionary<string, int>();
        public readonly List<Actor> Stage = new List<Actor>();
        public readonly List<(string speaker, string text)> Log = new List<(string, string)>();
        public readonly HashSet<int> Seen = new HashSet<int>(); // lines already read, for skipping
        public readonly HashSet<int> Ran = new HashSet<int>();  // every command run, for the checker
        public string Scene = "";
        public int Pc;
        public Beat Current;
        int choiceStart;
        static readonly Regex Interpolate = new Regex(@"\{([A-Za-z_]\w*)\}");

        public StoryRunner(Script script)
        {
            Script = script;
        }

        public string Fill(string text) => Interpolate.Replace(text, m => (Vars.TryGetValue(m.Groups[1].Value, out int v) ? v : 0).ToString());

        /// <summary> Runs commands until the next line to read or choice to make </summary>
        public Beat Next()
        {
            for (int guard = 0; guard < 100000; guard++)
            {
                if (Pc >= Script.Commands.Count) return Current = new Beat { Ended = true };
                var c = Script.Commands[Pc];
                Ran.Add(Pc);
                switch (c.Op)
                {
                    case Op.End:
                        return Current = new Beat { Ended = true };
                    case Op.Say:
                        Seen.Add(Pc);
                        Pc++;
                        var beat = new Beat { Speaker = c.Speaker, Text = Fill(c.Text) };
                        Log.Add((c.Speaker, beat.Text));
                        return Current = beat;
                    case Op.Choice:
                    {
                        // Gather the whole run of choices; offer the ones whose condition holds
                        choiceStart = Pc;
                        var b = new Beat();
                        int i = Pc;
                        while (i < Script.Commands.Count && Script.Commands[i].Op == Op.Choice)
                        {
                            var ch = Script.Commands[i];
                            if (ch.If == null || ch.If.Test(Vars)) b.Choices.Add((Fill(ch.Text), i - Pc));
                            i++;
                        }
                        return Current = b;
                    }
                    case Op.Jump:
                        Pc = Script.Labels[c.Target];
                        break;
                    case Op.JumpIf:
                        Pc = c.If.Test(Vars) ? Script.Labels[c.Target] : Pc + 1;
                        break;
                    case Op.Set:
                        Vars.TryGetValue(c.Variable, out int v);
                        Vars[c.Variable] = c.SetOp == '+' ? v + c.Value : c.SetOp == '-' ? v - c.Value : c.Value;
                        Pc++;
                        break;
                    case Op.Scene:
                        Scene = c.Name;
                        Stage.Clear();
                        Pc++;
                        break;
                    case Op.Show:
                    {
                        var a = Stage.Find(x => x.Name == c.Name);
                        if (a == null) Stage.Add(a = new Actor { Name = c.Name });
                        a.Place = c.Place;
                        a.Mood = c.Mood;
                        Pc++;
                        break;
                    }
                    case Op.Hide:
                        Stage.RemoveAll(x => x.Name == c.Name);
                        Pc++;
                        break;
                }
            }
            throw new InvalidOperationException("the story loops without a line to read");
        }

        /// <summary> Takes the n-th choice offered (by its position in the run of choice lines) and goes on </summary>
        public Beat Choose(int index)
        {
            if (Current == null || Current.Choices.Count == 0) throw new InvalidOperationException("there is no choice to make here");
            var c = Script.Commands[choiceStart + index];
            Log.Add((null, "→ " + Fill(c.Text)));
            Pc = Script.Labels[c.Target];
            return Next();
        }

        public bool IsSeen(int pc) => Seen.Contains(pc);

        /// <summary> Everything needed to come back to this point, as one line of text </summary>
        public string Save()
        {
            var sb = new StringBuilder();
            sb.Append(Current != null && Current.Choices.Count > 0 ? choiceStart : Math.Max(0, Pc - 1)).Append('|').Append(Scene).Append('|');
            foreach (var a in Stage) sb.Append(a.Name).Append(',').Append(a.Place).Append(',').Append(a.Mood).Append(';');
            sb.Append('|');
            foreach (var kv in Vars) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            return sb.ToString();
        }

        public void Load(string save)
        {
            var parts = save.Split('|');
            Pc = int.Parse(parts[0], CultureInfo.InvariantCulture);
            Scene = parts[1];
            Stage.Clear();
            foreach (var a in parts[2].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = a.Split(',');
                Stage.Add(new Actor { Name = f[0], Place = f[1], Mood = f[2] });
            }
            Vars.Clear();
            foreach (var kv in parts[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = kv.Split('=');
                Vars[f[0]] = int.Parse(f[1], CultureInfo.InvariantCulture);
            }
            Next();
        }
    }

    /// <summary>
    ///     Walks every path through a story, trying each choice, and reports the endings reached, the labels never
    ///     reached and any path that runs off the end of the script. Positions already explored with the same
    ///     numbers are not walked again
    /// </summary>
    public static class StoryCheck
    {
        public sealed class Report
        {
            public readonly HashSet<string> Endings = new HashSet<string>();
            public readonly List<string> Unreached = new List<string>();
            public readonly List<string> Problems = new List<string>();
            public int Paths;
        }

        public static Report Walk(Script script, string endingVariable = "ending")
        {
            var report = new Report();
            var reached = new HashSet<int>();
            var visited = new HashSet<string>();
            var first = new StoryRunner(script);
            first.Next();
            Explore(first, report, reached, visited, endingVariable);
            foreach (var kv in script.Labels)
                if (!reached.Contains(kv.Value)) report.Unreached.Add(kv.Key);
            return report;
        }

        static void Explore(StoryRunner run, Report report, HashSet<int> reached, HashSet<string> visited, string endingVariable)
        {
            while (true)
            {
                MarkReached(run, reached);
                var beat = run.Current;
                if (beat.Ended)
                {
                    report.Paths++;
                    if (run.Pc >= run.Script.Commands.Count) report.Problems.Add("a path runs off the end without @end");
                    report.Endings.Add(run.Vars.TryGetValue(endingVariable, out int e) ? e.ToString() : "?");
                    return;
                }
                if (beat.Choices.Count == 0 && beat.Text == null)
                {
                    report.Problems.Add($"no choice can be taken at line {run.Script.Commands[run.Pc].Line}");
                    return;
                }
                if (beat.Choices.Count > 0)
                {
                    string key = run.Save();
                    if (!visited.Add(key)) return;
                    foreach (var (_, index) in beat.Choices)
                    {
                        var copy = new StoryRunner(run.Script);
                        copy.Load(key);
                        copy.Choose(index);
                        Explore(copy, report, reached, visited, endingVariable);
                    }
                    return;
                }
                run.Next();
            }
        }

        static void MarkReached(StoryRunner run, HashSet<int> reached)
        {
            reached.UnionWith(run.Ran);
            reached.Add(run.Pc);
        }
    }
}
