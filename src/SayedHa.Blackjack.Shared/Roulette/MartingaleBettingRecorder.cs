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
namespace SayedHa.Blackjack.Shared.Roulette {
    /// <summary>
    /// Ref: https://edge.twinspires.com/casino-news/martingale-betting-system-in-roulette-and-blackjack-a-complete-guide/
    /// 'Following the Martingale system in roulette is simple. Start with a low bet amount of, for example, $1.
    /// If you win, repeat. But if you lose, bet $2 next time. You keep doubling your bet amount until you win again.
    /// Once you do, you go back to $1 and start over.'
    ///
    /// This class also holds the bookkeeping shared by the other betting recorders: subclasses
    /// change what a spin pays (<see cref="GetNetResult"/>) and how the next bet is sized
    /// (<see cref="GetNextBetAmount"/>).
    /// </summary>
    public class MartingaleBettingRecorder : GameRecorderBase, IGameRollupRecorder,IConsoleSummaryGameRecorder {
        public MartingaleBettingRecorder(string outputPath, string? filenamePrefix, GameCellColor selectedColor, int minimumBet, long initialBankroll, bool enableCsvWriter) {
            OutputPath = outputPath;
            FilenamePrefix = filenamePrefix;
            MinimumBet = minimumBet;
            CurrentBet = MinimumBet;
            SelectedColor = selectedColor;
            MaxBetPlayed = 0;
            InitialBankroll = initialBankroll;
            CurrentBankroll = InitialBankroll;
            BankrollOnLastWin = InitialBankroll;
            MaxBankroll = InitialBankroll;
            MinBankroll = InitialBankroll;
            AverageBankroll = InitialBankroll;
            EnableCsvWriter = enableCsvWriter;
        }
        private bool _enableCsvWriter = true;
        public bool EnableCsvWriter {
            get {
                return EnableFileOutput && _enableCsvWriter;
            }
            set {
                _enableCsvWriter = value;
            }
        }

        /// <summary>
        /// What a winning bet on all the green cells pays, to 1. Defaults to American (17:1);
        /// the controller sets it from the GameSettings.
        /// </summary>
        public int GreenPayoutMultiplier { get; set; } = 17;

        protected int BetMultiplier { get; init; } = 2;
        protected long MaxBetPlayed { get; set; }

        protected int CurrentNumConsecutiveLosses { get; set; }
        protected int MaxNumConsecutiveLosses { get; set; }
        protected int CurrentNumConsecutiveWins { get; set; }
        protected int MaxNumConsecutiveWins { get; set; }

        protected long MaxAmountWon { get; set; }
        protected long MaxAmountLost { get; set; }

        protected long CurrentBet { get; set; }
        protected long InitialBankroll { get; init; }
        protected long CurrentBankroll { get; set; } = 0;
        protected long BankrollOnLastWin { get; set; }
        protected long MaxBankroll { get; set; }
        public long MinBankroll { get; set; }
        public long AverageBankroll { get; set; }
        protected GameCellColor SelectedColor { get; init; }
        protected long SpinWhenLostAllMoney { get; set; }
        protected long CurrentNumSpins { get; set; }
        protected bool IsInitalized { get; set; } = false;

        public virtual string GetFilepath() => GetOutputFilePath($"{GetMethodCompactName()}.txt");
        public virtual string GetCsvFilepath() => GetOutputFilePath($"{GetMethodCompactName()}-details.csv");

        protected StreamWriter? CsvWriter { get; set; }
        private readonly CsvLineBuilder _line = new CsvLineBuilder();
        public long SumPreviousBankrolls { get; protected set; }

        public override bool IsBankrupt => CurrentBankroll <= 0;
        public override bool IsObserver => false;

        public override void Reset() {
            base.Reset();
            CurrentNumSpins = 0;
            CurrentBet = MinimumBet;
            MaxBetPlayed = 0;
            CurrentBankroll = InitialBankroll;
            BankrollOnLastWin = InitialBankroll;
            MaxBankroll = InitialBankroll;
            MinBankroll = InitialBankroll;
            AverageBankroll = InitialBankroll;
            SumPreviousBankrolls = 0;
            MaxAmountLost = 0;
            MaxAmountWon = 0;
            SpinWhenLostAllMoney = 0;
            MaxNumConsecutiveLosses = 0;
            MaxNumConsecutiveWins = 0;
            CurrentNumConsecutiveWins = 0;
            CurrentNumConsecutiveLosses = 0;
        }

