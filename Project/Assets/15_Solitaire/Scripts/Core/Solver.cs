// Miguel Rodríguez Gallego
using System.Collections.Generic;

namespace Prototypes.Solitaire
{
    /// <summary>
    ///     Depth-first search over moves with every position seen kept in a hash set, so no position is searched
    ///     twice. Three things keep the tree small: a card that is safe to send home goes there at once as the only
    ///     move; runs move only to turn a card over, empty a column or let the card above them go home; and a king
    ///     never moves from one empty column to another. The search gives up after a set number of positions
    /// </summary>
    public sealed class SolitaireSolver
    {
        public int NodeLimit = 150000;
        public int Nodes;
        public bool HitLimit;

        readonly HashSet<ulong> seen = new HashSet<ulong>();
        readonly List<SolitaireMove> path = new List<SolitaireMove>();

        /// <summary> A winning line from this position, or null if none was found within the limit </summary>
        public List<SolitaireMove> Solve(Klondike start)
        {
            var g = start.Clone();
            seen.Clear();
            path.Clear();
            Nodes = 0;
            HitLimit = false;
            return Search(g) ? new List<SolitaireMove>(path) : null;
        }

        bool Search(Klondike g)
        {
            if (g.Won) return true;
            if (++Nodes > NodeLimit)
            {
                HitLimit = true;
                return false;
            }
            if (!seen.Add(Hash(g))) return false;
            foreach (var move in Candidates(g))
            {
                var done = g.Apply(move);
                path.Add(done);
                if (Search(g)) return true;
                path.RemoveAt(path.Count - 1);
                g.Undo(done);
                if (HitLimit) return false;
            }
            return false;
        }

        /// <summary>
        ///     A card is safe to send home when both piles of the other colour are no more than one rank behind it:
        ///     no card of the other colour could ever need it to build on
        /// </summary>
        public static bool Safe(Klondike g, int card)
        {
            int rank = Klondike.Rank(card);
            if (rank <= 2) return true;
            bool red = Klondike.Red(card);
            int a = red ? g.Home[0] : g.Home[1], b = red ? g.Home[3] : g.Home[2];
            return a >= rank - 1 && b >= rank - 1;
        }

        /// <summary> Moves worth trying, most promising first </summary>
        public static List<SolitaireMove> Candidates(Klondike g)
        {
            var moves = new List<SolitaireMove>(16);
            // A safe move home is played on its own: nothing could be better
            for (int c = 0; c < 7; c++)
            {
                var t = g.Tableau[c];
                if (t.Count > 0 && g.CanGoHome(t[t.Count - 1]) && Safe(g, t[t.Count - 1]))
                {
                    moves.Add(new SolitaireMove { Kind = MoveKind.TableauToFoundation, From = (sbyte)c });
                    return moves;
                }
            }
            if (g.Waste.Count > 0 && g.CanGoHome(g.Waste[g.Waste.Count - 1]) && Safe(g, g.Waste[g.Waste.Count - 1]))
            {
                moves.Add(new SolitaireMove { Kind = MoveKind.WasteToFoundation });
                return moves;
            }

            // Runs that turn a card over, the column with most hidden cards first
            var reveals = new List<(int hidden, SolitaireMove move)>();
            var others = new List<SolitaireMove>();
            for (int from = 0; from < 7; from++)
            {
                var t = g.Tableau[from];
                if (t.Count == 0) continue;
                int top = t[t.Count - 1];
                if (g.CanGoHome(top))
                {
                    var home = new SolitaireMove { Kind = MoveKind.TableauToFoundation, From = (sbyte)from };
                    if (t.Count - 1 == g.FaceDown[from] && g.FaceDown[from] > 0) reveals.Add((g.FaceDown[from] + 1, home));
                    else others.Add(home);
                }
                for (int i = g.FaceDown[from]; i < t.Count; i++)
                {
                    bool whole = i == g.FaceDown[from];
                    // Moving the whole face-up part turns a card over or empties the column; moving part of it is
                    // only worth it if the card left on top can then go home
                    if (!whole && !g.CanGoHome(t[i - 1])) continue;
                    if (whole && i == 0 && Klondike.Rank(t[i]) == 13) continue; // a king already at the back of a column
                    for (int to = 0; to < 7; to++)
                    {
                        if (to == from || !g.CanPlace(t[i], to)) continue;
                        var m = new SolitaireMove { Kind = MoveKind.TableauToTableau, From = (sbyte)from, To = (sbyte)to, Count = (sbyte)(t.Count - i) };
                        if (whole && g.FaceDown[from] > 0) reveals.Add((g.FaceDown[from], m));
                        else others.Add(m);
                        if (g.Tableau[to].Count == 0) break; // one empty column is as good as another
                    }
                }
            }
            reveals.Sort((a, b) => b.hidden.CompareTo(a.hidden));
            foreach (var r in reveals) moves.Add(r.move);

            if (g.Waste.Count > 0)
            {
                int w = g.Waste[g.Waste.Count - 1];
                if (g.CanGoHome(w)) moves.Add(new SolitaireMove { Kind = MoveKind.WasteToFoundation });
                for (int to = 0; to < 7; to++)
                    if (g.CanPlace(w, to))
                    {
                        moves.Add(new SolitaireMove { Kind = MoveKind.WasteToTableau, To = (sbyte)to });
                        if (g.Tableau[to].Count == 0) break;
                    }
            }
            moves.AddRange(others);
            if (g.Stock.Count > 0 || g.Waste.Count > 0) moves.Add(new SolitaireMove { Kind = MoveKind.Draw });
            // Bringing a card back from home is rarely needed: try it last
            for (int s = 0; s < 4; s++)
            {
                if (g.Home[s] < 2) continue;
                int card = s * 13 + g.Home[s] - 1;
                if (Safe(g, card)) continue;
                for (int to = 0; to < 7; to++)
                    if (g.Tableau[to].Count > 0 && g.CanPlace(card, to))
                        moves.Add(new SolitaireMove { Kind = MoveKind.FoundationToTableau, From = (sbyte)s, To = (sbyte)to });
            }
            return moves;
        }

        /// <summary> FNV-1a over everything that matters: the columns, the stock and waste in order, and the home piles </summary>
        public static ulong Hash(Klondike g)
        {
            ulong h = 14695981039346656037UL;
            void Mix(int v)
            {
                h ^= (ulong)(v + 1);
                h *= 1099511628211UL;
            }
            for (int c = 0; c < 7; c++)
            {
                Mix(100 + g.FaceDown[c]);
                foreach (int card in g.Tableau[c]) Mix(card);
            }
            Mix(200);
            foreach (int card in g.Stock) Mix(card);
            Mix(201);
            foreach (int card in g.Waste) Mix(card);
            for (int s = 0; s < 4; s++) Mix(300 + g.Home[s]);
            return h;
        }
    }
}
