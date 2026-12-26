using System;
using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    /// <summary>
    /// The whole pipeline, base points then Clean Cuts then chains then the streak multiplier, run the way the scene
    /// runs it: the same rules, the same tuning, one cut at a time.
    /// </summary>
    public sealed class ScoringPipelineTests
    {
        // One cut: the fruit's base points, how long the chain is at it and how far from the centre the blade passed, as a
        // fraction of a radius of 1. A negative offset is "not measured".
        public readonly struct Cut
        {
            public Cut(int basePoints, int chain, float offset)
            {
                BasePoints = basePoints;
                Chain = chain;
                Offset = offset;
            }

            public int BasePoints { get; }

            public int Chain { get; }

            public float Offset { get; }
        }

        public sealed class Scenario
        {
            public string Name;
            public int StreakStep;
            public Cut[] Cuts;
            public int Total;
            public int Fruit;
            public int Chains;
            public int CleanCuts;
            public int MultiplierBonus;

            public override string ToString() => Name;
        }

        private sealed class Harness
        {
            public Harness(ScoringTuning tuning, int streakStep)
            {
                Tuning = tuning;
                Streak = new StreakMultiplier(tuning.StreakStepSeconds, tuning.StreakSteps, true);
                Streak.Advance(tuning.StreakStepSeconds * streakStep);
                Cleans = new CleanCutTracker(tuning.CleanCutFraction, tuning.PerfectEdgeRun);

                // Added in a jumbled order on purpose: the pipeline sorts by Order.
                Score = new ScoreSystem(
                    new StreakMultiplierRule(Streak),
                    new ChainRule(tuning),
                    new BasePointsRule(),
                    new CleanCutRule(Cleans, tuning.CleanCutPoints, tuning.PerfectEdgePoints));
            }

            public ScoringTuning Tuning { get; }

            public StreakMultiplier Streak { get; }

            public CleanCutTracker Cleans { get; }

            public ScoreSystem Score { get; }

            public ScoreAward Cut(Cut cut, int swipe = 1)
            {
                var context = new ScoreContext("apple", cut.BasePoints, swipe, 0d, cut.Chain, cut.Offset, 1f);
                Score.Add(context, out ScoreAward award);
                return award;
            }
        }

        private static Cut C(int basePoints, int chain, float offset) => new Cut(basePoints, chain, offset);

        private static IEnumerable<Scenario> Scenarios()
        {
            yield return new Scenario
            {
                Name = "01 one plain fruit",
                Cuts = new[] { C(1, 1, -1f) },
                Total = 1, Fruit = 1
            };
            yield return new Scenario
            {
                Name = "02 two fruit are no chain",
                Cuts = new[] { C(1, 1, -1f), C(1, 2, -1f) },
                Total = 2, Fruit = 2
            };
            yield return new Scenario
            {
                Name = "03 a chain of three pays 3",
                Cuts = new[] { C(1, 1, -1f), C(1, 2, -1f), C(1, 3, -1f) },
                Total = 6, Fruit = 3, Chains = 3
            };
            yield return new Scenario
            {
                Name = "04 a chain of four pays 5",
                Cuts = new[] { C(1, 1, -1f), C(1, 2, -1f), C(1, 3, -1f), C(1, 4, -1f) },
                Total = 9, Fruit = 4, Chains = 5
            };
            yield return new Scenario
            {
                Name = "05 a chain of five pays 8",
                Cuts = new[] { C(1, 1, -1f), C(1, 2, -1f), C(1, 3, -1f), C(1, 4, -1f), C(1, 5, -1f) },
                Total = 13, Fruit = 5, Chains = 8
            };
            yield return new Scenario
            {
                Name = "06 a chain of six pays 8 and 2 more",
                Cuts = new[] { C(1, 1, -1f), C(1, 2, -1f), C(1, 3, -1f), C(1, 4, -1f), C(1, 5, -1f), C(1, 6, -1f) },
                Total = 16, Fruit = 6, Chains = 10
            };
            yield return new Scenario
            {
                Name = "07 a chain of eight pays 8 and 2 for each of three more",
                Cuts = new[]
                {
                    C(1, 1, -1f), C(1, 2, -1f), C(1, 3, -1f), C(1, 4, -1f),
                    C(1, 5, -1f), C(1, 6, -1f), C(1, 7, -1f), C(1, 8, -1f)
                },
                Total = 22, Fruit = 8, Chains = 14
            };
            yield return new Scenario
            {
                Name = "08 one clean cut pays 3",
                Cuts = new[] { C(1, 1, 0.1f) },
                Total = 4, Fruit = 1, CleanCuts = 3
            };
            yield return new Scenario
            {
                Name = "09 a cut at exactly 15 percent is clean",
                Cuts = new[] { C(1, 1, 0f), C(1, 1, 0.15f) },
                Total = 8, Fruit = 2, CleanCuts = 6
            };
            yield return new Scenario
            {
                Name = "10 three clean cuts in a row make a perfect edge",
                Cuts = new[] { C(1, 1, 0.05f), C(1, 1, 0.05f), C(1, 1, 0.05f) },
                Total = 27, Fruit = 3, CleanCuts = 24
            };
            yield return new Scenario
            {
                Name = "11 a plain cut breaks the run before it is perfect",
                Cuts = new[] { C(1, 1, 0.1f), C(1, 1, 0.1f), C(1, 1, 0.5f), C(1, 1, 0.1f) },
                Total = 13, Fruit = 4, CleanCuts = 9
            };
            yield return new Scenario
            {
                Name = "12 a clean chain of three: clean, chain and perfect edge together",
                Cuts = new[] { C(1, 1, 0.05f), C(1, 2, 0.05f), C(1, 3, 0.05f) },
                Total = 30, Fruit = 3, Chains = 3, CleanCuts = 24
            };
            yield return new Scenario
            {
                Name = "13 a x1.5 streak rounds 1.5 up to 2",
                StreakStep = 1,
                Cuts = new[] { C(1, 1, -1f) },
                Total = 2, Fruit = 1, MultiplierBonus = 1
            };
            yield return new Scenario
            {
                Name = "14 a x2 streak doubles the chain bonus too",
                StreakStep = 2,
                Cuts = new[] { C(1, 1, -1f), C(1, 2, -1f), C(1, 3, -1f) },
                Total = 12, Fruit = 3, Chains = 3, MultiplierBonus = 6
            };
            yield return new Scenario
            {
                Name = "15 a x2.5 streak scales clean cuts and the perfect edge",
                StreakStep = 3,
                Cuts = new[] { C(1, 1, 0f), C(1, 1, 0f), C(1, 1, 0f) },
                Total = 68, Fruit = 3, CleanCuts = 24, MultiplierBonus = 41
            };
        }

        [TestCaseSource(nameof(Scenarios))]
        public void ScenarioTotalsAndBreakdown(Scenario scenario)
        {
            var harness = new Harness(ScoringTuning.Default, scenario.StreakStep);

            foreach (Cut cut in scenario.Cuts)
            {
                harness.Cut(cut);
            }

            Assert.That(harness.Score.Total, Is.EqualTo(scenario.Total), scenario.Name);
            ScoreBreakdown parts = harness.Score.Breakdown;
            Assert.That(parts.Fruit, Is.EqualTo(scenario.Fruit), "fruit");
            Assert.That(parts.Chains, Is.EqualTo(scenario.Chains), "chains");
            Assert.That(parts.CleanCuts, Is.EqualTo(scenario.CleanCuts), "clean cuts");
            Assert.That(parts.MultiplierBonus, Is.EqualTo(scenario.MultiplierBonus), "multiplier bonus");
            Assert.That(parts.Sum, Is.EqualTo(harness.Score.Total), "the parts add up to the score");
        }

        [Test]
        public void ThereAreFifteenScenarios()
        {
            Assert.That(new List<Scenario>(Scenarios()), Has.Count.EqualTo(15));
        }

        [Test]
        public void TheRulesRunInTheOrderBaseCleanCutChainMultiplier()
        {
            var harness = new Harness(ScoringTuning.Default, 0);

            var orders = new List<int>();
            for (int i = 0; i < harness.Score.Rules.Count; i++)
            {
                orders.Add(harness.Score.Rules[i].Order);
            }

            Assert.That(orders, Is.EqualTo(new[] { BasePointsRule.RuleOrder, CleanCutRule.RuleOrder, ChainRule.RuleOrder, StreakMultiplierRule.RuleOrder }));
            Assert.That(harness.Score.Rules[0], Is.TypeOf<BasePointsRule>());
            Assert.That(harness.Score.Rules[1], Is.TypeOf<CleanCutRule>());
            Assert.That(harness.Score.Rules[2], Is.TypeOf<ChainRule>());
            Assert.That(harness.Score.Rules[3], Is.TypeOf<StreakMultiplierRule>());
        }

        [Test]
        public void TheMultiplierScalesWhatTheEarlierRulesAdded()
        {
            // Had the multiplier run before the chain rule, a chain of 3 at x2 would pay 6 + 3 instead of 12 over its cuts.
            var harness = new Harness(ScoringTuning.Default, 2);

            harness.Cut(C(1, 1, -1f));
            harness.Cut(C(1, 2, -1f));
            ScoreAward third = harness.Cut(C(1, 3, -1f));

            Assert.That(third.Points, Is.EqualTo((1 + 3) * 2), "the third cut: base 1 plus chain 3, doubled");
        }

        [Test]
        public void AwardsSayWhatTheCutWas()
        {
            var harness = new Harness(ScoringTuning.Default, 0);

            harness.Cut(C(1, 1, 0f));
            harness.Cut(C(1, 2, 0f));
            ScoreAward third = harness.Cut(C(1, 3, 0f));

            Assert.That(third.IsCleanCut, Is.True);
            Assert.That(third.IsPerfectEdge, Is.True);
            Assert.That((third.Flags & ScoreFlags.ChainStep) != 0, Is.True);
            Assert.That(third.ChainLength, Is.EqualTo(3));
            Assert.That(third.Points, Is.EqualTo(1 + 3 + 15 + 3));
            Assert.That(third.Parts.Sum, Is.EqualTo(third.Points));
        }

        [Test]
        public void APlainFruitHasNoFlags()
        {
            var harness = new Harness(ScoringTuning.Default, 0);

            ScoreAward award = harness.Cut(C(1, 1, 0.9f));

            Assert.That(award.Flags, Is.EqualTo(ScoreFlags.None));
            Assert.That(award.Multiplier, Is.EqualTo(1f));
        }

        [Test]
        public void TheBreakdownAlwaysAddsUpToTheScore()
        {
            var random = new Random(1234);
            var harness = new Harness(ScoringTuning.Default, 0);

            for (int i = 0; i < 500; i++)
            {
                if (random.Next(10) == 0)
                {
                    harness.Cleans.Break();
                    harness.Streak.Penalise(StreakChangeReason.Miss);
                }

                if (random.Next(7) == 0)
                {
                    harness.Streak.Advance(15f);
                }

                int chain = 1 + random.Next(7);
                float offset = random.Next(3) == 0 ? -1f : (float)random.NextDouble() * 0.4f;
                harness.Cut(C(random.Next(4), chain, offset));

                Assert.That(harness.Score.Breakdown.Sum, Is.EqualTo(harness.Score.Total), $"after cut {i}");
            }
        }

        [Test]
        public void ResettingTheScoreClearsTheBreakdownAndTheRuleMemory()
        {
            var harness = new Harness(ScoringTuning.Default, 0);
            harness.Cut(C(1, 1, 0f));
            harness.Cut(C(1, 1, 0f));

            harness.Score.Reset();

            Assert.That(harness.Score.Total, Is.EqualTo(0));
            Assert.That(harness.Score.Breakdown.Sum, Is.EqualTo(0));
            Assert.That(harness.Cleans.Run, Is.EqualTo(0));
            ScoreAward first = harness.Cut(C(1, 1, 0f));
            Assert.That(first.IsPerfectEdge, Is.False, "A new run starts the run of Clean Cuts from nothing.");
        }

        [Test]
        public void ARuleThatSaysNothingIsFiledAsBase()
        {
            var score = new ScoreSystem(new BasePointsRule(), new PlusTwoRule());

            score.Add(new ScoreContext("apple", 1, 1, 0d));

            Assert.That(score.Breakdown.Fruit, Is.EqualTo(3));
            Assert.That(score.Breakdown.Sum, Is.EqualTo(score.Total));
        }

        private sealed class PlusTwoRule : IScoreRule
        {
            public int Order => 5;

            public void Apply(ref ScoreContext context)
            {
                context.Points += 2;
            }
        }
    }
}
