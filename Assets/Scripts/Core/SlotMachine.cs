using System;

namespace SlotGame
{
    /// <summary>Reel symbols. The order matches the sprite order on every reel strip.</summary>
    public enum SlotSymbol { Seven, Cherry, Bell, Bar }

    /// <summary>Outcome of a single spin.</summary>
    public sealed class SpinResult
    {
        public SlotSymbol[] Reels;
        public int Payout;
        public int FreeSpinsAwarded;

        public bool IsWin => Reels[0] == Reels[1] && Reels[1] == Reels[2];
    }

    /// <summary>
    /// Rules, money and RNG. Has no Unity dependency, so it can be tested on its own.
    /// The outcome is decided here before the reels move; the animation only displays it.
    /// </summary>
    public sealed class SlotMachine
    {
        public const int ReelCount = 3;
        public const int StartingCredits = 500;
        public const int FreeSpinsPerBarWin = 5;

        private static readonly int[] Bets = { 10, 50, 100 };

        // Indexed by SlotSymbol. Each reel draws independently with these weights (total 15).
        // Together with the multipliers this returns about 95% of stakes over the long run.
        private static readonly int[] Weights = { 2, 6, 4, 3 };
        private static readonly int[] Multipliers = { 100, 3, 13, 30 };

        private readonly Func<int, int> nextInt;
        private int betIndex;

        public int Credits { get; private set; }
        public int FreeSpins { get; private set; }
        public int Bet => Bets[betIndex];

        /// <summary>The bet is locked during free spins, so they pay at the stake that won them.</summary>
        public bool CanRaiseBet => FreeSpins == 0 && betIndex < Bets.Length - 1 && Bets[betIndex + 1] <= Credits;
        public bool CanLowerBet => FreeSpins == 0 && betIndex > 0;
        public bool CanSpin => FreeSpins > 0 || Credits >= Bet;

        /// <param name="nextInt">Returns a value in [0, max). Defaults to a randomly seeded System.Random.</param>
        public SlotMachine(Func<int, int> nextInt = null)
        {
            this.nextInt = nextInt ?? new Random(Guid.NewGuid().GetHashCode()).Next;
            Reset();
        }

        public static int MultiplierFor(SlotSymbol symbol) => Multipliers[(int)symbol];

        public void Reset()
        {
            Credits = StartingCredits;
            FreeSpins = 0;
            betIndex = 0;
        }

        public void RaiseBet() { if (CanRaiseBet) betIndex++; }

        public void LowerBet() { if (CanLowerBet) betIndex--; }

        /// <summary>Takes the stake, rolls the reels and pays out. Returns null if the player cannot afford it.</summary>
        public SpinResult Spin()
        {
            if (!CanSpin) return null;

            if (FreeSpins > 0) FreeSpins--;
            else Credits -= Bet;

            var result = new SpinResult { Reels = new SlotSymbol[ReelCount] };
            for (int i = 0; i < ReelCount; i++) result.Reels[i] = RollSymbol();

            if (result.IsWin)
            {
                result.Payout = Bet * MultiplierFor(result.Reels[0]);
                result.FreeSpinsAwarded = result.Reels[0] == SlotSymbol.Bar ? FreeSpinsPerBarWin : 0;
                Credits += result.Payout;
                FreeSpins += result.FreeSpinsAwarded;
            }

            // Drop to a stake the player can still afford.
            while (!CanSpin && betIndex > 0) betIndex--;
            return result;
        }

        private SlotSymbol RollSymbol()
        {
            int total = 0;
            foreach (int weight in Weights) total += weight;

            int roll = nextInt(total);
            int symbol = 0;
            while (roll >= Weights[symbol]) roll -= Weights[symbol++];
            return (SlotSymbol)symbol;
        }
    }
}
