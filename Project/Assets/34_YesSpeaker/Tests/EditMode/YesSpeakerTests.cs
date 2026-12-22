// Miguel Rodríguez Gallego
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Prototypes.YesSpeaker.Tests
{
    public class YesSpeakerTests
    {
        static readonly Deck Story = Deck.Read(Resources.Load<TextAsset>("YesSpeaker-Story").text);
        const string Ends = "\n! beast0 a\n! beast100 a\n! grain0 a\n! grain100 a\n! people0 a\n! people100 a\n! coin0 a\n! coin100 a";
        const string Hello = "@welcome P | called | 1\nHi\n< a : beast+1\n> b : beast-1\n@welcome_again P | called | 1\nHi\n< a : beast+1\n> b : beast-1\n";

        static StoryException Wrong(string text) => Assert.Throws<StoryException>(() => Deck.Read(text));

        [Test]
        public void MistakesInTheStory_AreSaidWithTheirLine()
        {
            Assert.AreEqual(2, Wrong("# hello\nlost words").Line);
            Assert.AreEqual(1, Wrong("@a P | - | 1\nHi\n< a : beast+1" + Ends).Line, "One answer is missing");
            Assert.AreEqual(3, Wrong("@a P | - | 1\nHi\n< a : beest+1\n> b : coin+1" + Ends).Line);
            Assert.AreEqual(1, Wrong("@a P | - | much\nHi\n< a : coin+1\n> b : coin+1" + Ends).Line);
            StringAssert.Contains("nowhere", Wrong("@a P | - | 1\nHi\n< a : next nowhere\n> b : coin+1" + Ends).Message);
            StringAssert.Contains("rain", Wrong("@a P | rain | 1\nHi\n< a : coin+1\n> b : coin+1" + Ends).Message);
        }

        [Test]
        public void AnswersChangeWhatTheySay_AndPromisesComeOnTheirDay()
        {
            var deck = Deck.Read(Hello + "@a P | - | 1\nHi\n< a : coin+10 set f promise b 3\n> b : coin+10 set f promise b 3\n@c Q | - | 1\nHi\n< a : beast+0\n> b : beast+0\n@b P | called | 1\nIt is time\n< a : coin+0 clear f\n> b : coin+0 clear f" + Ends);
            var city = new City(deck, 1);
            city.Say(false);
            while (city.Card.Id != "a") city.Say(false);
            float coin = city[Measure.Coin], weight = city.Weight;
            int day = city.Total;
            city.Say(false);
            Assert.AreEqual(coin + 10f * weight, city[Measure.Coin], 2.1f, "What was said, and at most what the land does");
            Assert.IsTrue(city.Flags.Contains("f"));
            while (city.Card.Id != "b") { Assert.Less(city.Total, day + 4); city.Say(true); }
            Assert.GreaterOrEqual(city.Total, day + 3);
            city.Say(true);
            Assert.IsFalse(city.Flags.Contains("f"));
        }

        [Test]
        public void TheCityRemembers_WhenTheSpeakerIsGone()
        {
            var city = new City(Story, 4);
            var r = new System.Random(1);
            while (city.Ending == null) city.Say(Minds.Choose(city, Mind.Coin, r));
            var flags = city.Flags.ToArray();
            int promises = city.Promises.Count, total = city.Total;
            city.Begin();
            CollectionAssert.AreEquivalent(flags, city.Flags);
            Assert.AreEqual(promises, city.Promises.Count);
            Assert.AreEqual(total, city.Total);
            Assert.AreEqual(1, city.Day);
            Assert.IsNull(city.Ending);
            Assert.AreEqual("welcome_again", city.Card.Id);
        }

        [Test]
        public void TheSameSeedAndAnswers_AreTheSameCity()
        {
            string Live()
            {
                var city = new City(Story, 9);
                var r = new System.Random(2);
                string all = "";
                for (int i = 0; i < 200; i++)
                {
                    if (city.Ending != null) city.Begin();
                    all += city.Card.Id + " ";
                    city.Say(r.Next(2) == 0);
                }
                return all;
            }
            Assert.AreEqual(Live(), Live());
        }

        [Test]
        public void NothingIsAskedTwiceInAWeek_NorTwiceIfOnce()
        {
            var city = new City(Story, 3);
            var r = new System.Random(3);
            var last = new Dictionary<string, int>();
            for (int i = 0; i < 1500; i++)
            {
                if (city.Ending != null) city.Begin();
                var c = city.Card;
                if (!c.Called)
                {
                    if (last.TryGetValue(c.Id, out int day))
                    {
                        Assert.IsFalse(c.Once, c.Id);
                        Assert.Greater(city.Total - day, 7, c.Id);
                    }
                    last[c.Id] = city.Total;
                }
                city.Say(Minds.Choose(city, Mind.Curious, r));
            }
        }

        [Test]
        public void EveryQuestionIsHeard_AndThinkingLastsLonger()
        {
            var heard = new HashSet<string>();
            var ends = new HashSet<string>();
            var mean = new Dictionary<Mind, float>();
            foreach (Mind mind in Enum.GetValues(typeof(Mind)))
            {
                var census = new Census(Story, mind, 160);
                while (!census.Done) census.Step();
                heard.UnionWith(census.Shown.Keys);
                ends.UnionWith(census.Endings.Keys);
                mean[mind] = census.Mean;
                TestContext.WriteLine($"{mind}: {census.Mean:0.0} days");
            }
            CollectionAssert.IsEmpty(Story.Cards.Select(c => c.Id).Except(heard));
            foreach (string e in new[] { "met", "valley", "sea" }) CollectionAssert.Contains(ends, e);
            Assert.Greater(mean[Mind.Careful], 2.5f * mean[Mind.Coin]);
            Assert.Less(mean[Mind.Pleaser], mean[Mind.Coin], "Saying yes to everyone is the worst plan");
        }
    }
}