        public void Initalize() {
            if (!EnableFileOutput) { return; }

            IsInitalized = true;
            if (string.IsNullOrEmpty(GetCsvFilepath())) {
                throw new ArgumentException($"Cannot initalize martingale csv writer because the csv filepath is empty");
            }
            CsvWriter = CreateOutputFileWriter(GetCsvFilepath());
            CsvWriter.WriteLine("'spin number','spin value',bankroll,bet,'win or loss',payout");
        }
        public void WriteCsvLine(GameCell currentSpin, long startBankroll, long startBet, WinOrLoss winOrLoss, long payout) {
            if (!EnableCsvWriter) { return; }
            if (!IsInitalized) {
                Initalize();
            }
            _line.Append(CurrentNumSpins).Append(',')
                .Append(currentSpin.Text).Append(',')
                .Append(startBankroll).Append(',')
                .Append(startBet).Append(',')
                .Append(winOrLoss == WinOrLoss.Win ? "Win" : "Loss").Append(',')
                .Append(payout)
                .WriteLineTo(CsvWriter!);
        }

        public override void RecordSpin(GameCell cell) {
            if (StopWhenBankrupt && IsBankrupt) {
                // ignore the spin
                return;
            }

            CurrentNumSpins++;
            SumPreviousBankrolls += CurrentBankroll;

            long bet = CurrentBet < MaximumBet ? CurrentBet : MaximumBet;
            if (!AllowNegativeBankroll && (CurrentBankroll - bet) < 0) {
                bet = Math.Max(CurrentBankroll, 0);
            }

            long startBankroll = CurrentBankroll;
            // the change in bankroll for this spin: positive when the spin paid more than the bet
            long payout = GetNetResult(cell, bet);
            var winOrLoss = payout > 0 ? WinOrLoss.Win : WinOrLoss.Loss;
            CurrentBankroll += payout;

            if (winOrLoss == WinOrLoss.Win) {
                BankrollOnLastWin = CurrentBankroll;
                MaxAmountWon = payout > MaxAmountWon ? payout : MaxAmountWon;

                CurrentNumConsecutiveLosses = 0;
                CurrentNumConsecutiveWins++;
                MaxNumConsecutiveWins = MaxNumConsecutiveWins < CurrentNumConsecutiveWins ? CurrentNumConsecutiveWins : MaxNumConsecutiveWins;
            }
            else {
                MaxAmountLost = MaxAmountLost < -payout ? -payout : MaxAmountLost;

                CurrentNumConsecutiveWins = 0;
                CurrentNumConsecutiveLosses++;
                MaxNumConsecutiveLosses = MaxNumConsecutiveLosses < CurrentNumConsecutiveLosses ? CurrentNumConsecutiveLosses : MaxNumConsecutiveLosses;
            }

            if (SpinWhenLostAllMoney == 0 && CurrentBankroll <= 0) {
                SpinWhenLostAllMoney = CurrentNumSpins;
            }
            if (CurrentBankroll > MaxBankroll) {
                MaxBankroll = CurrentBankroll;
            }
            if (CurrentBankroll < MinBankroll) {
                MinBankroll = CurrentBankroll;
            }
            AverageBankroll = SumPreviousBankrolls / CurrentNumSpins;
            if (MaxBetPlayed < bet) {
                MaxBetPlayed = bet;
            }

            CurrentBet = GetNextBetAmount(winOrLoss, bet, InitialBankroll, startBankroll);

            WriteCsvLine(cell, startBankroll, bet, winOrLoss, payout);
        }

        /// <summary>
        /// Returns the change in bankroll for a spin with the given bet: the winnings when the
        /// bet wins, or a negative amount when it loses.
        /// </summary>
        protected virtual long GetNetResult(GameCell cell, long bet) =>
            cell.Color == SelectedColor ? GetPayoutForWin(bet) : -bet;

        protected virtual long GetPayoutForWin(long currentBet) => currentBet;

