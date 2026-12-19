using System;
using UnityEngine;

namespace MeowMeow
{
    public readonly struct ItemBrokenInfo
    {
        public readonly ItemData Data;
        public readonly Vector3 Position;
        public readonly float ImpactSpeed;

        public ItemBrokenInfo(ItemData data, Vector3 position, float impactSpeed)
        {
            Data = data;
            Position = position;
            ImpactSpeed = impactSpeed;
        }
    }

    public readonly struct CatCaughtInfo
    {
        public readonly GameObject Owner;
        public readonly GameObject Cat;
        public readonly Vector3 Position;

        public CatCaughtInfo(GameObject owner, GameObject cat, Vector3 position)
        {
            Owner = owner;
            Cat = cat;
            Position = position;
        }
    }

    public readonly struct NoiseInfo
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly GameObject Source;

        public NoiseInfo(Vector3 position, float radius, GameObject source)
        {
            Position = position;
            Radius = radius;
            Source = source;
        }
    }

    public static class ChaosEvents
    {
        public static event Action<ItemBrokenInfo> ItemBroken;

        public static void RaiseItemBroken(ItemBrokenInfo info) => ItemBroken?.Invoke(info);

        public static event Action<CatCaughtInfo> CatCaught;

        public static void RaiseCatCaught(CatCaughtInfo info) => CatCaught?.Invoke(info);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ItemBroken = null;
            CatCaught = null;
        }
    }

    public static class NoiseBus
    {
        public static event Action<NoiseInfo> NoiseEmitted;

        public static void Emit(Vector3 position, float radius, GameObject source = null)
        {
            NoiseEmitted?.Invoke(new NoiseInfo(position, radius, source));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => NoiseEmitted = null;
    }
}
