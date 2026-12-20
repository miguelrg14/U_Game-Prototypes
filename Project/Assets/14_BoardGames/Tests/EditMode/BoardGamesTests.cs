// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;

namespace Prototypes.BoardGames.Tests
{
    public class BoardGamesTests
    {
        static int Sq(string s) => (s[1] - '1') * 8 + s[0] - 'a';

        static ChessMove Move(Chess c, string uci) => c.LegalMoves().First(m => m.ToString() == uci);

        // Leaf counts of well-known test positions, the usual way to check a move generator against every rule
        [TestCase(Chess.Start, 1, 20)]
        [TestCase(Chess.Start, 2, 400)]
        [TestCase(Chess.Start, 3, 8902)]
        [TestCase("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 1, 48)]
        [TestCase("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2, 2039)]
        [TestCase("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 3, 2812)]
        [TestCase("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 2, 264)]
        public void PerftMatchesTheKnownCounts(string fen, int depth, long expected)
        {
            Assert.AreEqual(expected, Chess.FromFen(fen).Perft(depth));
        }

        [Test]
        public void FenGoesBothWays()
        {
            const string fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
            Assert.AreEqual(fen, Chess.FromFen(fen).ToFen());
        }

        [Test]
        public void TheQuickestMateIsMate()
        {
            var c = Chess.FromFen(Chess.Start);
            foreach (var uci in new[] { "f2f3", "e7e5", "g2g4", "d8h4" }) c = c.Play(Move(c, uci));
            Assert.AreEqual(ChessStatus.Checkmate, c.Status());
            Assert.AreEqual(1, c.Side, "white is the side mated");
        }

        [Test]
        public void StalemateIsADraw()
        {
            var c = Chess.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
            Assert.AreEqual(ChessStatus.Stalemate, c.Status());
        }

        [Test]
        public void CastlingNeedsASafePath()
        {
            var free = Chess.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            Assert.IsTrue(free.LegalMoves().Any(m => m.ToString() == "e1g1"));
            Assert.IsTrue(free.LegalMoves().Any(m => m.ToString() == "e1c1"));
            // A black rook on f8 watches f1: the king may not pass through it
            var watched = Chess.FromFen("r3kr2/8/8/8/8/8/8/R3K2R w KQq - 0 1");
            Assert.IsFalse(watched.LegalMoves().Any(m => m.ToString() == "e1g1"));
            Assert.IsTrue(watched.LegalMoves().Any(m => m.ToString() == "e1c1"));
            var after = free.Play(Move(free, "e1g1"));
            Assert.AreEqual(Chess.Rook, after.Squares[Sq("f1")]);
            Assert.AreEqual(0, after.Squares[Sq("h1")]);
            Assert.AreEqual(12, after.Castling, "white lost both rights");
        }

        [Test]
        public void EnPassantTakesThePawnThatPassed()
        {
            var c = Chess.FromFen("4k3/3p4/8/4P3/8/8/8/4K3 b - - 0 1");
            c = c.Play(Move(c, "d7d5"));
            Assert.AreEqual(Sq("d6"), c.EnPassant);
            c = c.Play(Move(c, "e5d6"));
            Assert.AreEqual(0, c.Squares[Sq("d5")]);
            Assert.AreEqual(Chess.Pawn, c.Squares[Sq("d6")]);
        }

        [Test]
        public void APawnOnTheLastRowBecomesAnyPiece()
        {
            var c = Chess.FromFen("8/4P3/8/8/8/8/k7/4K3 w - - 0 1");
            var promotions = c.LegalMoves().Where(m => m.From == Sq("e7")).ToList();
            Assert.AreEqual(4, promotions.Count);
            Assert.AreEqual(Chess.Queen, c.Play(Move(c, "e7e8q")).Squares[Sq("e8")]);
        }

        [Test]
        public void ThePieceInFrontOfTheKingIsPinned()
        {
            var c = Chess.FromFen("4r1k1/8/8/8/8/8/4B3/4K3 w - - 0 1");
            Assert.IsFalse(c.LegalMoves().Any(m => m.From == Sq("e2")));
        }

        [Test]
        public void BareKingsAndTheFiftyMoveRuleAreDraws()
        {
            Assert.AreEqual(ChessStatus.Material, Chess.FromFen("8/8/4k3/8/8/2N5/4K3/8 w - - 0 1").Status());
            Assert.AreEqual(ChessStatus.FiftyMoves, Chess.FromFen("8/8/4k3/8/8/2R5/4K3/8 w - - 100 80").Status());
        }

        [Test]
        public void TheAiFindsMateInOneAndTakesAFreeQueen()
        {
            var ai = new ChessAi { Depth = 2 };
            var mate = Chess.FromFen("6k1/5ppp/8/8/8/8/8/R5K1 w - - 0 1");
            Assert.AreEqual("a1a8", ai.Best(mate, out int score).ToString());
            Assert.Greater(score, ChessAi.Mate - 10);
            var free = Chess.FromFen("4k3/8/8/3q4/8/8/8/3RK3 w - - 0 1");
            Assert.AreEqual("d1d5", ai.Best(free, out _).ToString());
        }

        [Test]
        public void TheAiDoesNotTakeAPoisonedPawn()
        {
            // Rxd5 wins a pawn and loses the rook to the pawn on e6: the quiescence search sees it
            var c = Chess.FromFen("4k3/8/4p3/3p4/8/8/8/3RK3 w - - 0 1");
            var ai = new ChessAi { Depth = 1 };
            Assert.AreNotEqual("d1d5", ai.Best(c, out _).ToString());
        }

        [Test]
        public void CheckersOpensWithSevenMoves()
        {
            Assert.AreEqual(7, Checkers.Start().LegalMoves().Count);
        }

        [Test]
        public void ACaptureIsForcedAndGoesOnAsFarAsItCan()
        {
            var c = new Checkers();
            c.Squares[Sq("a1")] = 1;
            c.Squares[Sq("h2")] = 1;
            c.Squares[Sq("b2")] = -1;
            c.Squares[Sq("d4")] = -1;
            var moves = c.LegalMoves();
            Assert.AreEqual(1, moves.Count, "the double jump is the only move");
            Assert.AreEqual(2, moves[0].Captured.Count);
            Assert.AreEqual(Sq("e5"), moves[0].To);
        }

        [Test]
        public void AManOnTheFarRowIsCrownedAndStops()
        {
            var c = new Checkers();
            // Jumping e7 lands on f8 and crowns; a king could go on over g7, but crowning ends the move
            c.Squares[Sq("d6")] = 1;
            c.Squares[Sq("e7")] = -1;
            c.Squares[Sq("g7")] = -1;
            var m = c.LegalMoves().Single();
            Assert.AreEqual(Sq("f8"), m.To);
            Assert.AreEqual(1, m.Captured.Count);
            var after = c.Play(m);
            Assert.AreEqual(2, after.Squares[Sq("f8")]);
            Assert.AreEqual(-1, after.Squares[Sq("g7")]);
        }

        [Test]
        public void ASideWithNoMovesLoses()
        {
            var c = new Checkers { Side = -1 };
            c.Squares[Sq("a1")] = 1;
            Assert.AreEqual(1, c.Result());
        }

        [Test]
        public void TheCheckersAiBeatsRandomMoves()
        {
            var random = new System.Random(4);
            var ai = new CheckersAi { Depth = 4 };
            int wins = 0;
            for (int game = 0; game < 3; game++)
            {
                var c = Checkers.Start();
                for (int ply = 0; ply < 300 && c.Result() == null; ply++)
                {
                    var moves = c.LegalMoves();
                    c = c.Play(c.Side > 0 ? ai.Best(c, out _) : moves[random.Next(moves.Count)]);
                }
                if (c.Result() == 1) wins++;
            }
            Assert.AreEqual(3, wins);
        }

        [Test]
        public void TheChessAiBeatsRandomMoves()
        {
            var random = new System.Random(2);
            var ai = new ChessAi { Depth = 2 };
            var c = Chess.FromFen(Chess.Start);
            for (int ply = 0; ply < 200 && c.Status() == ChessStatus.Playing; ply++)
            {
                var moves = c.LegalMoves();
                c = c.Play(c.Side > 0 ? ai.Best(c, out _).Value : moves[random.Next(moves.Count)]);
            }
            Assert.AreEqual(ChessStatus.Checkmate, c.Status());
            Assert.AreEqual(-1, c.Side, "black is the side mated");
        }
    }
}
