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

    /// <summary>Лестница тиров мержа: яйца и вылупление Чаммиков на тирах 3/5/7/9/11.</summary>
    public static class MergeRules
    {
        /// <summary>Тиры, на которых рождается Чаммик: 3 / 5 / 7 / 9 / 11 (5 редкостей на комбинацию).</summary>
        public static readonly int[] CreatureThresholds = { 3, 5, 7, 9, 11 };

        /// <summary>Максимальный тир: Чаммик 11 тира — Легендарный, дальше не соединяется.</summary>
        public const int MaxTier = 11;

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

    /// <summary>Размер полного заряда в целых сотых долях тапа.</summary>
    public static class Balance
    {
        public const int TapsPerEgg = 50;
        public const int ChargeUnitsPerPortion = 100;
        public const int FullCharge = TapsPerEgg * ChargeUnitsPerPortion;
    }

    /// <summary>Узел на мерж-поле. SpeciesId заполняется при вылуплении Чаммика.</summary>
    [Serializable]
    public class MergeNode
    {
        public DropKey Resource;
        public int Tier; // 1–11
        public string SpeciesId;
        public bool NeedsHatching => IsChammik && string.IsNullOrEmpty(SpeciesId);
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
            IsEgg = IsEgg, EggLevel = EggLevel, IsChammik = IsChammik, ChammikLevel = ChammikLevel,
            SpeciesId = SpeciesId
        };
    }
}