        protected virtual long GetNextBetAmount(WinOrLoss spinResult, long currentBet, long intialBankroll, long currentBankroll) =>
            spinResult switch {
                WinOrLoss.Win => MinimumBet,
                WinOrLoss.Loss => currentBet * BetMultiplier < MaximumBet ? currentBet * BetMultiplier : MaximumBet,
                _ => throw new ArgumentException(nameof(spinResult))
            };
        public virtual string GetMethodDisplayName() => "Martingale betting method";
        public virtual string GetMethodCompactName() => $"martingale-{SelectedColor}";

        // write the summary file now
        public override async Task GameCompleted() {
            if (!EnableFileOutput) { return; }

            using (var writer = new StreamWriter(GetFilepath(), append: false)) {
                await WriteTextSummaryToAsync(writer);
            }

            if (CsvWriter != null) {
                await CsvWriter.FlushAsync();
            }
        }

        protected override void Dispose(bool disposing) {
            if (disposing && CsvWriter is not null) {
                CsvWriter.Flush();
                CsvWriter.Dispose();
                CsvWriter = null;
            }
            base.Dispose(disposing);
        }

        public async Task WriteGameSummaryToAsync(StreamWriter writer) {
            await writer.WriteAsync($"{MinimumBet},");
            await writer.WriteAsync($"{MaxBetPlayed},");
            await writer.WriteAsync($"{InitialBankroll},");
            await writer.WriteAsync($"{CurrentBankroll},");
            await writer.WriteAsync($"{MaxBankroll},");
            await writer.WriteAsync($"{MinBankroll},");
            await writer.WriteAsync($"{AverageBankroll},");
            await writer.WriteAsync($"{MaxAmountWon},");
            await writer.WriteAsync($"{MaxAmountLost},");
            await writer.WriteAsync($"{MaxBetPlayed},");
            await writer.WriteAsync($"{MaxNumConsecutiveWins},");
            await writer.WriteAsync($"{MaxNumConsecutiveLosses},");
            await writer.WriteAsync($"{SpinWhenLostAllMoney}");
            await writer.WriteLineAsync(string.Empty);
        }

        public async Task WriteGameSummaryHeaderToAsync(StreamWriter writer) {
            await writer.WriteLineAsync("minimumBet,maximumBetPlayed,initialBankroll,endingBankroll,maxBankroll,minBankroll,averageBankroll,maxBetWon,maxBetLost,maxBetPlayed,maxNumConsecutiveWins,maxNumConsecutiveLosses,spinWhenGoneBust");
        }

        public async Task WriteTextSummaryToAsync(StreamWriter writer) {
            await writer.WriteLineAsync($"{GetMethodDisplayName()} - # spins: {CurrentNumSpins:N0} ".PadRight(60));
            await writer.WriteLineAsync($"  initial bet:                       ${MinimumBet:N0}");
            await writer.WriteLineAsync($"  max bet placed:                    ${MaxBetPlayed:N0}");
            await writer.WriteLineAsync($"  initial bankroll:                  ${InitialBankroll:N0}");
            await writer.WriteLineAsync($"  current bankroll:                  ${CurrentBankroll:N0}");
            await writer.WriteLineAsync($"  max bankroll:                      ${MaxBankroll:N0}");
            await writer.WriteLineAsync($"  min bankroll:                      ${MinBankroll:N0}");
            await writer.WriteLineAsync($"  average bankroll:                  ${AverageBankroll:N0}");
            await writer.WriteLineAsync($"  max payout:                        ${MaxAmountWon:N0}");
            await writer.WriteLineAsync($"  max bet lost:                      ${MaxAmountLost:N0}");
            await writer.WriteLineAsync($"  maximum bet played:                ${MaxBetPlayed:N0}");
            await writer.WriteLineAsync($"  maximum num consecutive wins:      {MaxNumConsecutiveWins:N0}");
            await writer.WriteLineAsync($"  maximum num consecutive losses:    {MaxNumConsecutiveLosses:N0}");
            await writer.WriteLineAsync($"  spin when went bankrupt:           {SpinWhenLostAllMoney:N0}");

            await writer.FlushAsync();
        }
    }
    public enum WinOrLoss {
        Win,
        Loss,
        NotSet
    }
}
