A .NET 11 command line tool to play blackjack. After installing this tool run `blackjack play` and
the first hand is dealt straight away, using the settings from your last session. Turn on hints
(`--hints`) to be told when a move doesn't follow basic strategy.

## Play in your browser

The same game runs in the browser at https://sayedihashimi.github.io/blackjack/. It has the same
table settings as `blackjack play` (decks, bankroll and hints) and the same session summary. Nothing is saved and
there is no sign-in; reloading the page starts a new session.

The web app is a Blazor WebAssembly app in `src/SayedHa.Blackjack.Web`, so the game runs in the
browser and the site is static files. To run it locally:

```bash
dotnet run --project src/SayedHa.Blackjack.Web
```

Every push to `main` that changes `src` publishes it to GitHub Pages
(`.github/workflows/deploy-web.yml`).

## Installation

To install this tool you must have .NET 11 installed and execute the command below.

```bash
dotnet tool install --global SayedHa.Blackjack.Cli
```

After installing this tool, get started with `blackjack play` for an interactive game.

## More info

[src/SayedHa.Blackjack.Cli/README.md](src/SayedHa.Blackjack.Cli/README.md) describes the table,
the keys, the settings and their command line options, hints and the session summary.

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