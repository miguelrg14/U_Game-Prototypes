// Miguel Rodríguez Gallego
using System.Linq;
using NUnit.Framework;

namespace Prototypes.StoryEngine.Tests
{
    public class StoryEngineTests
    {
        static StoryRunner Run(string source)
        {
            var s = Script.Parse(source);
            Assert.IsEmpty(s.Errors, string.Join("\n", s.Errors));
            return new StoryRunner(s);
        }

        [Test]
        public void LinesHaveSpeakersOrAreNarration()
        {
            var r = Run("ana: Hello there.\nThe note read: come home.\n@end");
            var a = r.Next();
            Assert.AreEqual("ana", a.Speaker);
            Assert.AreEqual("Hello there.", a.Text);
            var b = r.Next();
            Assert.IsNull(b.Speaker, "a colon after a space is part of the narration");
            Assert.AreEqual("The note read: come home.", b.Text);
            Assert.IsTrue(r.Next().Ended);
        }

        [Test]
        public void ChoicesJumpToTheirLabel()
        {
            var r = Run("? Left -> l\n? Right -> r\n: l\nWent left.\n@end\n: r\nWent right.\n@end");
            var beat = r.Next();
            CollectionAssert.AreEqual(new[] { "Left", "Right" }, beat.Choices.Select(c => c.text));
            Assert.AreEqual("Went right.", r.Choose(1).Text);
        }

        [Test]
        public void ConditionsHideChoicesAndSteerJumps()
        {
            const string src = "~ gold += 3\n~ gold -= 1\n? Buy [if gold >= 3] -> buy\n? Leave -> leave\n: buy\n@end\n: leave\n@if gold == 2 -> two\nNot two.\n@end\n: two\nGold is {gold}.\n@end";
            var r = Run(src);
            var beat = r.Next();
            Assert.AreEqual(1, beat.Choices.Count, "two gold is not enough to buy");
            Assert.AreEqual("Leave", beat.Choices[0].text);
            Assert.AreEqual("Gold is 2.", r.Choose(beat.Choices[0].index).Text);
        }

        [Test]
        public void TheStageFollowsShowHideAndScene()
        {
            var r = Run("@scene dock\n@show ana left happy\n@show ben right\nHi.\n@hide ana\nBye.\n@scene sea\nWaves.\n@end");
            r.Next();
            Assert.AreEqual("dock", r.Scene);
            Assert.AreEqual(2, r.Stage.Count);
            Assert.AreEqual("happy", r.Stage[0].Mood);
            Assert.AreEqual("calm", r.Stage[1].Mood, "the default mood");
            r.Next();
            Assert.AreEqual("ben", r.Stage.Single().Name);
            r.Next();
            Assert.AreEqual("sea", r.Scene);
            Assert.IsEmpty(r.Stage, "a new scene clears the stage");
        }

        [Test]
        public void MistakesAreReportedWithTheirLine()
        {
            var s = Script.Parse("Hello.\n=> nowhere\n? No arrow\n~ x ** 2\n@dance\n: a\n: a");
            Assert.That(s.Errors, Has.Some.Contains("line 2: no label 'nowhere'"));
            Assert.That(s.Errors, Has.Some.Contains("line 3"));
            Assert.That(s.Errors, Has.Some.Contains("line 4"));
            Assert.That(s.Errors, Has.Some.Contains("unknown '@dance'"));
            Assert.That(s.Errors, Has.Some.Contains("used twice"));
        }

        [Test]
        public void SaveAndLoadComeBackToTheSameLine()
        {
            var r = Run(Stories.LastFerry);
            for (int i = 0; i < 4; i++) r.Next();
            var beat = r.Next();
            Assert.AreEqual(3, beat.Choices.Count);
            r.Choose(beat.Choices[1].index); // tell the truth
            var line = r.Next();
            string save = r.Save();
            var other = new StoryRunner(r.Script);
            other.Load(save);
            Assert.AreEqual(line.Text, other.Current.Text);
            Assert.AreEqual(2, other.Vars["trust"]);
            Assert.AreEqual("soft", other.Stage.Find(a => a.Name == "ines").Mood);
        }

        [Test]
        public void TheSampleStoryHasThreeEndingsAndNoDeadEnds()
        {
            var script = Script.Parse(Stories.LastFerry);
            Assert.IsEmpty(script.Errors, string.Join("\n", script.Errors));
            var report = StoryCheck.Walk(script);
            CollectionAssert.AreEquivalent(new[] { "1", "2", "3" }, report.Endings);
            Assert.IsEmpty(report.Unreached, "every label can be reached");
            Assert.IsEmpty(report.Problems, string.Join("\n", report.Problems));
            Assert.Greater(report.Paths, 5);
        }

        [Test]
        public void TheCheckerFindsUnreachableLabelsAndMissingEnds()
        {
            var report = StoryCheck.Walk(Script.Parse("Start.\n=> a\n: orphan\nNever read.\n: a\nFalls off the end."));
            CollectionAssert.Contains(report.Unreached, "orphan");
            Assert.IsNotEmpty(report.Problems);
        }
    }
}
