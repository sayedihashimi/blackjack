// This file is part of SayedHa.Blackjack.
//
// SayedHa.Blackjack is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// SayedHa.Blackjack is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
//
// You should have received a copy of the GNU Affero General Public License
// along with SayedHa.Blackjack.  If not, see <https://www.gnu.org/licenses/>.
using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Shared.Play;
using static SayedHa.Blackjack.Web.Tests.TestSessions;

namespace SayedHa.Blackjack.Web.Tests;

/// <summary>
/// Plays sessions through BlackjackSession, the way the page does, without rendering anything.
/// </summary>
public class BlackjackSessionTests {
    [Fact]
    public async Task Test_Round_BetActAndSettle() {
        var session = Create(SixteenAgainstSeventeen());
        var run = session.RunAsync(TestContext.Current.CancellationToken);

        await session.WaitForPhaseAsync(TablePhase.Betting);
        Assert.Equal(new[] { 5, 10, 25, 50, 75, 100, 250, 500, 1000 }, session.AvailableBets);
        session.PlaceBet(25);

        await session.WaitForPhaseAsync(TablePhase.PlayerTurn);
        Assert.Equal(16, session.ActiveHand!.GetScore());
        Assert.Equal(new[] { HandAction.Stand, HandAction.Hit, HandAction.Double }, session.AvailableActions);
        Assert.True(session.HideDealerHoleCard);

        // the hit makes 21, so the player stands without being asked and the dealer plays
        session.ChooseAction(HandAction.Hit);
        await session.WaitForPhaseAsync(TablePhase.RoundOver);
        Assert.False(session.HideDealerHoleCard);
        Assert.Equal(HandResult.OpponentWon, session.Player.Hands[0].HandResult);
        Assert.Equal(1025, session.Bankroll.DollarsRemaining);

        session.NextRound();
        await session.WaitForPhaseAsync(TablePhase.Betting);
        Assert.False(run.IsCompleted);
    }

    [Fact]
    public async Task Test_EndSession_ShowsSummary() {
        var session = Create(SixteenAgainstSeventeen());
        var run = session.RunAsync(TestContext.Current.CancellationToken);

        await session.WaitForPhaseAsync(TablePhase.Betting);
        session.PlaceBet(10);
        await session.WaitForPhaseAsync(TablePhase.PlayerTurn);
        session.ChooseAction(HandAction.Stand);
        await session.WaitForPhaseAsync(TablePhase.RoundOver);
        session.EndSession();
        await run.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(TablePhase.Summary, session.Phase);
        var summary = SessionSummary.From(session);
        Assert.Equal(1, summary.HandsPlayed);
        Assert.Equal(0, summary.HandsWon);
        Assert.Equal(1, summary.HandsLost);
        Assert.Equal(10, summary.AverageBet);
        Assert.Equal(990, summary.FinalBankroll);
        Assert.Equal(-10, summary.Difference);
    }

    [Fact]
    public async Task Test_Hints_WrongActionIsReportedAndAskedAgain() {
        var session = Create(SixteenAgainstSeventeen(), enableHints: true);
        _ = session.RunAsync(TestContext.Current.CancellationToken);

        await session.WaitForPhaseAsync(TablePhase.Betting);
        session.PlaceBet(10);
        await session.WaitForPhaseAsync(TablePhase.PlayerTurn);

        // basic strategy hits 16 against a dealer 10
        session.ChooseAction(HandAction.Stand);
        await WaitUntilAsync(() => session.LastWrongAction is not null && session.AvailableActions.Count > 0);
        Assert.Equal(HandAction.Stand, session.LastWrongAction!.NextActionSelected);
        Assert.Equal(HandAction.Hit, session.LastWrongAction.CorrectAction.HandAction);
        Assert.Equal(TablePhase.PlayerTurn, session.Phase);

        session.ChooseAction(HandAction.Hit);
        await session.WaitForPhaseAsync(TablePhase.RoundOver);
        Assert.Null(session.LastWrongAction);
        Assert.Equal(1, SessionSummary.From(session).WrongActions);
    }

    [Fact]
    public async Task Test_OutOfMoney_ResetBankroll() {
        var session = Create(SixteenAgainstSeventeen(), initialBankroll: 5);
        _ = session.RunAsync(TestContext.Current.CancellationToken);

        await session.WaitForPhaseAsync(TablePhase.Betting);
        Assert.Equal(new[] { 5 }, session.AvailableBets);
        session.PlaceBet(5);
        await session.WaitForPhaseAsync(TablePhase.PlayerTurn);
        // with only $5 there is no money to double
        Assert.DoesNotContain(HandAction.Double, session.AvailableActions);
        session.ChooseAction(HandAction.Stand);
        await session.WaitForPhaseAsync(TablePhase.RoundOver);

        Assert.True(session.IsOutOfMoney);
        Assert.Throws<InvalidOperationException>(session.NextRound);

        session.ResetBankroll();
        Assert.Equal(5, session.Bankroll.DollarsRemaining);
        Assert.Contains("Your bankroll has been restored to $5.", session.Notices);
        session.NextRound();
        await session.WaitForPhaseAsync(TablePhase.Betting);
    }

    [Fact]
    public async Task Test_ChoicesOutsideTheirPhaseAreRejected() {
        var session = Create(SixteenAgainstSeventeen());
        _ = session.RunAsync(TestContext.Current.CancellationToken);
        await session.WaitForPhaseAsync(TablePhase.Betting);

        Assert.Throws<InvalidOperationException>(() => session.PlaceBet(7));
        Assert.Throws<InvalidOperationException>(() => session.ChooseAction(HandAction.Hit));
        Assert.Throws<InvalidOperationException>(session.NextRound);
        Assert.Throws<InvalidOperationException>(session.EndSession);
        Assert.Throws<InvalidOperationException>(session.ResetBankroll);
    }

    [Fact]
    public async Task Test_Cancel_StopsTheSession() {
        using var cts = new CancellationTokenSource();
        var session = Create(SixteenAgainstSeventeen());
        var run = session.RunAsync(cts.Token);
        await session.WaitForPhaseAsync(TablePhase.Betting);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task Test_NewSession_UsesTheChosenDecksAndBankroll() {
        var session = new BlackjackSession(new TableSettings(NumberOfDecks: 4, InitialBankroll: 10000, EnableHints: false));
        _ = session.RunAsync(TestContext.Current.CancellationToken);

        await session.WaitForPhaseAsync(TablePhase.Betting);
        Assert.Equal(4 * 52, session.Game.Cards.GetTotalNumCards());
        Assert.Equal(10000, session.Bankroll.DollarsRemaining);
        Assert.Contains(10000, session.AvailableBets);
    }

    [Theory]
    [InlineData(0, "$0")]
    [InlineData(1000, "$1,000")]
    [InlineData(-25, "-$25")]
    [InlineData(37.5, "$38")]
    [InlineData(-1234567, "-$1,234,567")]
    public void Test_Money_Format(double amount, string expected) {
        Assert.Equal(expected, Money.Format(amount));
    }

    [Theory]
    [InlineData(25, "+$25")]
    [InlineData(0, "$0")]
    [InlineData(-25, "-$25")]
    public void Test_Money_FormatChange(double amount, string expected) {
        Assert.Equal(expected, Money.FormatChange(amount));
    }

    private static async Task WaitUntilAsync(Func<bool> condition) {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition()) {
            if (DateTime.UtcNow > deadline) {
                throw new TimeoutException("The condition was not met in time.");
            }
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
