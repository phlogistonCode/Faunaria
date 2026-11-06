// Фаунария — игровые правила (Core). Чистая логика без Unity-зависимостей.
// Соответствует брифу: тап-шкала с гибридами, мерж с порогами и яйцами, сброс/мета.
using System;
using System.Collections.Generic;
using System.Linq;
using Faunaria.Data;

namespace Faunaria.Core
{
    /// <summary>Результат тапа по стихии.</summary>
    public enum TapResult { Progressed, DropGained, BombHit, SequenceCompleted, SequenceFailed }

    /// <summary>Судьба родившегося Чаммика (выбор игрока).</summary>
    public enum ChammikFate { Collect, Continue }

    /// <summary>Мини-событие «Верная последовательность».</summary>
    [Serializable]
    public class SequenceEvent
    {
        public List<Element> Pattern = new List<Element>();
        public int Progress;
    }

    /// <summary>Состояние тап-экрана.</summary>
    [Serializable]
    public class TapState
    {
        public Dictionary<Element, int> Scales = new Dictionary<Element, int>();
        public Dictionary<DropKey, int> Drops = new Dictionary<DropKey, int>();
        public int TotalDrops;
        public List<Element> ActiveElements = new List<Element> { Element.Flame };
        public List<Element> UnlockedElements = new List<Element> { Element.Flame };
        public float SlowdownFactor = 1f;
        public SequenceEvent SequenceEvent;
        public List<Element> Bombs = new List<Element>();
        public float MiniEventTimer;

        public int GetScale(Element e) => Scales.TryGetValue(e, out var v) ? v : 0;
        public void SetScale(Element e, int v) => Scales[e] = v;
    }

    /// <summary>Состояние мерж-поля. Cells: список пар (x,y,node) для обхода бага JsonUtility с null в массивах.</summary>
    [Serializable]
    public class MergeState
    {
        public int Width = 4;
        public int Height = 4;
        public List<MergeNode> CellsList = new List<MergeNode>();
        public int TotalMerges;
        public HashSet<string> CompletedThresholds = new HashSet<string>();

        [NonSerialized] private MergeNode[] _cells;

