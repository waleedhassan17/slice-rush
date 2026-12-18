using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class ScoreSystemTests
    {
        private sealed class AddRule : IScoreRule
        {
            private readonly int _add;
            private readonly List<string> _log;
            private readonly string _name;

            public AddRule(string name, int order, int add, List<string> log)
            {
                _name = name;
                Order = order;
                _add = add;
                _log = log;
            }

            public int Order { get; }

            public void Apply(ref ScoreContext context)
            {
                _log?.Add(_name);
                context.Points += _add;
            }
        }

        private sealed class DoubleRule : IScoreRule
        {
            private readonly List<string> _log;

            public DoubleRule(int order, List<string> log)
            {
                Order = order;
                _log = log;
            }

            public int Order { get; }

            public void Apply(ref ScoreContext context)
            {
                _log?.Add("double");
                context.Points *= 2;
            }
        }

        private static ScoreContext Fruit(int basePoints, string id = "apple")
        {
            return new ScoreContext(id, basePoints, 1, 0d);
        }

        [Test]
        public void ACutFruitScoresItsBasePoints()
        {
            var score = new ScoreSystem();

            int awarded = score.Add(Fruit(5));

            Assert.That(awarded, Is.EqualTo(5));
            Assert.That(score.Total, Is.EqualTo(5));
        }

        [Test]
        public void PointsAddUpAcrossFruit()
        {
            var score = new ScoreSystem();
            score.Add(Fruit(1));
            score.Add(Fruit(3));
            score.Add(Fruit(10));

            Assert.That(score.Total, Is.EqualTo(14));
        }

        [Test]
        public void AFruitWorthNothingChangesNothingAndRaisesNoEvent()
        {
            var score = new ScoreSystem();
            int events = 0;
            score.Changed += (_, _, _) => events++;

            Assert.That(score.Add(Fruit(0)), Is.Zero);

            Assert.That(score.Total, Is.Zero);
            Assert.That(events, Is.Zero);
        }

        [Test]
        public void TheEventCarriesTheOldAndNewScoreAndTheReason()
        {
            var score = new ScoreSystem();
            var seen = new List<(int Old, int New, ScoreReason Reason)>();
            score.Changed += (o, n, r) => seen.Add((o, n, r));

            score.Add(Fruit(4));
            score.Add(Fruit(2));
            score.Reset();

            Assert.That(seen, Has.Count.EqualTo(3));
            Assert.That(seen[0], Is.EqualTo((0, 4, ScoreReason.Slice)));
            Assert.That(seen[1], Is.EqualTo((4, 6, ScoreReason.Slice)));
            Assert.That(seen[2], Is.EqualTo((6, 0, ScoreReason.Reset)));
        }

        [Test]
        public void ResettingAZeroScoreRaisesNothing()
        {
            var score = new ScoreSystem();
            int events = 0;
            score.Changed += (_, _, _) => events++;

            score.Reset();

            Assert.That(events, Is.Zero);
        }

        [Test]
        public void RulesRunFromTheLowestOrderToTheHighest()
        {
            var log = new List<string>();
            var score = new ScoreSystem(
                new DoubleRule(20, log),
                new BasePointsRule(),
                new AddRule("plus", 10, 3, log));
            log.Clear();

            // Base 4, then +3 at order 10, then doubled at order 20: (4 + 3) x 2.
            int awarded = score.Add(Fruit(4));

            Assert.That(log, Is.EqualTo(new[] { "plus", "double" }));
            Assert.That(awarded, Is.EqualTo(14));
        }

        [Test]
        public void OrderMattersForTheResult()
        {
            var early = new ScoreSystem(new BasePointsRule(), new DoubleRule(5, null), new AddRule("plus", 10, 3, null));
            var late = new ScoreSystem(new BasePointsRule(), new AddRule("plus", 5, 3, null), new DoubleRule(10, null));

            Assert.That(early.Add(Fruit(4)), Is.EqualTo(11), "(4 x 2) + 3.");
            Assert.That(late.Add(Fruit(4)), Is.EqualTo(14), "(4 + 3) x 2.");
        }

        [Test]
        public void RulesWithTheSameOrderRunInTheOrderTheyWereAdded()
        {
            var log = new List<string>();
            var score = new ScoreSystem(new BasePointsRule());
            score.AddRule(new AddRule("first", 5, 1, log));
            score.AddRule(new AddRule("second", 5, 1, log));
            score.AddRule(new AddRule("third", 5, 1, log));

            score.Add(Fruit(1));

            Assert.That(log, Is.EqualTo(new[] { "first", "second", "third" }));
        }

        [Test]
        public void ARuleAddedLateStillRunsInItsPlace()
        {
            var log = new List<string>();
            var score = new ScoreSystem(new BasePointsRule(), new AddRule("high", 50, 0, log));
            score.AddRule(new AddRule("low", 1, 0, log));

            score.Add(Fruit(1));

            Assert.That(log, Is.EqualTo(new[] { "low", "high" }));
            Assert.That(score.Rules[0], Is.InstanceOf<BasePointsRule>());
        }

        [Test]
        public void RulesCannotTakeTheScoreBelowZero()
        {
            var score = new ScoreSystem(new BasePointsRule(), new AddRule("penalty", 5, -100, null));

            int awarded = score.Add(Fruit(3));

            Assert.That(awarded, Is.Zero);
            Assert.That(score.Total, Is.Zero);
        }

        [Test]
        public void TheRuleSeesTheFruitAndTheSwipe()
        {
            ScoreContext seen = default;
            var score = new ScoreSystem(new BasePointsRule(), new Spy(c => seen = c));

            score.Add(new ScoreContext("kiwi", 2, 17, 3.5d));

            Assert.That(seen.FruitId, Is.EqualTo("kiwi"));
            Assert.That(seen.BasePoints, Is.EqualTo(2));
            Assert.That(seen.SwipeId, Is.EqualTo(17));
            Assert.That(seen.Time, Is.EqualTo(3.5d));
        }

        [Test]
        public void ANullRuleIsRefused()
        {
            var score = new ScoreSystem();

            Assert.Throws<System.ArgumentNullException>(() => score.AddRule(null));
        }

        [Test]
        public void TheScoreCannotOverflow()
        {
            var score = new ScoreSystem();
            score.Add(Fruit(int.MaxValue));
            score.Add(Fruit(10));

            Assert.That(score.Total, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void ABetterScoreBecomesTheBestOfItsMode()
        {
            var store = new InMemoryBestScoreStore();
            var score = new ScoreSystem();
            score.Add(Fruit(7));

            ScoreCommit commit = score.CommitBest(GameMode.Survival, store);

            Assert.That(commit.IsNewBest, Is.True);
            Assert.That(commit.PreviousBest, Is.Zero);
            Assert.That(commit.Best, Is.EqualTo(7));
            Assert.That(commit.Score, Is.EqualTo(7));
            Assert.That(store.GetBest(GameMode.Survival), Is.EqualTo(7));
        }

        [Test]
        public void MatchingTheBestIsNotANewBest()
        {
            var store = new InMemoryBestScoreStore();
            store.SetBest(GameMode.Survival, 7);
            var score = new ScoreSystem();
            score.Add(Fruit(7));

            ScoreCommit commit = score.CommitBest(GameMode.Survival, store);

            Assert.That(commit.IsNewBest, Is.False);
            Assert.That(commit.Best, Is.EqualTo(7));
        }

        [Test]
        public void AWorseScoreKeepsTheBest()
        {
            var store = new InMemoryBestScoreStore();
            store.SetBest(GameMode.Survival, 30);
            var score = new ScoreSystem();
            score.Add(Fruit(7));

            ScoreCommit commit = score.CommitBest(GameMode.Survival, store);

            Assert.That(commit.IsNewBest, Is.False);
            Assert.That(commit.Best, Is.EqualTo(30));
            Assert.That(commit.PreviousBest, Is.EqualTo(30));
            Assert.That(store.GetBest(GameMode.Survival), Is.EqualTo(30));
        }

        [Test]
        public void AScoreOfZeroIsNeverANewBest()
        {
            var store = new InMemoryBestScoreStore();
            var score = new ScoreSystem();

            Assert.That(score.CommitBest(GameMode.Survival, store).IsNewBest, Is.False);
        }

        [Test]
        public void EachModeKeepsItsOwnBest()
        {
            var store = new InMemoryBestScoreStore();
            var score = new ScoreSystem();
            score.Add(Fruit(9));
            score.CommitBest(GameMode.Survival, store);

            Assert.That(store.GetBest(GameMode.Survival), Is.EqualTo(9));
            Assert.That(store.GetBest(GameMode.Rush), Is.Zero);
            Assert.That(store.GetBest(GameMode.Calm), Is.Zero);

            score.Reset();
            score.Add(Fruit(4));
            ScoreCommit rush = score.CommitBest(GameMode.Rush, store);

            Assert.That(rush.IsNewBest, Is.True, "4 is a first score in Rush even though Survival's best is 9.");
            Assert.That(store.GetBest(GameMode.Survival), Is.EqualTo(9));
            Assert.That(store.GetBest(GameMode.Rush), Is.EqualTo(4));
        }

        [Test]
        public void CommittingWithNoStoreIsRefused()
        {
            Assert.Throws<System.ArgumentNullException>(() => new ScoreSystem().CommitBest(GameMode.Survival, null));
        }

        private sealed class Spy : IScoreRule
        {
            private readonly System.Action<ScoreContext> _seen;

            public Spy(System.Action<ScoreContext> seen)
            {
                _seen = seen;
            }

            public int Order => 100;

            public void Apply(ref ScoreContext context)
            {
                _seen(context);
            }
        }
    }
}
