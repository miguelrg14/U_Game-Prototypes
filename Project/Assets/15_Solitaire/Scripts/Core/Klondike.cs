// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;

namespace Prototypes.Solitaire
{
    public enum MoveKind : byte { Draw, WasteToFoundation, WasteToTableau, TableauToFoundation, TableauToTableau, FoundationToTableau }

    /// <summary> One move, and what it changed, so it can be taken back exactly </summary>
    public struct SolitaireMove
    {
        public MoveKind Kind;
        public sbyte From, To;   // column or suit, by kind: a card sent home records its suit in To
        public sbyte Count;      // cards in a tableau run
        public bool Flipped;     // a face-down card was turned over
        public bool Recycled;    // the waste went back to the stock
        public byte Drawn;       // cards drawn from the stock

        public override string ToString() => Kind switch
        {
            MoveKind.Draw => Recycled ? "recycle" : $"draw {Drawn}",
            MoveKind.TableauToTableau => $"{Count} from {From + 1} to {To + 1}",
            MoveKind.WasteToTableau => $"waste to {To + 1}",
            MoveKind.TableauToFoundation => $"{From + 1} home",
            MoveKind.FoundationToTableau => $"back from home to {To + 1}",
            _ => "waste home",
        };
    }

    /// <summary>
    ///     The patience game with seven columns: build down in alternating colours, an empty column takes only a
    ///     king, and four home piles build up by suit from the ace. Cards are 0–51: suit = c / 13 (clubs, diamonds,
    ///     hearts, spades), rank = c % 13 + 1. Every move can be undone in place, which is what lets the solver search
    ///     hundreds of thousands of positions without copying the table
    /// </summary>
    public sealed class Klondike
    {
        public readonly List<int> Stock = new List<int>(24), Waste = new List<int>(24);
        public readonly List<int>[] Tableau = new List<int>[7];
        public readonly int[] FaceDown = new int[7];
        public readonly int[] Home = new int[4]; // the highest rank on each home pile, 0 when empty
        public int DrawCount = 1;
        public int Moves, Recycles;

        public static int Suit(int c) => c / 13;
        public static int Rank(int c) => c % 13 + 1;
        public static bool Red(int c) => Suit(c) == 1 || Suit(c) == 2;

        public Klondike()
        {
            for (int i = 0; i < 7; i++) Tableau[i] = new List<int>(20);
        }

