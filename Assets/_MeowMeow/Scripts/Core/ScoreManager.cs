using System;
using UnityEngine;

namespace MeowMeow
{
    public class ScoreManager : MonoBehaviour
    {
        [Min(1)]
        [SerializeField] int targetScore = 500;

        public int Score { get; private set; }
        public int TargetScore => targetScore;
        public bool TargetReached => Score >= targetScore;

        public event Action<int, int, ItemData> ScoreChanged;

        void OnEnable() => ChaosEvents.ItemBroken += OnItemBroken;
        void OnDisable() => ChaosEvents.ItemBroken -= OnItemBroken;

        void OnItemBroken(ItemBrokenInfo info)
        {
            if (info.Data == null) return;

            int gain = info.Data.Value;
            Score += gain;

            ScoreChanged?.Invoke(Score, gain, info.Data);
        }
    }
}
