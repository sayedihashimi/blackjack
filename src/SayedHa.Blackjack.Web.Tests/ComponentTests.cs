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
using AngleSharp.Dom;
using SayedHa.Blackjack.Shared;
using SayedHa.Blackjack.Web.Components;
using SayedHa.Blackjack.Web.Pages;
using SayedHa.Blackjack.Shared.Play;
using static SayedHa.Blackjack.Web.Tests.TestSessions;

namespace SayedHa.Blackjack.Web.Tests;

/// <summary>
/// Renders the components and clicks through them the way a person does.
/// </summary>
public class ComponentTests : BunitContext {
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static IElement Button(IRenderedComponent<BlackjackTable> table, string text) =>
        table.FindAll("button").Single(b => b.TextContent.Trim() == text);

    [Fact]
    public void Test_PlayingCard_ShowsRankAndSuit() {
        var card = Render<PlayingCard>(p => p.Add(c => c.Card, C(CardNumber.Ace, CardSuit.Heart)));

        var element = card.Find(".card");
        Assert.Equal("Ace of Hearts", element.GetAttribute("aria-label"));
        Assert.Contains("card-red", element.ClassList);
        Assert.Contains("A", card.Find(".card-corner").TextContent);
        Assert.Contains("♥", card.Find(".card-suit").TextContent);
    }

    [Fact]
    public void Test_PlayingCard_FaceDown() {
        var card = Render<PlayingCard>(p => p
            .Add(c => c.Card, C(CardNumber.King))
            .Add(c => c.FaceDown, true));

        Assert.Equal("Face-down card", card.Find(".card-back").GetAttribute("aria-label"));
        Assert.DoesNotContain("K", card.Markup);
    }

    [Fact]
    public void Test_SetupForm_SendsTheChosenSettings() {
        TableSettings? chosen = null;
        var form = Render<SetupForm>(p => p.Add(f => f.OnStart, (TableSettings s) => chosen = s));

        form.FindAll("input[name=decks]")[0].Change(true);       // 2 decks
        form.FindAll("input[name=bankroll]")[1].Change(true);    // $10,000
        form.Find("input[type=checkbox]").Change(true);
        form.Find("form").Submit();

        Assert.Equal(new TableSettings(2, 10000, true), chosen);
    }

    [Fact]
    public void Test_Home_StartsWithSetupThenDeals() {
        var home = Render<Home>();
        Assert.Contains("How many decks?", home.Markup);

        home.Find("form").Submit();

        home.WaitForAssertion(() => Assert.Contains("Bet amount?", home.Markup), Timeout);
        Assert.NotEmpty(home.FindAll("button.chip"));
    }

    [Fact]
    public void Test_Table_PlaysARoundAndShowsTheSummary() {
        var session = Create(SixteenAgainstSeventeen());
        var table = Render<BlackjackTable>(p => p.Add(t => t.Session, session));

        table.WaitForAssertion(() => Assert.NotEmpty(table.FindAll("button.chip")), Timeout);
        Button(table, "$25").Click();

        // the player's turn: the dealer's first card is face down
        table.WaitForAssertion(() => Assert.Contains("Select your next action.", table.Markup), Timeout);
        Assert.Single(table.FindAll(".card-back"));
        Assert.Equal(new[] { "Stand", "Hit", "Double" },
            table.FindAll("button.button-action").Select(b => b.TextContent.Trim()));
        Assert.Contains("Score 16", table.Markup);

        Button(table, "Hit").Click();

        table.WaitForAssertion(() => Assert.Contains("Keep playing?", table.Markup), Timeout);
        Assert.Empty(table.FindAll(".card-back"));
        Assert.Contains("You won $25", table.Markup);
        Assert.Contains("$1,025", table.Find(".stats").TextContent);

        Button(table, "End session").Click();

        table.WaitForAssertion(() => Assert.Contains("Session summary", table.Markup), Timeout);
        var summary = table.Find(".summary-table").TextContent;
        Assert.Contains("Number of hands played", summary);
        Assert.Contains("+$25", summary);
    }

    [Fact]
    public void Test_Table_ShowsHintWhenTheActionIsWrong() {
        var session = Create(SixteenAgainstSeventeen(), enableHints: true);
        var table = Render<BlackjackTable>(p => p.Add(t => t.Session, session));

        table.WaitForAssertion(() => Assert.NotEmpty(table.FindAll("button.chip")), Timeout);
        Button(table, "$10").Click();
        table.WaitForAssertion(() => Assert.Contains("Select your next action.", table.Markup), Timeout);
        Button(table, "Stand").Click();

        table.WaitForAssertion(() => Assert.Contains("Try again.", table.Markup), Timeout);
        var hint = table.Find(".notice-hint").TextContent;
        Assert.Contains("Correct action is Hit, you selected Stand.", hint);
    }
}
