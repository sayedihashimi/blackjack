using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Shared.Blackjack.Strategy;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace SayedHa.Blackjack.Tests.StrategyBuilder {
    public class StrategyBuilder2Tests {
        [Fact]
        public void Test_ProduceOffspring() {
            var factory = NextHandActionArrayFactory.Instance;
            var parent1 = factory.CreateStrategyWithAllStands(false);
            var parent2 = factory.CreateStrategyWithAllHits(true);

            var sb = new StrategyBuilder2();
            (var child1, var child2) = sb.ProduceOffspring(parent1, parent2);
            
            Assert.NotNull(child1);
            Assert.NotNull(child2);

            var stringBuilder = new StringBuilder();
            var stringWriter = new StringWriter(stringBuilder);
            stringWriter.WriteLine("---- child 2 ----");
            child1.WriteTo(stringWriter);
            stringWriter.WriteLine("---- child 2 ----");
            child2.WriteTo(stringWriter);

            stringWriter.Flush();
            Console.WriteLine(stringBuilder.ToString());
        }

        [Fact]
        public void Test_GetDifference_StrategyWithTheSameDecisionsAsBasicStrategy_IsZero() {
            // build the pair chart the way evolved strategies do, through SetSplitForPair
            var factory = NextHandActionArrayFactory.Instance;
            var basicStrategy = factory.CreateBasicStrategy();
            var strategy = factory.CreateBasicStrategy();
            var cards = new[] {
                CardNumber.Two, CardNumber.Three, CardNumber.Four, CardNumber.Five, CardNumber.Six,
                CardNumber.Seven, CardNumber.Eight, CardNumber.Nine, CardNumber.Ten, CardNumber.Ace,
            };
            foreach (var dealerCard in cards) {
                foreach (var pairCard in cards) {
                    bool split = basicStrategy.GetHandAction(dealerCard, pairCard, pairCard) == HandAction.Split;
                    strategy.SetSplitForPair(split, dealerCard, pairCard);
                }
            }

            Assert.Equal(0, new StrategyBuilder2().GetDifference(basicStrategy, strategy));
        }

        [Fact]
        public void Test_FindBestStrategies_SmallRun_ReturnsStrategies() {
            var sb = new StrategyBuilder2(new StrategyBuilderSettings {
                NumStrategiesForFirstGeneration = 20,
                NumStrategiesToGoToNextGeneration = 6,
                NumHandsToPlayForEachStrategy = 50,
                MaxNumberOfGenerations = 3,
                AllConsoleOutputDisabled = true,
            });

            var result = sb.FindBestStrategies(5);

            Assert.Equal(5, result.Count);
            Assert.All(result, s => Assert.NotNull(s.FitnessScore));
        }

        [Fact]
        public void Test_Distinct_RemovesStrategiesWithEqualCharts() {
            var basicStrategy = NextHandActionArrayFactory.Instance.CreateBasicStrategy();
            var strategies = new List<NextHandActionArray> {
                basicStrategy,
                basicStrategy.Clone(),
                NextHandActionArrayFactory.Instance.CreateStrategyWithAllHits(false),
            };

            Assert.Equal(basicStrategy.GetHashCode(), strategies[1].GetHashCode());
            Assert.Equal(2, strategies.Distinct().Count());
        }
    }
}
