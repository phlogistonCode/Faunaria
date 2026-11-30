// Фаунария — игровые правила (Core). Чистая логика без Unity-зависимостей.
// Соответствует брифу: тап-шкала с гибридами, мерж с порогами и яйцами, сброс/мета.
using System;
using System.Collections.Generic;
using System.Linq;
using Faunaria.Data;

namespace Faunaria.Core
{
    /// <summary>Результат тапа по стихии.</summary>
    public enum TapResult { Progressed, DropGained }

    [Serializable]
    public class ElementIntEntry
    {
        public Element Key;
        public int Value;
    }

    /// <summary>Сериализуемая пара «ресурс — число» для JsonUtility.</summary>
    [Serializable]
    public class DropIntEntry
    {
        public DropKey Key;
        public int Value;
    }

    /// <summary>Сериализуемая пара «ключ улучшения — уровень» для JsonUtility.</summary>
    [Serializable]
    public class StringIntEntry
    {
        public string Key;
        public int Value;
    }

    /// <summary>Состояние тап-экрана.</summary>
    [Serializable]
    public class TapState
    {
        // JsonUtility не поддерживает Dictionary. Рабочие словари намеренно
        // не сериализуются: перед сохранением они копируются в списки ниже,
        // после загрузки — восстанавливаются из них.
        [NonSerialized] public Dictionary<Element, int> Scales = new Dictionary<Element, int>();
        [NonSerialized] public Dictionary<DropKey, int> Drops = new Dictionary<DropKey, int>();
        public List<ElementIntEntry> ScalesList = new List<ElementIntEntry>();
        public List<DropIntEntry> DropsList = new List<DropIntEntry>();
        public int TotalDrops;
        public List<Element> UnlockedElements = new List<Element> { Element.Flame };

        public int GetScale(Element e) => Scales.TryGetValue(e, out var v) ? v : 0;
        public void SetScale(Element e, int v) => Scales[e] = v;

        public void PrepareForSave()
        {
            ScalesList = new List<ElementIntEntry>();
            foreach (var pair in Scales)
                ScalesList.Add(new ElementIntEntry { Key = pair.Key, Value = pair.Value });

            DropsList = new List<DropIntEntry>();
            foreach (var pair in Drops)
                DropsList.Add(new DropIntEntry { Key = pair.Key, Value = pair.Value });
        }

        public void RestoreAfterLoad()
        {
            if (Scales == null) Scales = new Dictionary<Element, int>();
            else Scales.Clear();
            if (Drops == null) Drops = new Dictionary<DropKey, int>();
            else Drops.Clear();

            if (ScalesList != null)
                foreach (var pair in ScalesList)
                    if (pair != null) Scales[pair.Key] = pair.Value;
            if (DropsList != null)
                foreach (var pair in DropsList)
                    if (pair != null && pair.Value > 0) Drops[pair.Key] = pair.Value;

            if (UnlockedElements == null || UnlockedElements.Count == 0)
                UnlockedElements = new List<Element> { Element.Flame };
        }
    }

    /// <summary>Счётчик слияний одной комбинации стихий (JsonUtility не сериализует Dictionary).</summary>
    [Serializable]
    public class MergeCounter
    {
        public string Key;
        public int Count;
    }

    /// <summary>Состояние мерж-поля. Cells: список пар (x,y,node) для обхода бага JsonUtility с null в массивах.</summary>
    [Serializable]
    public class MergeState
    {
        public int Width = 2;
        public int Height = 2;
        public int UnlockedCells = 4;
        public int BestHatchedTier;
        public MergeNode Reserve;

        public bool IsPlayable(int x, int y) =>
            x >= 0 && x < Width && y >= 0 && y < Height && y * Width + x < UnlockedCells;
        public List<MergeNode> CellsList = new List<MergeNode>();
        /// <summary>Всего слияний (статистика и очки сброса).</summary>
        public int TotalMerges;
        /// <summary>Счётчики слияний по комбинациям стихий. JsonUtility не сериализует Dictionary.</summary>
        public List<MergeCounter> MergeCounters = new List<MergeCounter>();

        static string CounterKey(DropKey resource) =>
            resource.IsHybrid ? "h:" + resource.Hybrid : "p:" + resource.Element;

