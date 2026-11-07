// Фаунария — модель данных (Core).
// Соответствует брифу: стихии, капли, мерж-лестница тиров 1–11, яйца, Чаммики, мета.
using System;
using System.Collections.Generic;

namespace Faunaria.Core
{
    /// <summary>Пять базовых стихий.</summary>
    public enum Element { Flame, Spring, Wind, Stone, Spark }

    /// <summary>Редкость Чаммика (определяется тиром лестницы 3/5/7/9/11).</summary>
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

    /// <summary>Лестница тиров мержа: 1–2 капли, 3/5/7/9/11 Чаммики, 4/6/8/10 яйца.</summary>
    public static class MergeRules
    {
        /// <summary>Тиры, на которых рождается Чаммик: 3 / 5 / 7 / 9 / 11 (5 видов на комбинацию).</summary>
        public static readonly int[] CreatureThresholds = { 3, 5, 7, 9, 11 };

        /// <summary>Максимальный тир: Чаммик 11 тира — Легендарный, дальше не соединяется.</summary>
        public const int MaxTier = 11;

        /// <summary>Максимум уровней вида от дубликатов (1 + 2 + 3 + 4 = 10 опыта до 5 уровня).</summary>
        public const int MaxSpeciesLevel = 5;

        /// <summary>Опыт за дубликат: тем больше, чем глубже тир вида.</summary>
        public static int DuplicateExpForTier(int tier)
        {
            if (tier >= 11) return 5;
            if (tier >= 9) return 4;
            if (tier >= 7) return 3;
            if (tier >= 5) return 2;
            return 1;
        }

        /// <summary>Редкость Чаммика по его тиру.</summary>
        public static Rarity RarityForTier(int tier)
        {
            if (tier >= 11) return Rarity.Legendary;
            if (tier >= 9) return Rarity.Epic;
            if (tier >= 7) return Rarity.Rare;
            if (tier >= 5) return Rarity.Uncommon;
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

    /// <summary>Узел на мерж-поле: капля (1–2), яйцо (4/6/8/10) или Чаммик (3/5/7/9/11).</summary>
    [Serializable]
    public class MergeNode
    {
        public DropKey Resource;
        public int Tier;        // тир лестницы 1..11
        public int MergeCount;  // сколько слияний сделано в этой цепочке
        public bool IsEgg;
        public int EggLevel;    // тир яйца (поле сохранено для совместимости со старыми сейвами)
        public bool IsChammik;
        public int ChammikLevel; // тир Чаммика (поле сохранено для совместимости со старыми сейвами)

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
