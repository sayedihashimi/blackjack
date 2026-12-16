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
using SayedHa.Blackjack.Cli.Extensions;
using SayedHa.Blackjack.Shared;
using System.Globalization;
using Xunit;

namespace SayedHa.Blackjack.Tests {
    public class HandExtensionsTests {
        [Theory]
        [InlineData(null, "$25")]
        [InlineData(25f, "[green]+$25[/]")]
        [InlineData(-25f, "[red]-$25[/]")]
        [InlineData(0f, "$0")]
        public void Test_GetSpectreBetString_SignsAndColoursTheResult(float? betResult, string expected) {
            var culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            try {
                var hand = new Hand(25, NullLogger.Instance, betResult);

                Assert.Equal(expected, hand.GetSpectreBetString());
            }
            finally {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