        public MergeNode[] Cells
        {
            get
            {
                if (Width <= 0) Width = 4;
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

        public void Resize(int size)
        {
            size = Math.Max(1, size);
            var old = Cells; int oldW = Width;
            Width = Height = size;
            _cells = new MergeNode[size * size];
            for (int y = 0; y < Math.Min(size, old.Length / oldW); y++)
                for (int x = 0; x < Math.Min(size, oldW); x++)
                    _cells[y * size + x] = old[y * oldW + x];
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
        public Dictionary<string, int> Nodes = new Dictionary<string, int>();

        public int Level(string key) => Nodes.TryGetValue(key, out var v) ? v : 0;

        // Ключи узлов (активная линия).
        public const string TapSpeed = "tap_speed";
        public const string TapPower = "tap_power";
        public const string MiniEventFreq = "mini_event_freq";
        public const string HybridChanceUp = "hybrid_chance_up";
        // Пассивная линия.
        public const string OfflineCap = "offline_cap";
        public const string OfflineRate = "offline_rate";
        public const string AutoTap = "auto_tap";
        // Линия синтеза.
        public const string FieldSize = "field_size";
        public const string HybridMergeUp = "hybrid_merge_up";
        public const string ThresholdMinus = "threshold_minus";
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
            new MetaNodeDef { Key = MetaState.TapSpeed, Title = "Скорость шкалы", Description = "+15% прироста шкалы за уровень", Line = "active", MaxLevel = 5, CostPerLevel = 1 },
            new MetaNodeDef { Key = MetaState.TapPower, Title = "Сила тапа", Description = "+1 дополнительная порция за тап за уровень", Line = "active", MaxLevel = 5, CostPerLevel = 2 },
            new MetaNodeDef { Key = MetaState.MiniEventFreq, Title = "Частота событий", Description = "Мини-события чаще на 20% за уровень", Line = "active", MaxLevel = 3, CostPerLevel = 2 },
            new MetaNodeDef { Key = MetaState.HybridChanceUp, Title = "Шанс гибрида", Description = "+3% к шансу гибридной капли за уровень", Line = "active", MaxLevel = 5, CostPerLevel = 2 },

            new MetaNodeDef { Key = MetaState.OfflineCap, Title = "Лимит оффлайна", Description = "+2 часа к лимиту жатвы за уровень (2ч -> 10ч)", Line = "passive", MaxLevel = 4, CostPerLevel = 1 },
            new MetaNodeDef { Key = MetaState.OfflineRate, Title = "Скорость оффлайна", Description = "+10% скорости жатвы за уровень (20% -> 60%)", Line = "passive", MaxLevel = 4, CostPerLevel = 1 },
            new MetaNodeDef { Key = MetaState.AutoTap, Title = "Смотритель", Description = "Автотап: +1 тап в секунду за уровень", Line = "passive", MaxLevel = 3, CostPerLevel = 3 },

            new MetaNodeDef { Key = MetaState.FieldSize, Title = "Размер поля", Description = "Мерж-поле 4x4 -> 5x5 -> 6x6", Line = "synth", MaxLevel = 2, CostPerLevel = 3 },
            new MetaNodeDef { Key = MetaState.HybridMergeUp, Title = "Гибридные слияния", Description = "Смешанные яйца сильнее: +1 к mergeCount за уровень", Line = "synth", MaxLevel = 3, CostPerLevel = 2 },
            new MetaNodeDef { Key = MetaState.ThresholdMinus, Title = "Ранний порог", Description = "Первый Чаммик появляется на 1 мерж раньше (2 вместо 3)", Line = "synth", MaxLevel = 1, CostPerLevel = 4 },

            new MetaNodeDef { Key = MetaState.UnlockElement2, Title = "Стихия: Родник", Description = "Открывает вторую стихию", Line = "elements", MaxLevel = 1, CostPerLevel = 1 },
            new MetaNodeDef { Key = MetaState.UnlockElement3, Title = "Стихия: Ветер", Description = "Открывает третью стихию", Line = "elements", MaxLevel = 1, CostPerLevel = 2 },
            new MetaNodeDef { Key = MetaState.UnlockElement4, Title = "Стихия: Камень", Description = "Открывает четвёртую стихию", Line = "elements", MaxLevel = 1, CostPerLevel = 3 },
            new MetaNodeDef { Key = MetaState.UnlockElement5, Title = "Стихия: Искра", Description = "Открывает пятую стихию", Line = "elements", MaxLevel = 1, CostPerLevel = 4 },
        };

        public static MetaNodeDef Find(string key) => Nodes.FirstOrDefault(n => n.Key == key);
    }

    /// <summary>Тап-логика (соответствует проверенной KMP-версии).</summary>
    public class TapLogic
    {
        readonly System.Random _random;
        readonly Dictionary<string, int> _metaNodes;

        public TapLogic(System.Random random = null, Dictionary<string, int> metaNodes = null)
        {
            _random = random ?? new System.Random();
            _metaNodes = metaNodes ?? new Dictionary<string, int>();
        }

        int MetaLevel(string key) => _metaNodes.TryGetValue(key, out var v) ? v : 0;

        public float HybridChance =>
            Math.Min(0.6f, Balance.HybridChance + MetaLevel(MetaState.HybridChanceUp) * 0.03f);

        public TapResult Tap(TapState state, Element element)
        {
            if (!state.ActiveElements.Contains(element)) return TapResult.Progressed;

            if (state.Bombs.Contains(element))
            {
                int penalty = (int)(Balance.PortionsPerDrop * Balance.ScalePenaltyFraction);
                state.SetScale(element, Math.Max(0, state.GetScale(element) - penalty));
                state.Bombs.Remove(element);
                return TapResult.BombHit;
            }

            int gain = TapGain(state, element);
            int newScale = state.GetScale(element) + gain;
            TapResult result = TapResult.Progressed;

            if (newScale >= Balance.PortionsPerDrop)
            {
                newScale -= Balance.PortionsPerDrop;
                state.SetScale(element, newScale);
                GainDrop(state, element);
                result = TapResult.DropGained;
            }
            state.SetScale(element, newScale);

            // Мини-событие «Верная последовательность».
            var ev = state.SequenceEvent;
            if (ev != null && ev.Pattern.Count > 0)
            {
                if (ev.Pattern[ev.Progress] == element)
                {
                    ev.Progress++;
                    if (ev.Progress >= ev.Pattern.Count)
                    {
                        state.SequenceEvent = null;
                        GainDrop(state, element);
                        result = TapResult.SequenceCompleted;
                    }
                }
                else
                {
                    int penalty = (int)(Balance.PortionsPerDrop * Balance.ScalePenaltyFraction);
                    state.SetScale(element, Math.Max(0, state.GetScale(element) - penalty));
                    state.SequenceEvent = null;
                    result = TapResult.SequenceFailed;
                }
            }
            return result;
        }

        /// <summary>Тик мини-событий; true — событие запущено.</summary>
        public bool TickMiniEvents(TapState state, float dt)
        {
            if (state.SequenceEvent != null) return false;
            state.MiniEventTimer += dt;
            float interval = Balance.MiniEventIntervalSeconds / (1f + MetaLevel(MetaState.MiniEventFreq) * 0.2f);
            if (state.MiniEventTimer < interval) return false;
            state.MiniEventTimer = 0f;

            if (_random.NextDouble() < Balance.BombChance)
            {
                // Бомба на случайной активной стихии.
                var target = state.ActiveElements[_random.Next(state.ActiveElements.Count)];
                if (!state.Bombs.Contains(target)) state.Bombs.Add(target);
            }
            else
            {
                // Паттерн 2-4 стихий из активных.
                var ev = new SequenceEvent();
                int len = 2 + _random.Next(3);
                for (int i = 0; i < len; i++)
                    ev.Pattern.Add(state.ActiveElements[_random.Next(state.ActiveElements.Count)]);
                state.SequenceEvent = ev;
            }
            return true;
        }

        int TapGain(TapState state, Element element)
        {
            int activeCount = state.ActiveElements.Count;
            float baseGain;
            if (activeCount >= 2 && element == state.ActiveElements[0])
                baseGain = Balance.SplitPrimary;
            else if (activeCount >= 2)
                baseGain = 1f - Balance.SplitPrimary;
            else
                baseGain = 1f;

            float speedBonus = 1f + MetaLevel(MetaState.TapSpeed) * 0.15f;
            int powerBonus = MetaLevel(MetaState.TapPower);
            return Math.Max(1, (int)(baseGain * speedBonus / state.SlowdownFactor)) + powerBonus;
        }

        void GainDrop(TapState state, Element element)
        {
            DropKey resource;
            if (state.ActiveElements.Count >= 2)
            {
                Element other = state.ActiveElements.First(e => e != element);
                resource = _random.NextDouble() < HybridChance
                    ? DropKey.Of(element, other)
                    : DropKey.Pure(element);
            }
            else
            {
                resource = DropKey.Pure(element);
            }

            int cur = state.Drops.TryGetValue(resource, out var v) ? v : 0;
            state.Drops[resource] = cur + 1;
            state.TotalDrops++;
            state.SlowdownFactor *= (1f + Balance.SlowdownPerDrop);
        }
    }

    /// <summary>Мерж-логика: 2 одинаковых = следующий уровень; яйца и Чаммики; пороги 3/5/8/10.</summary>
    public class MergeLogic
    {
        readonly System.Random _random;
        readonly Dictionary<string, int> _metaNodes;

        public MergeLogic(System.Random random = null, Dictionary<string, int> metaNodes = null)
        {
            _random = random ?? new System.Random();
            _metaNodes = metaNodes ?? new Dictionary<string, int>();
        }

        int MetaLevel(string key) => _metaNodes.TryGetValue(key, out var v) ? v : 0;

        /// <summary>Порог рождения с учётом мета-перка «Ранний порог».</summary>
        public int[] EffectiveThresholds()
        {
            var t = MergeRules.CreatureThresholds;
            if (MetaLevel(MetaState.ThresholdMinus) > 0)
                return new[] { Math.Max(1, t[0] - 1), t[1], t[2], t[3] };
            return t;
        }

        /// <summary>
        /// Современное merge-правило: два одинаковых соседних элемента одного
        /// уровня превращаются в один элемент следующего уровня (A+A=B, B+B=C).
        /// Ресурс, уровень и тип узла должны совпадать. Разные уровни никогда
        /// не объединяются, даже если относятся к одной стихии.
        /// </summary>
        public MergeNode Merge(MergeState state, int fromX, int fromY, int toX, int toY)
        {
            if (state == null || fromX < 0 || fromX >= state.Width || fromY < 0 || fromY >= state.Height ||
                toX < 0 || toX >= state.Width || toY < 0 || toY >= state.Height) return null;

            var from = state.Cell(fromX, fromY);
            var to = state.Cell(toX, toY);
            if (from == null || to == null) return null;
            if (fromX == toX && fromY == toY) return null;
            if (!from.Resource.Equals(to.Resource)) return null;
            if (from.Tier != to.Tier) return null;
            if (from.IsEgg != to.IsEgg || from.IsChammik != to.IsChammik) return null;
            if (from.IsEgg && from.EggLevel != to.EggLevel) return null;
            if (from.IsChammik && from.ChammikLevel != to.ChammikLevel) return null;

            int nextTier = from.Tier + 1;
            int mergedCount = Math.Max(from.MergeCount, to.MergeCount) + 1;
            MergeNode merged;

            // Яйца и Чаммики сохраняют свою сущность, но также поднимаются
            // по общей цепочке уровней. Это не позволяет случайно смешивать
            // разные виды/уровни при обычном drag-and-drop.
            if (from.IsEgg)
                merged = MergeNode.Egg(from.Resource, nextTier, mergedCount, from.EggLevel);
            else if (from.IsChammik)
                merged = MergeNode.Chammik(from.Resource, nextTier, mergedCount, from.ChammikLevel);
            else
                merged = new MergeNode(from.Resource, nextTier, mergedCount);

            state.SetCell(fromX, fromY, null);
            state.SetCell(toX, toY, merged);
            state.TotalMerges++;
            return merged;
        }

        /// <summary>Смешение яиц: яйцо уровня N стихии А + яйцо уровня N стихии Б = смешанное яйцо.</summary>
        public MergeNode MixEggs(MergeState state, int ax, int ay, int bx, int by)
        {
            var a = state.Cell(ax, ay);
            var b = state.Cell(bx, by);
            if (a == null || b == null || !a.IsEgg || !b.IsEgg) return null;
            if (a.EggLevel != b.EggLevel) return null;
            if (a.Resource.Equals(b.Resource)) return null; // обычное слияние делается через Merge

            // Гибрид из пары стихий (для чистых яиц) или тот же гибрид.
            DropKey hybrid;
            if (!a.Resource.IsHybrid && !b.Resource.IsHybrid)
                hybrid = DropKey.Of(a.Resource.Element, b.Resource.Element);
            else if (a.Resource.IsHybrid && b.Resource.IsHybrid && a.Resource.Equals(b.Resource))
                hybrid = a.Resource;
            else
                return null;

            int mergedCount = Math.Max(a.MergeCount, b.MergeCount) + 1 + MetaLevel(MetaState.HybridMergeUp);
            var node = MergeNode.Egg(hybrid, Math.Max(a.Tier, b.Tier) + 1, mergedCount, a.EggLevel);
            state.SetCell(ax, ay, null);
            state.SetCell(bx, by, node);
            state.TotalMerges++;
            return node;
        }

        /// <summary>Выкладка капли на свободную клетку.</summary>
        public bool PlaceDrop(MergeState state, DropKey resource, int x, int y)
        {
            if (state.Cell(x, y) != null) return false;
            state.SetCell(x, y, new MergeNode(resource, 1, 1));
            return true;
        }
    }

    /// <summary>Сброс (prestige) с откатом сессионного прогресса.</summary>
    public class ResetLogic
    {
        public int ComputePoints(int totalMerges, int chammikCount, int epicCount)
        {
            return totalMerges * Balance.ResetPointsPerMerge
                 + chammikCount * Balance.ResetPointsPerChammik
                 + epicCount * Balance.ResetPointsPerEpic;
        }
    }
}
