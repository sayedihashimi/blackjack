A .NET 11 command line tool to play blackjack. After installing it, run `blackjack play` and the
first hand is dealt straight away. Turn on hints to learn basic strategy as you play.

## Installation

To install this tool you must have .NET 11 installed and execute the command below.

```bash
dotnet tool install --global SayedHa.Blackjack.Cli
```

## Playing

`blackjack play` deals the first hand with the settings from your last session, or with the
defaults the first time. The dealer is on top and you're below:

```text
 Dealer   [ 10♠ ] [ 7♥ ]                 17

 Hand 1   [ 8♣ ] [ 8♦ ] [ 3♠ ]           19   $25   Won +$25
 Hand 2   [ 8♦ ] [ 10♣ ]                 18   $25   Won +$25

 Bankroll $1,050 (+$50)  ·  Deck 72%  ·  Hints on
 [Enter] next hand ($25) · [B] change bet · [O] settings · [C] count · [Q] quit
```

Each hand shows its score ("Soft 17" when an ace counts as 11), its bet and, after the round, its
result. The hand you're playing is marked with `▶`. The dealer's score shows `?` while a card is
face down, and the dealer's cards are turned over one at a time.

| Key | When | What it does |
|---|---|---|
| `H` `S` `D` `P` | your move | Hit, stand, double or split. Only the moves allowed for the hand are shown. |
| `?` | your move | Shows the basic strategy move and why. |
| `Enter` | between hands | Deals the next hand with the same bet. |
| `B` | between hands | Change the bet: `←`/`→` step through the amounts, or type one, then `Enter`. |
| `O` | between hands | Opens the settings. |
| `C` | any time | Shows or hides the running and true count. |
| `Q` | any time | Ends the session. `Ctrl+C` does the same. A hand that isn't finished doesn't count. |

When you run out of money you can reset the bankroll to the starting amount (`R`) or end the session.

### Settings

Every setting has a command line option. An option given on the command line is used for that
session and remembered for the next one. You can also change any setting between hands with `O`,
or before the first hand with `blackjack play --setup`. Changing the number of decks starts a new
shoe, and changing the starting bankroll asks first, then resets the bankroll.

| Setting | Option | Default |
|---|---|---|
| Number of decks | `--decks <2\|4\|6\|8\|10>` | 6 |
| Starting bankroll | `--bankroll <amount>` | $1,000 |
| Hints | `--hints` / `--no-hints` | off |
| Show the count | `--show-count` / `--no-show-count` | off |
| Starting bet | `--bet <amount>` | the smallest bet ($5) |
| Dealer pause | `--fast` / `--no-fast` | pause on |

The settings are saved in `sayedha.blackjack/play.settings.json` under your local application
data folder (`%LOCALAPPDATA%` on Windows, `~/.local/share` on Linux, `~/Library/Application Support` on macOS).

### Hints

With hints on, if you choose a move that doesn't follow blackjack basic strategy, the table tells
you the right move and the rule behind it, and you choose again. For example:

```text
┌─Not quite─────────────────────────────────────┐
│ Basic strategy says 'Hit', you chose 'Stand'. │
│ Hit on 16 when dealer shows 7 or above.       │
│ Choose again.                                 │
└───────────────────────────────────────────────┘
```

Press `?` before you move to see the basic strategy move without making a mistake.

### Session summary

When the session ends, however it ends, you get a summary: the starting and final bankroll and the
change, the hands played, won, lost and pushed, the blackjacks and the average bet. With hints on,
it also shows how often your moves matched basic strategy, how many hints you asked for, and a table
of your mistakes with the rule for each one.

## Credits

 - The interactive console UI is implemented using Spectre Console https://spectreconsole.net/.
 - The blackjack basic strategy player logic is based on the chart at https://www.blackjackapprenticeship.com/blackjack-strategy-charts/.

 ## License

 This project is using the AGPL-3.0-only license.

 SayedHa.Blackjack is free software: you can redistribute it and/or modify
 it under the terms of the GNU Affero General Public License as published by
 the Free Software Foundation, either version 3 of the License, or
 (at your option) any later version.
 
 SayedHa.Blackjack is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU Affero General Public License for more details.
 
 You should have received a copy of the GNU Affero General Public License
 along with SayedHa.Blackjack.  If not, see <https://www.gnu.org/licenses/>.