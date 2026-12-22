// Miguel Rodríguez Gallego
using System.Collections.Generic;
using System.Linq;

namespace Prototypes.BorrowedTime
{
    /// <summary> Plays many climbs taking any card that comes, and keeps how often each one was in a deck that got to the top </summary>
    public sealed class Lab
    {
        public readonly int[] With = new int[Card.All_.Count], Won = new int[Card.All_.Count];
        public int Climbs, Tops;
        public readonly int Many;
        readonly float tough;
        Climb climb;
        Player player;

        public Lab(int many, float tough)
        {
            Many = many;
            this.tough = tough;
        }

        public bool Done => Climbs >= Many;

        /// <summary> One decision; cheap enough to do as many as fit in a frame </summary>
        public void Step()
        {
            if (Done) return;
            if (climb == null)
            {
                climb = new Climb(100000 + Climbs, tough);
                player = new Player(Climbs) { AnyCard = true, Limit = 300 };
            }
            player.Step(climb);
            if (climb.Stage != Stage.Won && climb.Stage != Stage.Lost) return;
            Climbs++;
            bool top = climb.Stage == Stage.Won;
            if (top) Tops++;
            foreach (var c in Card.Pool)
            {
                if (!climb.Deck.Contains(c) && !climb.Deck.Contains(c.Better)) continue;
                With[c.Id]++;
                if (top) Won[c.Id]++;
            }
            climb = null;
        }

        public float Rate(Card c) => With[c.Id] == 0 ? 0f : (float)Won[c.Id] / With[c.Id];
        public List<Card> Ranked() => Card.Pool.Where(c => With[c.Id] > 0).OrderByDescending(Rate).ToList();
    }
}
