// Фаунария — центральный игровой контроллер (Core).
// Связывает тап, мерж, коллекцию, сброс и мета. Unity MonoBehaviour-обёртка.
using System;
using System.Collections.Generic;
using System.IO;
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

        public int SaveVersion;
        public int TotalTaps;
        public string CompanionId;
        public List<string> ClaimedQuests = new List<string>();

        public int DiscoveredCount => DiscoveredChammikIds.Count;

        public SpeciesProgress SpeciesOf(string id)
        {
            foreach (var s in Species) if (s.Id == id) return s;
            var sp = new SpeciesProgress { Id = id };
            Species.Add(sp);
            return sp;
        }

        public void PrepareForSave()
        {
            if (Tap == null) Tap = new TapState();
            if (Meta == null) Meta = new MetaState();
            Tap.PrepareForSave();
            Meta.PrepareForSave();
        }

        public void RestoreAfterLoad()
        {
            if (Tap == null) Tap = new TapState();
            if (Merge == null) Merge = new MergeState();
            if (Meta == null) Meta = new MetaState();
            if (Merge.Reserve?.Tier <= 0) Merge.Reserve = null;
            if (DiscoveredChammikIds == null) DiscoveredChammikIds = new List<string>();
            if (Species == null) Species = new List<SpeciesProgress>();
            if (ClaimedQuests == null) ClaimedQuests = new List<string>();
            Tap.RestoreAfterLoad();
            Meta.RestoreAfterLoad();
        }
    }

    /// <summary>Сохранённый бонус Чаммика и поля старого формата сохранений.</summary>
    [Serializable]
    public class SpeciesProgress
    {
        public string Id;
        public int Exp;
        public int Level = 1;
        public int Bonus;
        public bool Focused;

        public string BonusText => Focused
            ? "+" + Bonus + "% заряда родственных стихий"
            : "+" + Bonus + "% заряда всех стихий";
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

        public int SessionChammiks;
        public int SessionStartMerges;
        public int SessionStartDrops;

        readonly MergeLogic _mergeLogic = new MergeLogic();

        /// <summary>Событие изменения состояния (для UI).</summary>
        public event Action OnStateChanged;
        /// <summary>Родился Чаммик (id вида) — показать окно рождения.</summary>
        public event Action<string> OnChammikBorn;
        /// <summary>Событие тапа (для анимаций/звука).</summary>
        public event Action<Element, TapResult> OnTapped;
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
            ApplyFieldSize();
            SessionStartMerges = Progress.Merge.TotalMerges;
            SessionStartDrops = Progress.Tap.TotalDrops;
            Progress.SessionStartMs = NowMs;
        }

        const string SaveKey = "faunaria_save";
        static string SavePath => Path.Combine(Application.persistentDataPath, "faunaria-save.json");
        static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        float _autoTapTimer;
        bool _unsavedTaps;
        bool _paused;
        float _lastSave;

        void Update()
        {
            if (_unsavedTaps && Time.realtimeSinceStartup - _lastSave >= 1f) Save();
            int rank = Progress.Meta.Level(MetaState.AutoTap);
            if (rank <= 0) return;
            _autoTapTimer += Time.deltaTime;
            if (_autoTapTimer < 1f / rank) return;
            _autoTapTimer = 0f;

            var tap = Progress.Tap;
            if (tap.UnlockedElements.Count > 1 && tap.GetScale(Element.Flame) >= Balance.FullCharge) return;
            var result = TapLogic.Tap(tap, Element.Flame, ChargePerTap(Element.Flame), automatic: true);
            _unsavedTaps = true;
            if (result == TapResult.DropGained)
            {
                Save();
                OnTapped?.Invoke(Element.Flame, result);
            }
        }

        void ApplyFieldSize()
        {
            int baseCells = Progress.DiscoveredCount > 0 ? 5 : 4;
            Progress.Merge.Expand(baseCells + 2 * Progress.Meta.Level(MetaState.FieldSize));
        }

        public int ChargePerTap(Element element)
        {
            int gain = Balance.ChargeUnitsPerPortion
                + 15 * Progress.Meta.Level(MetaState.TapSpeed)
                + 10 * Progress.Meta.Level(MetaState.TapPower);
            var companion = ChammikCatalog.ById(Progress.CompanionId);
            if (companion == null) return gain;
            var bonus = Progress.SpeciesOf(companion.Id);
            var key = companion.Resource;
            bool matches = key.IsHybrid
                ? key.Hybrid.First == element || key.Hybrid.Second == element
                : key.Element == element;
            return gain + (bonus.Focused && !matches ? 0 : bonus.Bonus);
        }

        public void Tap(Element element)
        {
            if (!Progress.Tap.UnlockedElements.Contains(element)) return;
            var result = TapLogic.Tap(Progress.Tap, element, ChargePerTap(element));
            Progress.TotalTaps++;
            if (result == TapResult.DropGained) Save();
            else _unsavedTaps = true;
            OnTapped?.Invoke(element, result);
            OnStateChanged?.Invoke();
        }

        public bool CombineCharges(Element first, Element second)
        {
            if (!TapLogic.Combine(Progress.Tap, first, second)) return false;
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        // ===== Мерж =====

        public bool PlaceDrop(DropKey resource, int x, int y)
        {
            int cur = Progress.Tap.Drops.TryGetValue(resource, out var v) ? v : 0;
            if (cur <= 0) return false;
            if (!_mergeLogic.PlaceDrop(Progress.Merge, resource, x, y)) return false;
            if (cur == 1) Progress.Tap.Drops.Remove(resource);
            else Progress.Tap.Drops[resource] = cur - 1;
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        /// <summary>Слияние / смешение двух узлов по лестнице тиров 1–11. Возвращает true, если что-то произошло.</summary>
        public bool Merge(int fromX, int fromY, int toX, int toY)
        {
            var merged = _mergeLogic.Merge(Progress.Merge, fromX, fromY, toX, toY);
            if (merged == null) return false;
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool Move(int fromX, int fromY, int toX, int toY)
        {
            var field = Progress.Merge;
            if (!field.IsPlayable(fromX, fromY) || !field.IsPlayable(toX, toY)) return false;
            var source = field.Cell(fromX, fromY);
            if (source == null || field.Cell(toX, toY) != null) return false;
            field.SetCell(fromX, fromY, null);
            field.SetCell(toX, toY, source);
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool SwapReserve(int x, int y)
        {
            var field = Progress.Merge;
            if (Progress.Tap.UnlockedElements.Count < 2 || !field.IsPlayable(x, y)) return false;
            var node = field.Cell(x, y);
            if (node == null && field.Reserve == null) return false;
            field.SetCell(x, y, field.Reserve);
            field.Reserve = node;
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool RemoveNode(int x, int y)
        {
            var field = Progress.Merge;
            if (!field.IsPlayable(x, y) || field.Cell(x, y) == null) return false;
            field.SetCell(x, y, null);
            Save();
            OnStateChanged?.Invoke();
            return true;
        }

        public bool Hatch(int x, int y)
        {
            var field = Progress.Merge;
            if (!field.IsPlayable(x, y)) return false;
            var node = field.Cell(x, y);
            if (node == null || !node.NeedsHatching) return false;
            var species = ChammikCatalog.Roll(node.Resource, node.Tier, Progress.DiscoveredChammikIds, Rng);
            if (species == null) return false;

            node.SpeciesId = species.Id;
            field.SetCell(x, y, node);
            field.BestHatchedTier = Math.Max(field.BestHatchedTier, node.Tier);
            bool discovered = !Progress.DiscoveredChammikIds.Contains(species.Id);
            if (discovered)
            {
                Progress.DiscoveredChammikIds.Add(species.Id);
                AssignBonus(species, Rng);
                if (string.IsNullOrEmpty(Progress.CompanionId)) Progress.CompanionId = species.Id;
                SessionChammiks++;
                ApplyFieldSize();
            }

            Save();
            if (discovered) OnChammikBorn?.Invoke(species.Id);
            OnStateChanged?.Invoke();
            return true;
        }

        void AssignBonus(ChammikSpecies species, System.Random random)
        {
            var progress = Progress.SpeciesOf(species.Id);
            if (progress.Bonus > 0) return;
            progress.Focused = random.Next(2) == 0;
            int rarity = (int)species.Rarity;
            progress.Bonus = progress.Focused
                ? random.Next(18, 23) + rarity * 3
                : random.Next(8, 13) + rarity * 2;
        }

        public void SelectCompanion(string id)
        {
            if (!Progress.DiscoveredChammikIds.Contains(id) || ChammikCatalog.ById(id) == null) return;
            Progress.CompanionId = id;
            Save();
            OnStateChanged?.Invoke();
        }

        public int ComputeResetPoints()
        {
            int tier = Progress.Merge.BestHatchedTier;
            return tier >= 5 ? (tier - 3) / 2 : 0;
        }

        public bool QuestReady(string id)
        {
            foreach (string speciesId in Progress.DiscoveredChammikIds)
            {
                var species = ChammikCatalog.ById(speciesId);
                if (species == null) continue;
                if (id == "water" && species.Resource.Equals(DropKey.Pure(Element.Spring))) return true;
                if (id == "hybrid" && species.Resource.IsHybrid) return true;
                if (id == "uncommon" && species.Threshold >= 5) return true;
            }
            return false;
        }

        public bool ClaimQuest(string id)
        {
            if (Progress.ClaimedQuests.Contains(id) || !QuestReady(id)) return false;
            Progress.ClaimedQuests.Add(id);
            var reward = DropKey.Pure(id == "water" ? Element.Spring : Element.Flame);
            TapLogic.GrantEggs(Progress.Tap, reward, 2);
            Save();
            OnStateChanged?.Invoke();
            return true;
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

        public bool Reset(Element? starter = null)
        {
            int points = ComputeResetPoints();
            if (points <= 0 || (starter.HasValue && !Progress.Tap.UnlockedElements.Contains(starter.Value)))
                return false;

            Progress.Tap = new TapState
            {
                UnlockedElements = new List<Element>(Progress.Tap.UnlockedElements),
            };
            Progress.Merge = new MergeState();
            ApplyFieldSize();
            if (starter.HasValue) TapLogic.GrantEggs(Progress.Tap, DropKey.Pure(starter.Value), 1);
            Progress.Meta.ResetPoints += points;
            Progress.Meta.TotalResets++;
            SessionChammiks = 0;
            SessionStartMerges = 0;
            SessionStartDrops = Progress.Tap.TotalDrops;
            _autoTapTimer = 0f;
            Save();
            OnStateChanged?.Invoke();
            return true;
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
            ApplyFieldSize();
            Save();
            OnStateChanged?.Invoke();
            return true;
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
            if (Progress.LastSavedAtMs <= 0) return 0;
            long elapsed = Math.Max(0, now - Progress.LastSavedAtMs);
            if (elapsed < 60000) return 0;

            int rank = Progress.Meta.Level(MetaState.OfflineRate);
            if (rank <= 0) return 0;

            int eggs = (int)Math.Min(6 * rank, elapsed / (1200000L / rank));
            if (eggs <= 0) return 0;
            TapLogic.GrantEggs(Progress.Tap, DropKey.Pure(Element.Flame), eggs);
            Save();
            OnStateChanged?.Invoke();
            return eggs;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _paused = true;
                Save();
            }
            else if (_paused)
            {
                _paused = false;
                ClaimOfflineHarvest();
            }
        }

        void OnApplicationQuit() => Save();

        public void Save()
        {
            _unsavedTaps = false;
            _lastSave = Time.realtimeSinceStartup;
            Progress.SaveVersion = 1;
            Progress.LastSavedAtMs = NowMs;
            Progress.PrepareForSave();
            string json = JsonUtility.ToJson(new ProgressWrapper { progress = Progress });

            try
            {
                WriteSaveFile(json);
                return;
            }
            catch (Exception fileError)
            {
                try
                {
                    PlayerPrefs.SetString(SaveKey, json);
                    PlayerPrefs.Save();
                }
                catch (Exception prefsError)
                {
                    if (_saveUnavailableLogged) return;
                    _saveUnavailableLogged = true;
                    Debug.LogWarning("Фаунария: запись сохранения недоступна. " +
                        fileError.Message + " / " + prefsError.Message);
                }
            }
        }

        static void WriteSaveFile(string json)
        {
            string path = SavePath;
            Directory.CreateDirectory(Application.persistentDataPath);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, json);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        bool _saveUnavailableLogged;

        public void Load()
        {
            var file = ReadSave(() => File.Exists(SavePath) ? File.ReadAllText(SavePath) : null);
            var prefs = ReadSave(() => PlayerPrefs.HasKey(SaveKey) ? PlayerPrefs.GetString(SaveKey) : null);
            var loaded = file;
            if (loaded == null || (prefs != null && prefs.LastSavedAtMs > loaded.LastSavedAtMs))
                loaded = prefs;
            if (loaded == null) return;

            Progress = loaded;
            Progress.RestoreAfterLoad();
            SaveMigration.Migrate(Progress);
            var legacyRandom = new System.Random(Progress.LastSavedAtMs.GetHashCode());
            foreach (string id in Progress.DiscoveredChammikIds)
            {
                var species = ChammikCatalog.ById(id);
                if (species != null) AssignBonus(species, legacyRandom);
            }
            if (string.IsNullOrEmpty(Progress.CompanionId) && Progress.DiscoveredCount > 0)
                Progress.CompanionId = Progress.DiscoveredChammikIds[0];
        }

        static PlayerProgress ReadSave(Func<string> read)
        {
            try
            {
                string json = read();
                return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ProgressWrapper>(json)?.progress;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Фаунария: не удалось прочитать сохранение. " + error.Message);
                return null;
            }
        }

        public void ClearSave()
        {
            try { PlayerPrefs.DeleteKey(SaveKey); }
            catch (Exception error) { Debug.LogWarning("Фаунария: не удалось удалить старое сохранение. " + error.Message); }
            Progress = new PlayerProgress();
            SessionChammiks = 0;
            SessionStartMerges = 0;
            SessionStartDrops = 0;
            _autoTapTimer = 0f;
            ApplyFieldSize();
            Save();
            OnStateChanged?.Invoke();
        }

        [Serializable]
        class ProgressWrapper { public PlayerProgress progress; }
    }
}
