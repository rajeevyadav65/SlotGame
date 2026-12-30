using System;
using SlotGame;

// Self-check for the game rules. Run with: dotnet run --project Tests
static class Program
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAILED: " + what);
    }

    // Raw rolls that land on each symbol, given weights 7:2, Cherry:6, Bell:4, BAR:3.
    const int Seven = 0, Cherry = 2, Bell = 8, Bar = 12;

    static SlotMachine Rigged(params int[] rolls)
    {
        int i = 0;
        return new SlotMachine(max => rolls[i++ % rolls.Length]);
    }

    static void Main()
    {
        var m = Rigged(Seven, Cherry, Bell);
        var r = m.Spin();
        Check(!r.IsWin && r.Payout == 0 && m.Credits == 490, "loss takes the stake");

        m = Rigged(Seven);
        r = m.Spin();
        Check(r.IsWin && r.Payout == 1000 && m.Credits == 1490, "triple seven pays 100x");

        m = Rigged(Bar, Bar, Bar, Cherry, Bell, Seven);
        r = m.Spin();
        Check(r.FreeSpinsAwarded == 5 && m.FreeSpins == 5 && m.Credits == 790, "triple BAR awards free spins");
        Check(!m.CanRaiseBet, "bet is locked during free spins");
        m.Spin();
        Check(m.FreeSpins == 4 && m.Credits == 790, "free spin costs nothing");

        m = Rigged(Seven, Cherry, Bell);
        while (m.Spin() != null) { }
        Check(m.Credits == 0 && !m.CanSpin, "cannot spin without credits");
        m.Reset();
        Check(m.Credits == SlotMachine.StartingCredits && m.CanSpin, "reset");

        m = Rigged(Seven, Cherry, Bell);
        m.RaiseBet();
        m.RaiseBet();
        Check(m.Bet == 100, "bet steps up to 100");
        for (int i = 0; i < 5; i++) m.Spin();
        Check(m.Credits == 0, "five 100 spins empty the bank");

        // Long-run return to player with a fixed seed.
        var rng = new Random(1234);
        m = new SlotMachine(rng.Next);
        long staked = 0, paid = 0, wins = 0;
        const int Spins = 3_000_000;
        for (int i = 0; i < Spins; i++)
        {
            if (!m.CanSpin) m.Reset();
            if (m.FreeSpins == 0) staked += m.Bet;
            r = m.Spin();
            paid += r.Payout;
            if (r.IsWin) wins++;
        }
        double rtp = (double)paid / staked, hit = (double)wins / Spins;
        Console.WriteLine($"RTP {rtp:P2}, hit rate {hit:P2}");
        Check(rtp > 0.93 && rtp < 0.98, "RTP near 95%");

        float previous = 0;
        for (int i = 0; i <= 900; i++)
        {
            float x = ReelMotion.Travelled(i / 1000f, 20);
            Check(x >= previous - 1e-4f && x <= 20.0001f, "reel never runs backwards before the bounce");
            previous = x;
        }
        Check(Math.Abs(previous - 20) < 1e-3f && ReelMotion.Travelled(1, 20) == 20, "reel lands on target");

        Console.WriteLine("All checks passed");
    }
}
