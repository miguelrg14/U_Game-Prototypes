// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Prototypes.YesSpeaker
{
    public enum Measure { Beast, Grain, People, Coin }
    public enum Land { Forest, Desert, Marsh, Snow }

    public sealed class Condition
    {
        public Measure? Measure;
        public string Word; // day, term, or the name of a flag
        public Land? Land;
        public int Than;
        public char Sign; // < > or ' '
        public bool Not;
    }

    public sealed class Answer
    {
        public string Text;
        public readonly int[] Change = new int[4];
        public readonly List<string> Set = new List<string>(), Clear = new List<string>();
        public string Next, Promise, End;
        public int PromiseDays;
        public Land? Go;
    }

    public sealed class Card
    {
        public string Id, Who, Text;
        public int Line;
        public float Weight;
        public bool Once, Called;
        public readonly List<Condition> When = new List<Condition>();
        public Answer Left, Right;
    }

    public sealed class StoryException : Exception
    {
        public readonly int Line;
        public StoryException(int line, string message) : base($"Line {line}: {message}") => Line = line;
    }

    /// <summary>
    ///     The questions and the endings, read from a text a writer can edit. Whatever is wrong in it is said with its line: a card that asks
    ///     for one that does not exist, a flag nobody raises, an answer missing
    /// </summary>
    public sealed class Deck
    {
        public readonly List<Card> Cards = new List<Card>();
        public readonly Dictionary<string, Card> ById = new Dictionary<string, Card>();
        public readonly Dictionary<string, string> Endings = new Dictionary<string, string>();
        static readonly string[] Measures = { "beast", "grain", "people", "coin" };

        public static Deck Read(string text)
        {
            var deck = new Deck();
            Card card = null;
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int at = i + 1;
                if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '@')
                {
                    if (card != null) Close(card);
                    card = Head(line.Substring(1), at);
                    if (deck.ById.ContainsKey(card.Id)) throw new StoryException(at, $"there is another card called {card.Id}");
                    deck.ById[card.Id] = card;
                    deck.Cards.Add(card);
                }
                else if (line[0] == '!')
                {
                    int space = line.IndexOf(' ', 2);
                    if (space < 0) throw new StoryException(at, "an ending needs a name and what is told");
                    deck.Endings[line.Substring(2, space - 2)] = line.Substring(space + 1);
                }
                else if (card == null) throw new StoryException(at, "this belongs to no card; cards begin with @");
                else if (line[0] == '<') card.Left = Reply(line, at);
                else if (line[0] == '>') card.Right = Reply(line, at);
                else card.Text = card.Text == null ? line : card.Text + " " + line;
            }
            if (card != null) Close(card);
            deck.Check();
            return deck;
        }

        static void Close(Card c)
        {
            if (c.Text == null) throw new StoryException(c.Line, $"{c.Id} says nothing");
            if (c.Left == null || c.Right == null) throw new StoryException(c.Line, $"{c.Id} needs two answers, one with < and one with >");
        }

        static Card Head(string text, int line)
        {
            string[] parts = text.Split('|');
            string[] names = parts[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3 || names.Length != 2) throw new StoryException(line, "a card begins like this: @name Who | when | how likely");
            var c = new Card { Id = names[0], Who = names[1], Line = line };
            if (!float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out c.Weight) || c.Weight <= 0f) throw new StoryException(line, $"'{parts[2].Trim()}' is not how likely it is");
            foreach (string raw in parts[1].Split(';'))
            {
                string w = raw.Trim();
                if (w.Length == 0 || w == "-") continue;
                if (w == "once") c.Once = true;
                else if (w == "called") c.Called = true;
                else c.When.Add(Read(w, line));
            }
            return c;
        }

        static Condition Read(string w, int line)
        {
            var c = new Condition { Sign = ' ' };
            if (w[0] == '!') { c.Not = true; w = w.Substring(1); }
            int at = w.IndexOfAny(new[] { '<', '>', '=' });
            if (at < 0) { c.Word = w; return c; }
            string name = w.Substring(0, at), value = w.Substring(at + 1);
            if (w[at] == '=')
            {
                if (name != "land" || !Enum.TryParse(value, true, out Land land)) throw new StoryException(line, $"there is no {w}");
                c.Land = land;
                return c;
            }
            c.Sign = w[at];
            if (!int.TryParse(value, out c.Than)) throw new StoryException(line, $"'{value}' is not a number");
            int m = Array.IndexOf(Measures, name);
            if (m >= 0) c.Measure = (Measure)m;
            else if (name == "day" || name == "term") c.Word = name;
            else throw new StoryException(line, $"{name} cannot be compared");
            return c;
        }

        static Answer Reply(string line, int at)
        {
            int colon = line.LastIndexOf(" : ", StringComparison.Ordinal);
            if (colon < 0) throw new StoryException(at, "an answer is: what it says : what it does");
            var a = new Answer { Text = line.Substring(1, colon - 1).Trim() };
            string[] w = line.Substring(colon + 3).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < w.Length; i++)
            {
                string Word() => ++i < w.Length ? w[i] : throw new StoryException(at, $"something is missing after {w[i - 1]}");
                switch (w[i])
                {
                    case "set": a.Set.Add(Word()); break;
                    case "clear": a.Clear.Add(Word()); break;
                    case "next": a.Next = Word(); break;
                    case "end": a.End = Word(); break;
                    case "go":
                        string to = Word();
                        if (!Enum.TryParse(to, true, out Land land)) throw new StoryException(at, $"there is no land called {to}");
                        a.Go = land;
                        break;
                    case "promise":
                        a.Promise = Word();
                        string days = Word();
                        if (!int.TryParse(days, out a.PromiseDays)) throw new StoryException(at, $"'{days}' is not a number of days");
                        break;
                    default:
                        int sign = w[i].IndexOfAny(new[] { '+', '-' }), m = sign > 0 ? Array.IndexOf(Measures, w[i].Substring(0, sign)) : -1;
                        if (m < 0 || !int.TryParse(w[i].Substring(sign), out int by)) throw new StoryException(at, $"nobody knows how to do '{w[i]}'");
                        a.Change[m] += by;
                        break;
                }
            }
            return a;
        }

        void Check()
        {
            var raised = new HashSet<string>();
            foreach (var c in Cards)
                foreach (var a in new[] { c.Left, c.Right })
                {
                    foreach (string f in a.Set) raised.Add(f);
                    foreach (string id in new[] { a.Next, a.Promise })
                        if (id != null && (!ById.TryGetValue(id, out var to) || !to.Called)) throw new StoryException(c.Line, $"{c.Id} asks for {id}, which is not a card that waits to be called");
                    if (a.End != null && !Endings.ContainsKey(a.End)) throw new StoryException(c.Line, $"{c.Id} ends in {a.End}, and nobody wrote that ending");
                }
            foreach (var c in Cards)
                foreach (var w in c.When)
                    if (w.Word != null && w.Sign == ' ' && !raised.Contains(w.Word)) throw new StoryException(c.Line, $"{c.Id} waits for {w.Word}, and nothing ever sets it");
            foreach (string m in Measures)
                foreach (string end in new[] { m + "0", m + "100" })
                    if (!Endings.ContainsKey(end)) throw new StoryException(0, $"nobody wrote the ending {end}");
        }
    }
}
