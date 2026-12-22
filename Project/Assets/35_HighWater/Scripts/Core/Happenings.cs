// Miguel Rodríguez Gallego
namespace Prototypes.HighWater
{
    public sealed class Choice
    {
        public string Text, Good, Bad, GoodText, BadText;
        public Thing? Needs;
        public float Chance = 1f;
    }

    public sealed class Happening
    {
        public string Text;
        public int From; // the first day it can happen
        public Thing? If; // only when this is in the attic
        public Choice[] Choices;
    }

    /// <summary>
    ///     What can happen on a day. What it does is written in few words: food+2, water-3, spirit-2 (everybody), hurt, sick, heal,
    ///     hill+2 (nearer dry land), clue (of the radio), gain Rope, lose Axe, rescue
    /// </summary>
    public static class Happenings
    {
        static Choice C(string text, string good, string goodText) => new Choice { Text = text, Good = good, GoodText = goodText };
        static Choice C(string text, Thing needs, string good, string goodText) => new Choice { Text = text, Needs = needs, Good = good, GoodText = goodText };
        static Choice C(string text, float chance, string good, string goodText, string bad, string badText, Thing? needs = null) =>
            new Choice { Text = text, Needs = needs, Chance = chance, Good = good, GoodText = goodText, Bad = bad, BadText = badText };
        static Happening H(string text, int from, params Choice[] choices) => new Happening { Text = text, From = from, Choices = choices };
        static Happening H(string text, int from, Thing has, params Choice[] choices) => new Happening { Text = text, From = from, If = has, Choices = choices };

        public static readonly Happening Engine = H("An engine, high above the cloud. It is coming this way.", 12,
            C("Fire a flare", 0.8f, "rescue", "A red star over the water. The engine turned.", "lose Flares", "The cloud ate the flare. The engine went away.", Thing.Flares),
            C("Signal with the lamp", 0.3f, "rescue", "Three short, three long. Somebody up there could read.", "spirit-1", "Nobody looks for a lamp by day.", Thing.Lamp),
            C("Shout", 0.08f, "rescue", "They had the window open. They had the window open!", "spirit-2", "We shouted until it was quiet again."));

