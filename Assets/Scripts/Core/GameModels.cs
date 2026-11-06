// Фаунария — модель данных (Core).
// Соответствует брифу: стихии, капли, мерж с порогами 3/5/8/10, Чаммики, яйца, мета.
using System;
using System.Collections.Generic;

namespace Faunaria.Core
{
    /// <summary>Пять базовых стихий.</summary>
    public enum Element { Flame, Spring, Wind, Stone, Spark }

    /// <summary>Редкость Чаммика (определяется порогом мержа).</summary>
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    /// <summary>Пара стихий, образующая гибрид (порядок нормализован).</summary>
    [Serializable]
    public struct HybridKey : IEquatable<HybridKey>
    {
        public Element First;
        public Element Second;

        public HybridKey(Element a, Element b)
        {
            if ((int)a < (int)b) { First = a; Second = b; }
            else { First = b; Second = a; }
        }

        public bool Equals(HybridKey other) => First == other.First && Second == other.Second;
        public override bool Equals(object obj) => obj is HybridKey k && Equals(k);
        public override int GetHashCode() => ((int)First * 397) ^ (int)Second;
        public override string ToString() => First + "+" + Second;
    }

    /// <summary>Ресурс-«капля»: чистая стихия или гибрид пары.</summary>
    [Serializable]
    public struct DropKey : IEquatable<DropKey>
    {
        public Element Element;     // актуально, если IsHybrid == false
        public bool IsHybrid;
        public HybridKey Hybrid;    // актуально, если IsHybrid == true

        public static DropKey Pure(Element e) => new DropKey { Element = e, IsHybrid = false };
        public static DropKey Of(Element a, Element b) => new DropKey { IsHybrid = true, Hybrid = new HybridKey(a, b) };

        public bool Equals(DropKey other) =>
            IsHybrid == other.IsHybrid && (IsHybrid ? Hybrid.Equals(other.Hybrid) : Element == other.Element);
        public override bool Equals(object obj) => obj is DropKey d && Equals(d);
        public override int GetHashCode() => IsHybrid ? Hybrid.GetHashCode() ^ 0x1000 : (int)Element;
        public override string ToString() => IsHybrid ? Hybrid.ToString() : Element.ToString();
    }

    /// <summary>Пороги рождения Чаммиков (фикс: 3, 5, 8, 10 мержей).</summary>
    public static class MergeRules
    {
        public static readonly int[] CreatureThresholds = { 3, 5, 8, 10 };

        /// <summary>Максимум очков опыта за дубликат (1 + 2 + 3 + 4 = 10 до уровня 5).</summary>
        public const int MaxSpeciesLevel = 5;

        /// <summary>Опыт за дубликат: равен индексу порога (1..4).</summary>
        public static int DuplicateExpForMerge(int mergeCount)
        {
            if (mergeCount >= 10) return 4;
            if (mergeCount >= 8) return 3;
            if (mergeCount >= 5) return 2;
            return 1;
        }

        public static Rarity RarityForMerge(int mergeCount)
        {
            if (mergeCount >= 10) return Rarity.Epic;
            if (mergeCount >= 8) return Rarity.Rare;
            if (mergeCount >= 5) return Rarity.Uncommon;
            return Rarity.Common;
        }
    }

    /// <summary>Константы баланса (проверены симуляцией 1000 сессий).</summary>
    public static class Balance
    {
        public const int PortionsPerDrop = 50;
        public const float SlowdownPerDrop = 0.02f;
        public const float HybridChance = 0.15f;
        public const float SplitPrimary = 0.60f;

        // Мини-события.
        public const float MiniEventIntervalSeconds = 25f;
        public const float BombChance = 0.5f;
        public const float ScalePenaltyFraction = 0.10f;

        // Очки сброса.
        public const int ResetPointsPerMerge = 1;
        public const int ResetPointsPerChammik = 5;
        public const int ResetPointsPerEpic = 25;

        // Оффлайн-жатва: 1 капля за 10 сек активной игры * rate.
        public const double OfflineDropIntervalMs = 10000.0;
    }

    /// <summary>Узел на мерж-поле: капля, форма, яйцо или Чаммик.</summary>
    [Serializable]
    public class MergeNode
    {
        public DropKey Resource;
        public int Tier;        // уровень цепочки (1 = капля, 2 = форма, 3 = яйцо...)
        public int MergeCount;  // сколько слияний сделано в этой цепочке
        public bool IsEgg;
        public int EggLevel;    // 3/5/8/10 — уровень Чаммика, который вылупится
        public bool IsChammik;
        public int ChammikLevel; // 3/5/8/10

        public MergeNode(DropKey resource, int tier, int mergeCount)
        {
            Resource = resource; Tier = tier; MergeCount = mergeCount;
        }

        public static MergeNode Egg(DropKey resource, int tier, int mergeCount, int eggLevel)
        {
            return new MergeNode(resource, tier, mergeCount) { IsEgg = true, EggLevel = eggLevel };
        }

        public static MergeNode Chammik(DropKey resource, int tier, int mergeCount, int chammikLevel)
        {
            return new MergeNode(resource, tier, mergeCount) { IsChammik = true, ChammikLevel = chammikLevel };
        }

        public MergeNode Clone() => new MergeNode(Resource, Tier, MergeCount)
        {
            IsEgg = IsEgg, EggLevel = EggLevel, IsChammik = IsChammik, ChammikLevel = ChammikLevel
        };
    }
}
