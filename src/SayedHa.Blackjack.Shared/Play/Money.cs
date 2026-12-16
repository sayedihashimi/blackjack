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
using System.Globalization;

namespace SayedHa.Blackjack.Shared.Play;

/// <summary>
/// Formats dollar amounts the same way in every browser language, with a leading minus for
/// losses, as blackjack play does: $1,000 and -$25.
/// </summary>
public static class Money {
    public static string Format(float amount) => Format((double)amount);

    public static string Format(double amount) {
        var rounded = Math.Round(amount, MidpointRounding.AwayFromZero);
        var sign = rounded < 0 ? "-" : string.Empty;
        return $"{sign}${Math.Abs(rounded).ToString("N0", CultureInfo.InvariantCulture)}";
    }

    /// <summary>Like <see cref="Format(double)"/>, with a plus sign for gains.</summary>
    public static string FormatChange(double amount) =>
        Math.Round(amount, MidpointRounding.AwayFromZero) > 0 ? "+" + Format(amount) : Format(amount);
}
