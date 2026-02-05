using System;

using Beebyte.Obfuscator;
using UnityEngine.Scripting;

namespace SkyDuet.Core.Game
{
    [DoNotObfuscate]
    [Preserve]
    public class ScoreService
    {
        private const int ScorePerCoin = 20; // 1 coin per 20 score
        public event Action<int> OnScoreChanged;
        public event Action<int> OnMoneyChanged;
        public int Score { get; private set; }
        public int Money { get; private set; }
        // Accumulates leftover score towards the next coin (1 coin per ScorePerCoin score)
        private int _scoreToCoinRemainder = 0;

        public void Reset()
        {
            _scoreToCoinRemainder = 0;
            SetScore(0);
            SetMoney(0);
        }

        public void Add(int delta)
        {
            SetScore(Score + delta);
        }

        public void SetScore(int value)
        {
            if (Score == value) return;

            // Calculate delta for coin conversion only on score increases
            int previous = Score;
            Score = value;
            OnScoreChanged?.Invoke(Score);

            if (Score > previous)
            {
                int delta = Score - previous;
                _scoreToCoinRemainder += delta;
                if (_scoreToCoinRemainder >= ScorePerCoin)
                {
                    int coins = _scoreToCoinRemainder / ScorePerCoin; // 1 coin per ScorePerCoin score
                    _scoreToCoinRemainder = _scoreToCoinRemainder % ScorePerCoin;
                    if (coins > 0) AddMoney(coins);
                }
            }
        }

        public void AddMoney(int delta)
        {
            SetMoney(Money + delta);
        }

        public void SetMoney(int value)
        {
            if (Money == value) return;
            Money = value;
            OnMoneyChanged?.Invoke(Money);
        }
    }
}
