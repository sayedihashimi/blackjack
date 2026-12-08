using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Shared.Betting;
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

        [Fact]
        public void Test_ProduceOffspringArrayByCells_MixesCellsFromBothParents() {
            var factory = NextHandActionArrayFactory.Instance;
            var hits = factory.CreateStrategyWithAllHits(false).hardTotalHandActionArray;
            var stands = factory.CreateStrategyWithAllStands(false).hardTotalHandActionArray;
            int hit = hits[0, 0], stand = stands[0, 0];

            var (child1, child2) = new StrategyBuilder2().ProduceOffspringArrayByCells(hits, stands, true);

            var cells1 = child1.Cast<int>().ToArray();
            var cells2 = child2.Cast<int>().ToArray();
            // each cell comes from one parent, and the other child gets the other parent's cell
            for (int i = 0; i < cells1.Length; i++) {
                Assert.True((cells1[i] == hit && cells2[i] == stand) || (cells1[i] == stand && cells2[i] == hit));
            }
            // 180 cells: a child taking every cell from one parent is (1/2)^179, so both parents show up
            Assert.Contains(hit, cells1);
            Assert.Contains(stand, cells1);
        }

        [Fact]
        public void Test_DefaultCrossover_IsByCells() {
            var sb = new StrategyBuilder2();
            Assert.Equal(nameof(StrategyBuilder2.ProduceOffspringArrayByCells), sb.ProduceOffspringArrayMethod.Method.Name);
        }

        private static (GameRunner gameRunner, Bankroll bankroll, FixedBettingStrategy betting) CreateGameParts(StrategyBuilderSettings settings) {
            var bankroll = new Bankroll(settings.InitialBankroll, NullLogger.Instance);
            return (new GameRunner(NullReporter.Instance), bankroll, new FixedBettingStrategy(bankroll, settings.BetAmount));
        }

        [Fact]
        public void Test_ProcessStrategy_RescoreAveragesOverAllGames() {
            var settings = new StrategyBuilderSettings { AllConsoleOutputDisabled = true };
            var sb = new StrategyBuilder2(settings);
            var (gameRunner, bankroll, betting) = CreateGameParts(settings);
            var strategy = NextHandActionArrayFactory.Instance.CreateBasicStrategy();

            sb.ProcessStrategy(strategy, 200, gameRunner, bankroll, betting);
            Assert.Equal(200, strategy.NumGamesScored);
            var firstScore = strategy.FitnessScore!.Value;

            // a scored strategy is skipped unless a rescore is requested
            sb.ProcessStrategy(strategy, 300, gameRunner, bankroll, betting);
            Assert.Equal(200, strategy.NumGamesScored);
            Assert.Equal(firstScore, strategy.FitnessScore!.Value);

            strategy.RescoreRequested = true;
            sb.ProcessStrategy(strategy, 300, gameRunner, bankroll, betting);
            Assert.Equal(500, strategy.NumGamesScored);
            Assert.False(strategy.RescoreRequested);
            // the score is per game and a hand can win or lose at most a few bets
            Assert.InRange(strategy.FitnessScore!.Value, -4 * settings.BetAmount, 4 * settings.BetAmount);
        }

        [Fact]
        public void Test_FindBestStrategies2_RescoresTheWinner() {
            var settings = new StrategyBuilderSettings {
                NumStrategiesForFirstGeneration = 40,
                NumHandsToPlayForEachStrategy = 50,
                MaxNumberOfGenerations = 3,
                NumOfBestStrategyClonesToMakePerGeneration = 4,
                FinalNumCandidatesToRescore = 3,
                FinalNumHandsToRescore = 500,
                AllConsoleOutputDisabled = true,
            };

            var result = new StrategyBuilder2(settings).FindBestStrategies2(1);

            var winner = Assert.Single(result);
            Assert.NotNull(winner.FitnessScore);
            // every candidate plays the 500 final games on top of the games it was scored with during the search
            Assert.True(winner.NumGamesScored >= 550, $"NumGamesScored: {winner.NumGamesScored}");
        }
    }
}