        public static readonly Happening[] All =
        {
            H("A cow is standing on the roof. It got there by itself, it seems, and it wants to come in.", 2,
                C("Let it in", 0.6f, "food+6", "Milk for days. Then a boat of farmers took it home.", "food-2 spirit+1", "It ate the sofa and two days of food. It was good company."),
                C("Push it off gently", "spirit-1", "It swam away, looking back.")),
            H("Something heavy is knocking on the wall, from outside, at the height of the water.", 1,
                C("Hook it with the rope", Thing.Rope, "food+4 water+2", "A freezer, floating on its back like an otter. Full."),
                C("Reach out for it", 0.45f, "food+3", "A crate of tins!", "hurt", "A tree. It took some skin with it."),
                C("Let it knock", "", "It got tired in the end.")),
            H("The roof leaks right over the beds.", 2,
                C("Nail it shut", Thing.Tools, "", "Dry again. We only lost one nail and one temper."),
                C("Put the pots under it", 0.5f, "water+3", "It rained in tune all night, and we kept the water.", "sick", "The pots filled, and so did somebody's boots."),
                C("Sleep on the other side", "spirit-1", "Four people in one corner is three too many.")),
            H("Two men in a bath are asking for food. The bath is not very steady.", 4,
                C("Share some", 0.65f, "food-2 hill+3", "They knew the currents, and told us where the hills are.", "food-2", "They ate, thanked us and paddled off with a spoon each."),
                C("Trade for the guitar", Thing.Guitar, "lose Guitar water+6 food+4", "They played it until they were out of sight. Badly."),
                C("Shake your head", "spirit-1", "They said that they understood. That was the worst part.")),
            H("There are rats in the supplies.", 5,
                C("Chase them with the lamp", Thing.Lamp, "food-1", "They went back to where they came from. We did not ask."),
                C("Wait for them with a shoe", 0.5f, "food-1", "Shoe: 3, rats: 0.", "food-3 sick", "Shoe: 0, rats: 3. And one of them bit.")),
            H("The house has run aground on something. It leans, and everything rolls.", 6,
                C("Cut us loose", Thing.Axe, "hill+2", "It was the branch of a poplar. We are off again."),
                C("All of us to the other side!", 0.5f, "hill+1", "It worked, and we ended up in a heap.", "water-3 hurt", "It worked too well. There went the jars, and a knee."),
                C("Wait for the water to rise", "spirit-1", "It took all day. We ate at an angle.")),
            H("A cold wind is coming in through the boards.", 3,
                C("Everybody under the blankets", Thing.Blanket, "spirit+1", "Warm. We told the one about the bishop again."),
                C("Burn the book", Thing.Book, "lose Book spirit-1", "It burned well. Nobody had finished it."),
                C("Walk up and down", 0.45f, "", "Four hundred turns of the attic. Nobody got ill.", "sick", "Somebody has a cough this morning.")),
            H("Nana's birthday, or near enough. Nobody is sure what day it is.", 7, Thing.Nana,
                C("Play the guitar", Thing.Guitar, "spirit+3", "She danced. We did not know that she danced."),
                C("Open the good tin", "food-1 spirit+2", "Peaches. We had been hiding them from each other."),
                C("Say nothing", "spirit-1", "She knew. Of course she knew.")),
            H("Pip says that there is a light under the water.", 6, Thing.Pip,
                C("Go down with the lamp", 0.7f, "gain Flares", "A police boat, upside down, with its lights still on. And a box of flares.", "hurt", "It was the oven. It is a long way down to the oven.", Thing.Lamp),
                C("Fish for it with the rod", Thing.Rod, "food+3", "Not a light. A carp, and it was enormous."),
                C("Tell a story about it", "spirit+1", "It is a very small moon that fell in. That settled it.")),
            H("The radio is full of water and makes the noise of a goose.", 5, Thing.Radio,
                C("Take it apart", Thing.Tools, "clue", "We had two screws left over, and it has never sounded better."),
                C("Dry it by the stove", 0.5f, "", "It coughed, and then it spoke.", "lose Radio", "Smoke. Then not even the goose.")),
            H("A dog is swimming in circles round the house.", 3,
                C("Pull it in", "food-1 spirit+2", "It shook itself on everybody. It sleeps on Otto's side."),
                C("Throw it a plank", "", "It climbed on, and sailed away like an admiral.")),
            H("The barometer fell off the wall. Before that, it had been falling too.", 5,
                C("Tie everything down", Thing.Rope, "", "It blew all night, and nothing moved."),
                C("Hold on to each other", 0.4f, "spirit+1", "The house turned like a top. We are still here.", "water-3 food-2", "The hatch blew open. Some of it went out to sea.")),
            H("The church tower is going by, with its door open.", 8,
                C("Row to it", Thing.Oars, "food+4 gain Medicine", "The priest had left a cupboard, and a note: help yourselves."),
                C("Swim to it", 0.45f, "food+4", "Candles, tins, and a very good hat.", "hurt sick", "The door closed. It took an hour to open it again."),
                C("Count the bells", "", "Two. There used to be three.")),
            H("Otto and Nana are not speaking to each other. It is about the window.", 4, Thing.Otto,
                C("Read aloud to them", Thing.Book, "spirit+2", "They both wanted to know who did it. They both guessed wrong."),
                C("Take a side", 0.5f, "spirit+1", "The right side, as it turned out.", "spirit-2", "The wrong side, as it turned out.")),
            H("There is a paper boat on the water with a drawing of a hill, and an arrow.", 7,
                C("Look for it on the map", Thing.Map, "hill+4", "It is the hill with the radio mast. We know this hill."),
                C("Follow the arrow", 0.5f, "hill+2", "It was the right way up, for once.", "spirit-1", "The boat had turned round, of course.")),
        };
    }
}