        /// <summary>Сколько слияний сделано именно для этой комбинации.</summary>
        public int MergesOf(DropKey resource)
        {
            if (MergeCounters == null) MergeCounters = new List<MergeCounter>();
            string key = CounterKey(resource);
            foreach (var c in MergeCounters) if (c.Key == key) return c.Count;
            return 0;
        }

        /// <summary>Учесть одно слияние комбинации и вернуть новый счётчик.</summary>
        public int AddMerge(DropKey resource)
        {
            if (MergeCounters == null) MergeCounters = new List<MergeCounter>();
            string key = CounterKey(resource);
            foreach (var c in MergeCounters)
                if (c.Key == key) { c.Count++; return c.Count; }
            MergeCounters.Add(new MergeCounter { Key = key, Count = 1 });
            return 1;
        }

        [NonSerialized] private MergeNode[] _cells;

        public MergeNode[] Cells
        {
            get
            {
                if (Width <= 0) Width = 2;
                if (Height <= 0) Height = Width;
                if (CellsList == null) CellsList = new List<MergeNode>();
                if (_cells == null || _cells.Length != Width * Height)
                {
                    _cells = new MergeNode[Width * Height];
                    // JsonUtility восстанавливает null внутри списка как пустой объект.
                    // Tier=0 — пустая ячейка, в том числе в старых сохранениях.
                    if (CellsList != null)
                        for (int i = 0; i < Math.Min(CellsList.Count, _cells.Length); i++)
                            if (CellsList[i] != null && CellsList[i].Tier > 0)
                                _cells[i] = CellsList[i];
                }
                return _cells;
            }
        }

        public MergeNode Cell(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return null;
            return Cells[y * Width + x];
        }

        public void SetCell(int x, int y, MergeNode n)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            Cells[y * Width + x] = n;
            SyncList();
        }

        void SyncList()
        {
            CellsList.Clear();
            for (int i = 0; i < Cells.Length; i++)
                CellsList.Add(Cells[i]);
        }

