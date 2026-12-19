using System;
using UnityEngine;

namespace MeowMeow
{
    public class CatChaosTracker : MonoBehaviour
    {
        public int ChaosSinceLastCaught { get; private set; }
        public bool IsGuilty => ChaosSinceLastCaught > 0;

        public event Action<bool> GuiltChanged;

        void OnEnable()
        {
            ChaosEvents.ItemBroken += OnItemBroken;
            ChaosEvents.CatCaught += OnCatCaught;
        }

        void OnDisable()
        {
            ChaosEvents.ItemBroken -= OnItemBroken;
            ChaosEvents.CatCaught -= OnCatCaught;
        }

        void OnItemBroken(ItemBrokenInfo info)
        {
            ChaosSinceLastCaught++;
            if (ChaosSinceLastCaught == 1) GuiltChanged?.Invoke(true);
        }

        void OnCatCaught(CatCaughtInfo info)
        {
            bool wasGuilty = IsGuilty;
            ChaosSinceLastCaught = 0;
            if (wasGuilty) GuiltChanged?.Invoke(false);
        }
    }
}
