// Фаунария — центральный игровой контроллер (Core).
// Связывает тап, мерж, коллекцию, сброс и мета. Unity MonoBehaviour-обёртка.
using System;
using System.Collections.Generic;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.Core
{
    /// <summary>Прогресс игрока (сохраняемое состояние).</summary>
    [Serializable]
    public class PlayerProgress
    {
        public TapState Tap = new TapState();
        public MergeState Merge = new MergeState();
        public MetaState Meta = new MetaState();
        public List<string> DiscoveredChammikIds = new List<string>();
        public List<SpeciesProgress> Species = new List<SpeciesProgress>();
        public long LastSavedAtMs;
        public long SessionStartMs;

        public int DiscoveredCount => DiscoveredChammikIds.Count;

        public SpeciesProgress SpeciesOf(string id)
        {
            foreach (var s in Species) if (s.Id == id) return s;
            var sp = new SpeciesProgress { Id = id };
            Species.Add(sp);
            return sp;
        }
    }

    /// <summary>Прогресс по виду Чаммика: уровень вида от дубликатов.</summary>
    [Serializable]
    public class SpeciesProgress
    {
        public string Id;
        public int Exp;
        public int Level = 1;
    }

    /// <summary>Итог сессии для экрана выхода.</summary>
    public struct SessionSummary
    {
        public int Chammiks;
        public int Merges;
        public int Drops;
    }

    /// <summary>Главный контроллер игры (одна инстанция на сцену).</summary>
    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        public PlayerProgress Progress { get; private set; } = new PlayerProgress();
        public System.Random Rng { get; private set; } = new System.Random();

        /// <summary>Родившийся Чаммик ждёт выбора игрока (null — окна нет).</summary>
        public string PendingBirthSpeciesId;
        public MergeNode PendingBirthNode;
        public int PendingBirthX, PendingBirthY;

        public int SessionChammiks;
        public int SessionStartMerges;
        public int SessionStartDrops;

        TapLogic _tapLogic;
        MergeLogic _mergeLogic;
        readonly ResetLogic _resetLogic = new ResetLogic();

        /// <summary>Событие изменения состояния (для UI).</summary>
        public event Action OnStateChanged;
        /// <summary>Родился Чаммик (id вида) — показать окно рождения.</summary>
        public event Action<string> OnChammikBorn;
        /// <summary>Событие тапа (для анимаций/звука).</summary>
        public event Action<Element, TapResult> OnTapped;
        /// <summary>Запрошено мини-событие (true = бомба, false = последовательность).</summary>
        public event Action<bool> OnMiniEvent;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
            RebuildLogic();
            SessionStartMerges = Progress.Merge.TotalMerges;
            SessionStartDrops = Progress.Tap.TotalDrops;
            Progress.SessionStartMs = NowMs;
        }

        void Update()
        {
            if (Progress == null || Progress.Tap == null || Progress.Tap.Bombs == null || Progress.Meta == null || _tapLogic == null) return;
            // Мини-события на таймере.
            bool fired = _tapLogic.TickMiniEvents(Progress.Tap, Time.deltaTime);
            if (fired) { OnMiniEvent?.Invoke(Progress.Tap.Bombs.Count > 0); OnStateChanged?.Invoke(); }

            // Смотритель (автотап).
            int autoLevel = Progress.Meta.Level(MetaState.AutoTap);
            if (autoLevel > 0 && Progress.Tap.ActiveElements.Count > 0)
            {
                _autoTapTimer += Time.deltaTime;
                float interval = 1f / autoLevel;
                if (_autoTapTimer >= interval)
                {
                    _autoTapTimer = 0f;
                    var e = Progress.Tap.ActiveElements[Rng.Next(Progress.Tap.ActiveElements.Count)];
                    var r = _tapLogic.Tap(Progress.Tap, e);
                    if (r == TapResult.DropGained) OnStateChanged?.Invoke();
                }
            }
        }

        float _autoTapTimer;

        void RebuildLogic()
        {
            _tapLogic = new TapLogic(Rng, Progress.Meta.Nodes);
            _mergeLogic = new MergeLogic(Rng, Progress.Meta.Nodes);
            ApplyFieldSize();
        }

        void ApplyFieldSize()
        {
            int size = 4 + Progress.Meta.Level(MetaState.FieldSize);
            if (Progress.Merge.Width != size) Progress.Merge.Resize(size);
        }

        // ===== Тап =====

        public TapResult Tap(Element element)
        {
            var result = _tapLogic.Tap(Progress.Tap, element);
            OnTapped?.Invoke(element, result);
            Save();
            OnStateChanged?.Invoke();
            return result;
        }

        public void ToggleActive(Element element)
        {
            if (!Progress.Tap.UnlockedElements.Contains(element)) return;
            var active = Progress.Tap.ActiveElements;
            if (active.Contains(element))
            {
                if (active.Count > 1) active.Remove(element);
            }
            else
            {
                if (active.Count >= 2) active.RemoveAt(0);
                active.Add(element);
            }
            Save();
            OnStateChanged?.Invoke();
        }

        // ===== Мерж =====

        public void PlaceDrop(DropKey resource, int x, int y)
        {
            int cur = Progress.Tap.Drops.TryGetValue(resource, out var v) ? v : 0;
            if (cur <= 0) return;
            if (!_mergeLogic.PlaceDrop(Progress.Merge, resource, x, y)) return;
            if (cur == 1) Progress.Tap.Drops.Remove(resource);
            else Progress.Tap.Drops[resource] = cur - 1;
            Save();
            OnStateChanged?.Invoke();
        }

        /// <summary>Слияние / смешение двух узлов по лестнице тиров 1–11. Возвращает true, если что-то произошло.</summary>
        public bool Merge(int fromX, int fromY, int toX, int toY)
        {
            var merged = _mergeLogic.Merge(Progress.Merge, fromX, fromY, toX, toY);
            if (merged == null) return false;
            if (PendingBirthSpeciesId == null) HandleMergedNode(merged, toX, toY);
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        void HandleMergedNode(MergeNode node, int x, int y)
        {
            if (!node.IsChammik) return;

            // Вид жёстко привязан к комбинации стихий и тиру лестницы:
            // ротации по каталогу нет — Чаммик 3 тира Пламени всегда даёт вид Пламени тира 3.
            string speciesId = BirthLogic.ResolveSpecies(node);
            if (speciesId == null) return;

            // Чаммик 11 тира — максимальный: сразу в коллекцию и исчезает с поля,
            // окно рождения не показываем (по брифу дальше он не соединяется).
            if (node.Tier >= MergeRules.MaxTier)
            {
                if (!Progress.DiscoveredChammikIds.Contains(speciesId))
                {
                    Progress.DiscoveredChammikIds.Add(speciesId);
                    Progress.SpeciesOf(speciesId);
                    SessionChammiks++;
                    OnChammikBorn?.Invoke(speciesId);
                }
                else
                {
                    var maxSp = Progress.SpeciesOf(speciesId);
                    maxSp.Exp += MergeRules.DuplicateExpForTier(node.Tier);
                    while (maxSp.Exp >= maxSp.Level && maxSp.Level < MergeRules.MaxSpeciesLevel)
                    {
                        maxSp.Exp -= maxSp.Level;
                        maxSp.Level++;
                    }
                }
                Progress.Merge.SetCell(x, y, null);
                return;
            }

            if (!Progress.DiscoveredChammikIds.Contains(speciesId))
            {
                Progress.DiscoveredChammikIds.Add(speciesId);
                Progress.SpeciesOf(speciesId);
                PendingBirthSpeciesId = speciesId;
                PendingBirthNode = node;
                PendingBirthX = x; PendingBirthY = y;
                SessionChammiks++;
                OnChammikBorn?.Invoke(speciesId);
                return;
            }

            // Повтор вида: дубликат = опыт виду, Чаммик остаётся на поле.
            var sp = Progress.SpeciesOf(speciesId);
            sp.Exp += MergeRules.DuplicateExpForTier(node.Tier);
            while (sp.Exp >= sp.Level && sp.Level < MergeRules.MaxSpeciesLevel)
            {
                sp.Exp -= sp.Level;
                sp.Level++;
            }
        }

        /// <summary>Выбор судьбы Чаммика после рождения.</summary>
        public void ResolveBirth(ChammikFate fate)
        {
            if (PendingBirthSpeciesId == null) return;
            if (fate == ChammikFate.Collect)
            {
                // Чаммик уходит в коллекцию — клетка освобождается.
                Progress.Merge.SetCell(PendingBirthX, PendingBirthY, null);
            }
            // Continue: Чаммик остаётся на поле для следующих слияний.
            PendingBirthSpeciesId = null;
            PendingBirthNode = null;
            Save();
            OnStateChanged?.Invoke();
        }

        /// <summary>Снять зависшее окно рождения (например, после обновления каталога).</summary>
        public void CancelBirth()
        {
            if (PendingBirthSpeciesId == null) return;
            PendingBirthSpeciesId = null;
            PendingBirthNode = null;
            Save();
            OnStateChanged?.Invoke();
        }

        // ===== Сброс / мета =====

        public int ComputeResetPoints()
        {
            int sessionMerges = Progress.Merge.TotalMerges - SessionStartMerges;
            int sessionChammiks = SessionChammiks;
            int epic = 0;
            foreach (var id in Progress.DiscoveredChammikIds)
            {
                var s = ChammikCatalog.ById(id);
                if (s != null && s.Rarity == Rarity.Epic) epic++;
            }
            return _resetLogic.ComputePoints(sessionMerges, sessionChammiks, epic);
        }

        public SessionSummary GetSessionSummary()
        {
            return new SessionSummary
            {
                Chammiks = SessionChammiks,
                Merges = Progress.Merge.TotalMerges - SessionStartMerges,
                Drops = Progress.Tap.TotalDrops - SessionStartDrops,
            };
        }

        public void Reset()
        {
            int points = ComputeResetPoints();
            // Сбрасываем капли/шкалы/поле; сохраняем Чаммиков, стихии, мета.
            Progress.Tap = new TapState
            {
                UnlockedElements = new List<Element>(Progress.Tap.UnlockedElements),
                ActiveElements = new List<Element>(Progress.Tap.ActiveElements),
            };
            if (Progress.Tap.ActiveElements.Count == 0)
                Progress.Tap.ActiveElements.Add(Progress.Tap.UnlockedElements[0]);
            Progress.Merge = new MergeState();
            ApplyFieldSize();
            Progress.Meta.ResetPoints += points;
            Progress.Meta.TotalResets++;
            SessionChammiks = 0;
            SessionStartMerges = 0;
            SessionStartDrops = Progress.Tap.TotalDrops;
            PendingBirthSpeciesId = null;
            RebuildLogic();
            Save();
            OnStateChanged?.Invoke();
        }

        public bool BuyMetaNode(string key)
        {
            var def = MetaTree.Find(key);
            if (def == null) return false;
            int level = Progress.Meta.Level(key);
            if (level >= def.MaxLevel) return false;
            int cost = def.CostPerLevel * (level + 1);
            if (Progress.Meta.ResetPoints < cost) return false;
            Progress.Meta.ResetPoints -= cost;
            Progress.Meta.SpentPoints += cost;
            Progress.Meta.Nodes[key] = level + 1;

            // Узлы открытия стихий расширяют UnlockedElements.
            switch (key)
            {
                case MetaState.UnlockElement2: UnlockElement(Element.Spring); break;
                case MetaState.UnlockElement3: UnlockElement(Element.Wind); break;
                case MetaState.UnlockElement4: UnlockElement(Element.Stone); break;
                case MetaState.UnlockElement5: UnlockElement(Element.Spark); break;
            }
            RebuildLogic();
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        /// <summary>Полный откат мета-дерева (возврат всех вложенных очков).</summary>
        public void RefundMeta()
        {
            Progress.Meta.ResetPoints += Progress.Meta.SpentPoints;
            Progress.Meta.SpentPoints = 0;
            Progress.Meta.Nodes.Clear();
            Progress.Tap.UnlockedElements = new List<Element> { Element.Flame };
            Progress.Tap.ActiveElements = new List<Element> { Element.Flame };
            RebuildLogic();
            Save();
            OnStateChanged?.Invoke();
        }

        void UnlockElement(Element e)
        {
            if (!Progress.Tap.UnlockedElements.Contains(e))
                Progress.Tap.UnlockedElements.Add(e);
        }

        // ===== Оффлайн-жатва =====

        public int ClaimOfflineHarvest()
        {
            long now = NowMs;
            long elapsed = Math.Max(0, now - Progress.LastSavedAtMs);
            if (elapsed < 60000) return 0;

            int capLevel = Progress.Meta.Level(MetaState.OfflineCap);
            int rateLevel = Progress.Meta.Level(MetaState.OfflineRate);
            long capMs = (2 + capLevel * 2) * 3600000L;
            float rate = 0.2f + rateLevel * 0.1f;
            long credited = Math.Min(elapsed, capMs);
            int dropsGained = (int)((credited / (long)Balance.OfflineDropIntervalMs) * rate);
            if (dropsGained <= 0) return 0;

            foreach (var e in Progress.Tap.UnlockedElements)
            {
                var key = DropKey.Pure(e);
                int cur = Progress.Tap.Drops.TryGetValue(key, out var v) ? v : 0;
                Progress.Tap.Drops[key] = cur + dropsGained;
            }
            Progress.Tap.TotalDrops += dropsGained;
            Progress.LastSavedAtMs = now;
            Save();
            OnStateChanged?.Invoke();
            return dropsGained;
        }

        // ===== Сохранение (JSON в PlayerPrefs) =====

        const string SaveKey = "faunaria_save";
        static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public void Save()
        {
            Progress.LastSavedAtMs = NowMs;
            string json = JsonUtility.ToJson(new ProgressWrapper { progress = Progress });
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    string json = PlayerPrefs.GetString(SaveKey);
                    var wrapper = JsonUtility.FromJson<ProgressWrapper>(json);
                    if (wrapper != null && wrapper.progress != null)
                    {
                        Progress = wrapper.progress;
                        SaveMigration.Migrate(Progress);
                    }
                }
                catch { /* повреждённый сейв — начинаем заново */ }
            }
        }

        public void ClearSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            Progress = new PlayerProgress();
            SessionChammiks = 0;
            RebuildLogic();
            Save();
            OnStateChanged?.Invoke();
        }

        [Serializable]
        class ProgressWrapper { public PlayerProgress progress; }
    }
}