        public void Expand(int capacity)
        {
            if (capacity <= UnlockedCells) return;
            var oldCells = Cells;
            int oldWidth = Width;
            int oldHeight = Height;
            UnlockedCells = capacity;
            Width = capacity <= 4 ? 2 : 3;
            Height = (capacity + Width - 1) / Width;
            _cells = new MergeNode[Width * Height];
            for (int y = 0; y < oldHeight; y++)
                for (int x = 0; x < oldWidth; x++)
                    _cells[y * Width + x] = oldCells[y * oldWidth + x];
            SyncList();
        }
    }

    /// <summary>Мета-прогрессия (после сброса).</summary>
    [Serializable]
    public class MetaState
    {
        public int ResetPoints;
        public int TotalResets;
        public int SpentPoints;
        [NonSerialized] public Dictionary<string, int> Nodes = new Dictionary<string, int>();
        public List<StringIntEntry> NodesList = new List<StringIntEntry>();

        public int Level(string key) => Nodes != null && Nodes.TryGetValue(key, out var v) ? v : 0;

        public void PrepareForSave()
        {
            NodesList = new List<StringIntEntry>();
            foreach (var pair in Nodes)
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    NodesList.Add(new StringIntEntry { Key = pair.Key, Value = pair.Value });
        }

        public void RestoreAfterLoad()
        {
            if (Nodes == null) Nodes = new Dictionary<string, int>();
            else Nodes.Clear();
            if (NodesList == null) return;
            foreach (var pair in NodesList)
                if (pair != null && !string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    Nodes[pair.Key] = pair.Value;
        }

        // Ключи узлов (активная линия).
        public const string TapSpeed = "tap_speed";
        public const string TapPower = "tap_power";
        // Пассивная линия.
        public const string OfflineRate = "offline_rate";
        public const string AutoTap = "auto_tap";
        // Линия синтеза.
        public const string FieldSize = "field_size";
        // Ветка стихий.
        public const string UnlockElement2 = "unlock_element_2";
        public const string UnlockElement3 = "unlock_element_3";
        public const string UnlockElement4 = "unlock_element_4";
        public const string UnlockElement5 = "unlock_element_5";
    }

    /// <summary>Описание узла мета-дерева.</summary>
    public class MetaNodeDef
    {
        public string Key;
        public string Title;
        public string Description;
        public string Line;        // active / passive / synth / elements
        public int MaxLevel;
        public int CostPerLevel;
    }

    /// <summary>Статичное описание мета-дерева (3 линии + ветка стихий).</summary>
    public static class MetaTree
    {
        public static readonly MetaNodeDef[] Nodes =
        {
            new MetaNodeDef { Key = MetaState.TapSpeed, Title = "Скорость заряда", Description = "+15% заряда за ранг", Line = "active", MaxLevel = 3, CostPerLevel = 1 },
            new MetaNodeDef { Key = MetaState.TapPower, Title = "Сила тапа", Description = "+10% заряда за ранг", Line = "active", MaxLevel = 3, CostPerLevel = 2 },

            new MetaNodeDef { Key = MetaState.OfflineRate, Title = "Скорость оффлайна", Description = "Яйца Пламени за время вне игры, до двух часов", Line = "passive", MaxLevel = 3, CostPerLevel = 2 },
            new MetaNodeDef { Key = MetaState.AutoTap, Title = "Смотритель", Description = "Пассивно заряжает круг Пламени", Line = "passive", MaxLevel = 3, CostPerLevel = 3 },

            new MetaNodeDef { Key = MetaState.FieldSize, Title = "Размер поля", Description = "+2 клетки на поле за ранг", Line = "synth", MaxLevel = 3, CostPerLevel = 1 },

            new MetaNodeDef { Key = MetaState.UnlockElement2, Title = "Стихия: Вода", Description = "Открывает круг Воды", Line = "elements", MaxLevel = 1, CostPerLevel = 1 },
            new MetaNodeDef { Key = MetaState.UnlockElement3, Title = "Стихия: Ветер", Description = "Открывает круг Ветра", Line = "elements", MaxLevel = 1, CostPerLevel = 2 },
            new MetaNodeDef { Key = MetaState.UnlockElement4, Title = "Стихия: Камень", Description = "Открывает круг Камня", Line = "elements", MaxLevel = 1, CostPerLevel = 3 },
            new MetaNodeDef { Key = MetaState.UnlockElement5, Title = "Стихия: Молния", Description = "Открывает круг Молнии", Line = "elements", MaxLevel = 1, CostPerLevel = 4 },
        };

        public static MetaNodeDef Find(string key) => Nodes.FirstOrDefault(n => n.Key == key);
    }

    public static class TapLogic
    {
        public static void GrantEggs(TapState state, DropKey resource, int count)
        {
            int current = state.Drops.TryGetValue(resource, out var have) ? have : 0;
            state.Drops[resource] = current + count;
            state.TotalDrops += count;
        }

        public static TapResult Tap(TapState state, Element element, int gain, bool automatic = false)
        {
            if (!state.UnlockedElements.Contains(element)) return TapResult.Progressed;

            int charge = state.GetScale(element);
            if (state.UnlockedElements.Count == 1 && charge + gain >= Balance.FullCharge)
            {
                state.SetScale(element, charge + gain - Balance.FullCharge);
                GrantEggs(state, DropKey.Pure(element), 1);
                return TapResult.DropGained;
            }
            if (!automatic && charge >= Balance.FullCharge)
            {
                state.SetScale(element, 0);
                GrantEggs(state, DropKey.Pure(element), 1);
                return TapResult.DropGained;
            }
            state.SetScale(element, Math.Min(Balance.FullCharge, charge + gain));
            return TapResult.Progressed;
        }

        public static bool Combine(TapState state, Element first, Element second)
        {
            if (first == second || !state.UnlockedElements.Contains(first) ||
                !state.UnlockedElements.Contains(second) || state.GetScale(first) < Balance.FullCharge ||
                state.GetScale(second) < Balance.FullCharge) return false;

            state.SetScale(first, 0);
            state.SetScale(second, 0);
            GrantEggs(state, DropKey.Of(first, second), 1);
            return true;
        }
    }

    /// <summary>Лестница тиров и совместимость яиц и Чаммиков.</summary>
    public static class BirthLogic
    {
        /// <summary>Нечётные тиры 3..11 — Чаммики.</summary>
        public static bool IsChammikTier(int tier) => tier >= 3 && (tier & 1) == 1;

        /// <summary>Тиры 1, 2 и чётные тиры от 4 — яйца для слияния.</summary>
        public static bool IsEggTier(int tier) => tier <= 2 || (tier & 1) == 0;

        /// <summary>Узел нужного типа для тира лестницы.</summary>
        public static MergeNode NodeForTier(DropKey resource, int tier, int mergeCount)
        {
            if (IsChammikTier(tier)) return MergeNode.Chammik(resource, tier, mergeCount, tier);
            if (IsEggTier(tier)) return MergeNode.Egg(resource, tier, mergeCount, tier);
            return new MergeNode(resource, tier, mergeCount);
        }

        /// <summary>Совместимость двух узлов для обычного слияния (общая для логики и UI).</summary>
        public static bool CanMerge(MergeNode a, MergeNode b)
        {
            if (a == null || b == null) return false;
            if (a.Tier != b.Tier || a.NeedsHatching || b.NeedsHatching) return false;
            if (a.IsEgg != b.IsEgg || a.IsChammik != b.IsChammik) return false;
            if (a.IsEgg && a.EggLevel != b.EggLevel) return false;
            if (a.IsChammik && a.ChammikLevel != b.ChammikLevel) return false;
            if (a.IsChammik && a.Tier >= MergeRules.MaxTier) return false; // 11 тир — предел
            return true;
        }

        /// <summary>Смешение: разные чистые Чаммики одного тира дают гибридное яйцо.</summary>
        public static bool CanMix(MergeNode a, MergeNode b)
        {
            if (!CanMerge(a, b)) return false;
            if (!a.IsChammik || !b.IsChammik) return false;
            if (a.Resource.Equals(b.Resource)) return false;
            if (a.Resource.IsHybrid || b.Resource.IsHybrid) return false;
            return true;
        }

    }

    public class MergeLogic
    {
        /// <summary>
        /// Два узла одного тира и типа превращаются в узел тира +1. Тип
        /// результата задаётся лестницей: 1–2 капли, 3/5/7/9/11 Чаммики,
        /// 4/6/8/10 яйца. Разные чистые Чаммики одного тира дают гибридное
        /// яйцо (смешение стихий); прочие разные комбинации не мержатся.
        /// Чаммик 11 тира — предел, дальше не соединяется.
        /// </summary>
        public MergeNode Merge(MergeState state, int fromX, int fromY, int toX, int toY)
        {
            if (state == null || !state.IsPlayable(fromX, fromY) || !state.IsPlayable(toX, toY))
                return null;

            var from = state.Cell(fromX, fromY);
            var to = state.Cell(toX, toY);
            if (from == null || to == null) return null;
            if (fromX == toX && fromY == toY) return null;

            bool mixed = !from.Resource.Equals(to.Resource);
            if (!(mixed ? BirthLogic.CanMix(from, to) : BirthLogic.CanMerge(from, to))) return null;

            int nextTier = from.Tier + 1;
            int mergedCount = Math.Max(from.MergeCount, to.MergeCount) + 1;
            DropKey resource = mixed ? DropKey.Of(from.Resource.Element, to.Resource.Element) : from.Resource;

            state.TotalMerges++;
            var merged = BirthLogic.NodeForTier(resource, nextTier, mergedCount);
            state.SetCell(fromX, fromY, null);
            state.SetCell(toX, toY, merged);
            return merged;
        }

        /// <summary>Выкладка капли (тир 1) на свободную клетку.</summary>
        public bool PlaceDrop(MergeState state, DropKey resource, int x, int y)
        {
            if (!state.IsPlayable(x, y) || state.Cell(x, y) != null) return false;
            state.SetCell(x, y, BirthLogic.NodeForTier(resource, 1, 1));
            return true;
        }
    }

    /// <summary>
    /// Миграция сейвов старой каденции (виды на порогах 3/5/8/10) на лестницу
    /// тиров 3/5/7/9/11: 8→7 и 10→9 с сохранением редкости, а узлы поля
    /// приводятся к типу, который диктует их тир. Чистая логика без Unity,
    /// вызывается из GameController.Load(). Идемпотентно.
    /// </summary>
    public static class SaveMigration
    {
        public static void Migrate(PlayerProgress progress)
        {
            if (progress == null) return;
            if (progress.Merge == null) progress.Merge = new MergeState();
            if (progress.DiscoveredChammikIds == null) progress.DiscoveredChammikIds = new List<string>();
            if (progress.Species == null) progress.Species = new List<SpeciesProgress>();

            for (int i = 0; i < progress.DiscoveredChammikIds.Count; i++)
            {
                string id = progress.DiscoveredChammikIds[i];
                string mapped = MapLegacySpeciesId(id);
                if (mapped != id && ChammikCatalog.ById(mapped) != null)
                    progress.DiscoveredChammikIds[i] = mapped;
            }

            for (int i = 0; i < progress.Species.Count; i++)
            {
                var sp = progress.Species[i];
                string mapped = MapLegacySpeciesId(sp.Id);
                if (mapped == sp.Id || ChammikCatalog.ById(mapped) == null) continue;
                var existing = progress.Species.Find(s => s != sp && s.Id == mapped);
                if (existing != null)
                {
                    existing.Exp += sp.Exp;
                    existing.Level = Math.Max(existing.Level, sp.Level);
                    progress.Species.RemoveAt(i--);
                }
                else sp.Id = mapped;
            }

            var field = progress.Merge;
            if (progress.SaveVersion == 0)
            {
                bool hasRun = field.TotalMerges > 0 || field.Cells.Any(node => node != null);
                if (hasRun)
                    field.UnlockedCells = field.Width * field.Height;
                else
                    progress.Merge = field = new MergeState();

                foreach (var element in progress.Tap.Scales.Keys.ToArray())
                    progress.Tap.SetScale(element, Math.Max(0, Math.Min(49, progress.Tap.GetScale(element))) * Balance.ChargeUnitsPerPortion);

                for (int y = 0; y < field.Height; y++)
                    for (int x = 0; x < field.Width; x++)
                    {
                        var oldNode = field.Cell(x, y);
                        if (oldNode == null || !BirthLogic.IsChammikTier(oldNode.Tier)) continue;
                        var id = ChammikCatalog.SpeciesId(oldNode.Resource, oldNode.Tier);
                        if (!progress.DiscoveredChammikIds.Contains(id)) continue;
                        oldNode.SpeciesId = id;
                        field.BestHatchedTier = Math.Max(field.BestHatchedTier, oldNode.Tier);
                    }

                int refund = 0;
                foreach (string key in new[] { "mini_event_freq", "hybrid_chance_up", "offline_cap", "hybrid_merge_up", "threshold_minus" })
                {
                    int rank = progress.Meta.Level(key);
                    if (rank == 0) continue;
                    int rate = key == "offline_cap" ? 1 : 2;
                    refund += rate * rank * (rank + 1) / 2;
                    progress.Meta.Nodes.Remove(key);
                }
                foreach (var upgrade in MetaTree.Nodes)
                {
                    int rank = progress.Meta.Level(upgrade.Key);
                    if (rank <= upgrade.MaxLevel) continue;
                    int oldCost = upgrade.Key == MetaState.OfflineRate ? 1 : upgrade.CostPerLevel;
                    refund += oldCost * (rank - upgrade.MaxLevel) * (rank + upgrade.MaxLevel + 1) / 2;
                    progress.Meta.Nodes[upgrade.Key] = upgrade.MaxLevel;
                }
                progress.Meta.ResetPoints += refund;
                progress.Meta.SpentPoints = Math.Max(0, progress.Meta.SpentPoints - refund);
                progress.SaveVersion = 1;
            }

            // В старой модели Чаммик мог оказаться на чётном тире, а капля — на тире 2.
            // Приводим тип узла к лестнице, сохраняя ресурс и счётчик слияний.
            for (int y = 0; y < progress.Merge.Height; y++)
                for (int x = 0; x < progress.Merge.Width; x++)
                {
                    var n = progress.Merge.Cell(x, y);
                    if (n == null || n.Tier <= 0) continue;
                    var fixedNode = BirthLogic.NodeForTier(n.Resource, n.Tier, n.MergeCount);
                    if (fixedNode.IsChammik == n.IsChammik && fixedNode.IsEgg == n.IsEgg &&
                        fixedNode.ChammikLevel == n.ChammikLevel && fixedNode.EggLevel == n.EggLevel) continue;
                    fixedNode.SpeciesId = n.SpeciesId;
                    progress.Merge.SetCell(x, y, fixedNode);
                }
        }

        public static string MapLegacySpeciesId(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            if (id.EndsWith("_8", StringComparison.Ordinal)) return id.Substring(0, id.Length - 2) + "_7";
            if (id.EndsWith("_10", StringComparison.Ordinal)) return id.Substring(0, id.Length - 3) + "_9";
            return id;
        }
    }
}