        public static Klondike Deal(int seed, int drawCount = 1)
        {
            var deck = new int[52];
            for (int i = 0; i < 52; i++) deck[i] = i;
            var random = new Random(seed);
            for (int i = 51; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            var g = new Klondike { DrawCount = drawCount };
            int next = 0;
            for (int col = 0; col < 7; col++)
            {
                for (int k = 0; k <= col; k++) g.Tableau[col].Add(deck[next++]);
                g.FaceDown[col] = col;
            }
            // The stock's top card is the last in the list
            while (next < 52) g.Stock.Add(deck[next++]);
            return g;
        }

        public Klondike Clone()
        {
            var g = new Klondike { DrawCount = DrawCount, Moves = Moves, Recycles = Recycles };
            g.Stock.AddRange(Stock);
            g.Waste.AddRange(Waste);
            for (int i = 0; i < 7; i++)
            {
                g.Tableau[i].AddRange(Tableau[i]);
                g.FaceDown[i] = FaceDown[i];
            }
            Array.Copy(Home, g.Home, 4);
            return g;
        }

        public bool Won => Home[0] + Home[1] + Home[2] + Home[3] == 52;
        public int HomeCards => Home[0] + Home[1] + Home[2] + Home[3];
        public int HiddenCards => FaceDown[0] + FaceDown[1] + FaceDown[2] + FaceDown[3] + FaceDown[4] + FaceDown[5] + FaceDown[6];

        public bool CanGoHome(int card) => Rank(card) == Home[Suit(card)] + 1;

        public bool CanPlace(int card, int col)
        {
            var t = Tableau[col];
            if (t.Count == 0) return Rank(card) == 13;
            int top = t[t.Count - 1];
            return Red(card) != Red(top) && Rank(card) == Rank(top) - 1;
        }

        /// <summary> Every legal move. Runs may move from any face-up card down </summary>
        public List<SolitaireMove> LegalMoves()
        {
            var moves = new List<SolitaireMove>();
            if (Stock.Count > 0 || Waste.Count > 0) moves.Add(new SolitaireMove { Kind = MoveKind.Draw });
            if (Waste.Count > 0)
            {
                int w = Waste[Waste.Count - 1];
                if (CanGoHome(w)) moves.Add(new SolitaireMove { Kind = MoveKind.WasteToFoundation });
                for (int c = 0; c < 7; c++)
                    if (CanPlace(w, c)) moves.Add(new SolitaireMove { Kind = MoveKind.WasteToTableau, To = (sbyte)c });
            }
            for (int from = 0; from < 7; from++)
            {
                var t = Tableau[from];
                if (t.Count == 0) continue;
                if (CanGoHome(t[t.Count - 1])) moves.Add(new SolitaireMove { Kind = MoveKind.TableauToFoundation, From = (sbyte)from });
                for (int i = FaceDown[from]; i < t.Count; i++)
                    for (int to = 0; to < 7; to++)
                        if (to != from && CanPlace(t[i], to))
                            moves.Add(new SolitaireMove { Kind = MoveKind.TableauToTableau, From = (sbyte)from, To = (sbyte)to, Count = (sbyte)(t.Count - i) });
            }
            for (int s = 0; s < 4; s++)
            {
                if (Home[s] == 0) continue;
                int card = s * 13 + Home[s] - 1;
                for (int to = 0; to < 7; to++)
                    if (CanPlace(card, to)) moves.Add(new SolitaireMove { Kind = MoveKind.FoundationToTableau, From = (sbyte)s, To = (sbyte)to });
            }
            return moves;
        }

        /// <summary> Plays a move (taken to be legal) and returns it with what it changed filled in, for Undo </summary>
        public SolitaireMove Apply(SolitaireMove m)
        {
            m.Flipped = m.Recycled = false;
            m.Drawn = 0;
            switch (m.Kind)
            {
                case MoveKind.Draw:
                    if (Stock.Count == 0)
                    {
                        // Turn the waste over: the first card drawn comes out first again
                        for (int i = Waste.Count - 1; i >= 0; i--) Stock.Add(Waste[i]);
                        Waste.Clear();
                        m.Recycled = true;
                        Recycles++;
                    }
                    else
                    {
                        int n = Math.Min(DrawCount, Stock.Count);
                        for (int i = 0; i < n; i++)
                        {
                            Waste.Add(Stock[Stock.Count - 1]);
                            Stock.RemoveAt(Stock.Count - 1);
                        }
                        m.Drawn = (byte)n;
                    }
                    break;
                case MoveKind.WasteToFoundation:
                    m.To = (sbyte)SendHome(Pop(Waste));
                    break;
                case MoveKind.WasteToTableau:
                    Tableau[m.To].Add(Pop(Waste));
                    break;
                case MoveKind.TableauToFoundation:
                    m.To = (sbyte)SendHome(Pop(Tableau[m.From]));
                    m.Flipped = Reveal(m.From);
                    break;
                case MoveKind.TableauToTableau:
                {
                    var from = Tableau[m.From];
                    int start = from.Count - m.Count;
                    for (int i = start; i < from.Count; i++) Tableau[m.To].Add(from[i]);
                    from.RemoveRange(start, m.Count);
                    m.Flipped = Reveal(m.From);
                    break;
                }
                case MoveKind.FoundationToTableau:
                    Tableau[m.To].Add(m.From * 13 + Home[m.From] - 1);
                    Home[m.From]--;
                    break;
            }
            Moves++;
            return m;
        }

        public void Undo(SolitaireMove m)
        {
            switch (m.Kind)
            {
                case MoveKind.Draw:
                    if (m.Recycled)
                    {
                        for (int i = Stock.Count - 1; i >= 0; i--) Waste.Add(Stock[i]);
                        Stock.Clear();
                        Recycles--;
                    }
                    else
                        for (int i = 0; i < m.Drawn; i++)
                            Stock.Add(Pop(Waste));
                    break;
                case MoveKind.WasteToFoundation:
                    Waste.Add(TakeHome(m.To));
                    break;
                case MoveKind.WasteToTableau:
                    Waste.Add(Pop(Tableau[m.To]));
                    break;
                case MoveKind.TableauToFoundation:
                    if (m.Flipped) FaceDown[m.From]++;
                    Tableau[m.From].Add(TakeHome(m.To));
                    break;
                case MoveKind.TableauToTableau:
                {
                    if (m.Flipped) FaceDown[m.From]++;
                    var to = Tableau[m.To];
                    int start = to.Count - m.Count;
                    for (int i = start; i < to.Count; i++) Tableau[m.From].Add(to[i]);
                    to.RemoveRange(start, m.Count);
                    break;
                }
                case MoveKind.FoundationToTableau:
                    Pop(Tableau[m.To]);
                    Home[m.From]++;
                    break;
            }
            Moves--;
        }

        int SendHome(int card)
        {
            Home[Suit(card)]++;
            return Suit(card);
        }

        int TakeHome(int suit) => suit * 13 + --Home[suit];

        bool Reveal(int col)
        {
            if (FaceDown[col] > 0 && Tableau[col].Count == FaceDown[col])
            {
                FaceDown[col]--;
                return true;
            }
            return false;
        }

        static int Pop(List<int> list)
        {
            int c = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            return c;
        }
    }
}
