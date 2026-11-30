# Фаунария — передаточный документ для нового агента

> **ОБНОВЛЕНИЕ 2026-11-10:** UI полностью переписан под `reference/core.png`
> (кейс-стади «ТАПАЙ»). Актуальное описание — `design/TAPAI_IMPLEMENTATION.md`,
> скриншоты живой сборки — `design/final_00..04.png` и `final_contact_sheet.png`.
> Новый kit: `Assets/Scripts/UI/Tapai.cs`; 5 экранов: Игра / Чертёж /
> Улучшения / Книга / Ещё (`MoreScreen.cs`). Арт: `Assets/Resources/Art/`.
> В `GameController` добавлены Level/TotalTaps/DailyQuest*/Streak.
> Компиляция: `csc @Temp/TapaiCheck.rsp` (EXIT=0). QA-ключ `-tapai-screen N`.
> Разделы ниже описывают **предыдущую** тёплую тему и сохранены как история;
> по визуалу и структуре экранов верь `TAPAI_IMPLEMENTATION.md` и коду.

> Цель файла: дать полностью самодостаточное описание проекта «с нуля»: что за игра,
> как она устроена в коде, какие правила действуют, где хранится прогресс, как всё
> проверять и чего НЕ делать. Читай этот файл первым; остальные документы — уточнения.
>
> Состояние на 2026-11-08 (после UI/UX-раунда: тёплая тема, 6 экранов, 4 оверлея,
> анимации, 9:16-превью). Код = источник истины. Если этот файл расходится с кодом —
> верь коду и поправь файл. Язык проекта и интерфейса — русский.
>
> Связанные документы: DESIGN.md (дизайн-система), design/UI_UX_SPEC.md
> (полная UI/UX-спека: карта экранов, 5 макетов, UI kit, анимации, handoff,
> playtest), design/PROJECT_BRIEF.md (бриф), design/GDD.md,
> design/development-plan.md, Assets/Scripts/README.md (кодировка cp1251!).
> Референсы интерфейса: reference/photo_1..7_2026-11-03_19-29-04.jpg (7 скриншотов
> мобильного тёмного инкременталки; наш UI — светлая адаптация).

---

## 1. Что это за игра

**Фаунария** — соло-казуальная игра про коллекционирование **Чаммиков** через алхимию
стихий. Платформа: **Unity 6000.6.8f1 (237b6593792b)**, C#, UI на **IMGUI** (OnGUI),
ввод через **UnityEngine.InputSystem**. Сцена: `Assets/Scenes/SampleScene.unity`.
Стартовая точка — `Assets/Scripts/Core/GameBootstrap.cs`: через
`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` сам создаёт GameObject
`FaunariaBootstrap` и навешивает `GameController` + `GameUI`; ничего вручную в сцену
кидать не нужно. `GameController.Instance` — синглтон с `DontDestroyOnLoad`.

**Петля:** Тап по кругам стихий → Капли → Мерж-поле → Чаммики → Коллекция + опыт вида
→ Сброс (prestige) → Очки → Мета-дерево → быстрее/сильнее → следующая петля.

**5 стихий** (`enum Element { Flame, Spring, Wind, Stone, Spark }`). Имена в UI
ФИКСИРОВАНЫ и обязательны: **Пламя / Вода / Ветер / Камень / Молния**.
Бриф исторически называл их Родник/Искра — в UI используй Вода/Молния.
Стартово открыта только Пламя; остальные открываются узлами мета-дерева.
Неоткрытые круги на экране «Игра» не рисуются вообще.

**Главная ценность — коллекция:** 75 видов Чаммиков = 15 комбинаций × 5 тиров.

---

## 2. Карта файлов

| Путь | Строк | Содержание |
|---|---:|---|
| `Assets/Scripts/Core/GameModels.cs` | 138 | Enum-ы, DropKey/HybridKey, MergeRules, Balance, MergeNode |
| `Assets/Scripts/Core/GameLogic.cs` | 521 | Чистая логика: состояния, TapLogic, BirthLogic, MergeLogic, ResetLogic, MetaTree, SaveMigration |
| `Assets/Scripts/Core/GameController.cs` | 431 | MonoBehaviour-обёртка: PlayerProgress, события, Save/Load, сброс, оффлайн |
| `Assets/Scripts/Core/GameBootstrap.cs` | 36 | Автозапуск GameController + GameUI |
| `Assets/Scripts/Data/ChammikCatalog.cs` | 166 | Каталог 75 видов (имена, лор, загадки) |
| `Assets/Scripts/UI/UITheme.cs` | ~810 | Тёплая палитра, Layout, Tokens, GlyphId (37 иконок), UIGfx (панели, SDF-иконки) |
| `Assets/Scripts/UI/UIStyles.cs` | 659 | GUIStyle, кнопки, ElementDisc, HSV-палитра, TierFill/TierText, глиф-маппинг |
| `Assets/Scripts/UI/UIFx.cs` | ~430 | **НОВЫЙ**: UITokens, UIMotion, FaunariaSettings, DailyReward, UIFx (анимации/тосты), UIAnchors (9:16-превью) |
| `Assets/Scripts/UI/ModalBase.cs` | ~125 | **НОВЫЙ**: базовая модалка (scrim, карточка, appearing, Close) |
| `Assets/Scripts/UI/OnboardingOverlay.cs` | ~105 | **НОВЫЙ**: 3 шага онбординга, «Пропустить» |
| `Assets/Scripts/UI/DailyRewardOverlay.cs` | ~115 | **НОВЫЙ**: ежедневная награда без fake urgency |
| `Assets/Scripts/UI/BirthOverlay.cs` | ~115 | **НОВЫЙ**: получение Чаммика (заменил окно в MergeScreen) |
| `Assets/Scripts/UI/SettingsOverlay.cs` | ~185 | **НОВЫЙ**: звук/вибрация/Reduced Motion/превью/сброс сейва |
| `Assets/Scripts/UI/UpgradeScreen.cs` | ~145 | **НОВЫЙ**: экран «Улучшения» поверх MetaTree |
| `Assets/Scripts/UI/ScreenBase.cs` | ~265 | Базовый экран: шапка-пилюля + Gear/Gift, Card, HintPill, ConfirmHeader, SpacedPublic |
| `Assets/Scripts/UI/GameUI.cs` | ~330 | 6 экранов, оверлеи, события, F8-превью, навигация 4+«Ещё», тост, сводка |
| `Assets/Scripts/UI/TapScreen.cs` | ~280 | Игра: лента цикла, инвентарь, 5 кругов, CTA «ТАПАЙ», быстрые переходы |
| `Assets/Scripts/UI/MergeScreen.cs` | ~425 | Чертёж: инвентарь, сетка 4×4, drag&drop + tap-мерж, Burst/ErrorShake |
| `Assets/Scripts/UI/CollectionScreen.cs` | 147 | Книга: 75 карточек видов |
| `Assets/Scripts/UI/TreeScreen.cs` | 215 | Перерождение: очки, сброс, удаление сейва, мета-дерево |
| `Assets/Scripts/UI/DebugScreen.cs` | 130 | Отладка (скрытая, F9): выдача ресурсов, триггеры, состояние |
| `Assets/Scripts/Editor/FaunariaAutoRefresh.cs` | 2 | Только комментарий (принудительный Refresh убран) |
| `Assets/Scripts/Editor/UIRepairVerification.cs` | 2 | Только комментарий (хелпер выведен из работы) |
| `DESIGN.md` | 260 | Актуальная дизайн-система (светлая тема, токены, иконки) |
| `design/PROJECT_BRIEF.md` | 164 | Бриф-«память» проекта |
| `design/GDD.md` | 131 | GDD (есть устаревшие числа — см. §11) |
| `design/development-plan.md` | 137 | План фаз (исторический, часть пунктов про KMP/Compose неактуальна) |

Всего 21 игровой .cs-файл + 2 служебных в `Assets/Scripts/Editor/`
(7 новых UI-файлов добавлены 2026-11-08, у каждого есть `.meta`).
Пространства имён: `Faunaria.Core`, `Faunaria.Data`, `Faunaria.UI`, `Faunaria`.

---

## 3. Модель данных (`GameModels.cs`)

- `enum Rarity { Common, Uncommon, Rare, Epic, Legendary }` — редкость = тир, не рандом.
- `struct HybridKey { Element First, Second; }` — конструктор нормализует порядок
  (A+B == B+A), `GetHashCode() => ((int)First * 397) ^ (int)Second`.
- `struct DropKey { Element Element; bool IsHybrid; HybridKey Hybrid; }`, фабрики
  `Pure(Element e)` и `Of(Element a, Element b)`. Максимум 2 стихии в ресурсе;
  тройных/четверных комбинаций нет.
- `static class MergeRules`: `CreatureThresholds = { 3, 5, 7, 9, 11 }`
  (метки видов/редкости, НЕ счётчики слияний), `MaxTier = 11`, `MaxSpeciesLevel = 5`,
  `DuplicateExpForTier(int tier)` → >=11:5, >=9:4, >=7:3, >=5:2, иначе 1;
  `RarityForTier(int tier)` → >=11 Legendary, >=9 Epic, >=7 Rare, >=5 Uncommon, иначе Common.
- `static class Balance` (РЕАЛЬНЫЕ значения в коде): `PortionsPerDrop = 50`,
  `SlowdownPerDrop = 0.02f`, `HybridChance = 0.15f`, `SplitPrimary = 0.60f`,
  `MiniEventIntervalSeconds = 25f`, `BombChance = 0.5f`, `ScalePenaltyFraction = 0.10f`,
  `ResetPointsPerMerge = 1`, `ResetPointsPerChammik = 5`, `ResetPointsPerEpic = 25`,
  `OfflineDropIntervalMs = 10000.0`.
- `class MergeNode`: `DropKey Resource; int Tier; int MergeCount; bool IsEgg; int EggLevel;
  bool IsChammik; int ChammikLevel;` + фабрики `Egg(...)`, `Chammik(...)`, `Clone()`.
  `EggLevel`/`ChammikLevel` дублируют `Tier` — сохранены ради совместимости старых сейвов.
  Пустая ячейка кодируется `Tier = 0` или `null`.

---

## 4. Состояние и сохранения

**`PlayerProgress`** (`GameController.cs:12-31`): `TapState Tap`, `MergeState Merge`,
`MetaState Meta`, `List<string> DiscoveredChammikIds`, `List<SpeciesProgress> Species`,
`long LastSavedAtMs`, `long SessionStartMs`; `DiscoveredCount`; `SpeciesOf(string id)`
(создаёт запись при отсутствии). `SpeciesProgress { string Id; int Exp; int Level = 1; }`.

**Где лежит сейв:** Unity `PlayerPrefs`, ключ `const string SaveKey = "faunaria_save"
(`GameController.cs:389`). Формат — JSON-обёртка `{"progress": …}` через
`JsonUtility.ToJson(new ProgressWrapper { progress = Progress })`; запись `Save()` на
каждое действие + `PlayerPrefs.Save()`. `Load()` вызывается в `Awake()` ДО `RebuildLogic()`
и сразу применяет `SaveMigration.Migrate(Progress)`.

- В **редакторе Windows**: реестр
  `HKCU:\Software\Unity\UnityEditor\DefaultCompany\Faunaria`, значение
  `faunaria_save_h765128540` типа REG_BINARY = UTF-8 JSON + завершающий NUL.
- В **собранной игре**: `HKCU\Software\DefaultCompany\Faunaria`.
- Полный сброс: `public void ClearSave()` (`GameController.cs:418-426`) = `DeleteKey` +
  `new PlayerProgress()` + `Save()`. Из UI доступен без Debug-экрана:
  «Перерождение» → карточка «Сохранение» → «Удалить сохранение…» → двухшаговое
  подтверждение «Да, удалить» (и 4-секундный тост успеха).
- Мягкий сброс: `public void Reset()` (`GameController.cs:289-311`) — чистит капли/шкалы/поле,
  СОХРАНЯЕТ коллекцию, открытые стихии и мета-дерево; начисляет очки.
- Скрытый Debug-экран (F9) дублирует «Мгновенный сброс» и «Очистить сейв».
- Вне Unity реестр можно удалить `Remove-ItemProperty`, но **только при закрытом редакторе**:
  запущенный Unity держит PlayerPrefs в памяти и перезапишет ключ при `Save()`.

**ВАЖНОЕ ОГРАНИЧЕНИЕ `JsonUtility`:** он НЕ сериализует `Dictionary`. Поэтому НЕ
сохраняются `TapState.Scales`, `TapState.Drops` и `MetaState.Nodes` (`GameLogic.cs:28`,
`:29`, `:148` — предупреждения UAC1015). После перезапуска: инвентарь капель, шкалы и
**уровни купленных узлов мета-дерева** восстанавливаются в значения по умолчанию,
а очки `ResetPoints`/`TotalResets`/`SpentPoints` (обычные int) сохраняются.
Обходной путь для счётчиков мержа уже есть: `List<MergeCounter>` (`Key`, `Count`) вместо
Dictionary. Это известный архитектурный долг — см. §11.

**`MergeState`** (`GameLogic.cs:52-139`): `Width = Height = 4` (перк FieldSize → 5, 6),
`List<MergeNode> CellsList` (row-major, `index = y*Width + x`), `int TotalMerges`,
`List<MergeCounter> MergeCounters`, `[NonSerialized] MergeNode[] _cells` + свойства
`Cells`, `Cell(x,y)`, `SetCell(x,y,n)`, `SyncList()`, `Resize(int size)`.
`CounterKey(DropKey)` = `"h:" + Hybrid` или `"p:" + Element`; есть `MergesOf` / `AddMerge`.
ВНИМАНИЕ: `MergeCounters`/`MergesOf`/`AddMerge` в текущей тир-логике НЕ вызываются —
это наследие предыдущей модели «каждые 3 слияния комбинации». Не удаляй без нужды,
но и не считай их источником рождения Чаммиков.

**`SaveMigration`** (`GameLogic.cs:467-520`, чистая логика без UnityEngine, чтобы её
можно было гонять в .NET-симуляторе): `Migrate(PlayerProgress)` +
`MapLegacySpeciesId(string id)`. Мапит старые id видов `_8` → `_7`, `_10` → `_9`
(каталог переехал с 3/5/8/10 на тиры 3/5/7/9/11), склеивает дубли `Species`
(суммирует Exp, берёт max Level) и приводит каждый узел поля к типу, который диктует
его тир: `BirthLogic.NodeForTier(n.Resource, n.Tier, n.MergeCount)`. Идемпотентно.
Вызывать ТОЛЬКО из `GameController.Load()` — перенос миграции в MonoBehaviour ломает
чистый .NET-сим (`FileNotFoundException: UnityEngine.CoreModule`).

---

## 5. Игровая логика

### 5.1 Тап (`TapLogic`, `GameLogic.cs:211-340`)

- `Tap(TapState state, Element element)`: если стихия не в `ActiveElements` → `Progressed`.
  Бомба на стихии → минус `PortionsPerDrop * 0.10` (= 5) порций, `BombHit`.
  Иначе `TapGain` → при достижении `50` порций снимается капля (`GainDrop`), `DropGained`.
  Параллельно обрабатывается мини-событие «Верная последовательность».
- `TapGain`: при 2 активных стихиях первая получает `0.60`, вторая `0.40` базы;
  `speedBonus = 1 + 0.15 * TapSpeed`; `powerBonus = TapPower`; итог
  `Math.Max(1, (int)(baseGain * speedBonus / SlowdownFactor)) + powerBonus`.
- `GainDrop`: при >=2 активных с шансом `HybridChance` даёт `DropKey.Of(element, other)`
  (гибрид), иначе `DropKey.Pure(element)`. `TotalDrops++`, `SlowdownFactor *= 1.02f`.
  `HybridChance => Math.Min(0.6f, 0.15f + HybridChanceUp * 0.03f)`.
- `TickMiniEvents(TapState, float dt)`: раз в `25 / (1 + 0.2*MiniEventFreq)` сек
  с шансом 0.5 вешает «Бомбу» на случайную активную стихию, иначе создаёт
  `SequenceEvent` с паттерном 2–4 случайных активных стихий. Успех паттерна даёт
  бонусную каплю (`SequenceCompleted`), ошибка — минус 5 порций и сброс паттерна.
- `GameController.Update()` дополнительно реализует «Смотрителя» (AutoTap):
  `1 / level` сек → тап по случайной активной стихии.
- `GameController.ToggleActive(Element)` (`GameController.cs:141-156`) ограничивает
  активные стихии двумя, но **не имеет вызывающих вообще** — см. §11.

### 5.2 Мерж-лестница тиров 1–11 (`BirthLogic` + `MergeLogic`)

Это ядро игры. Правило: **два одинаковых узла = узел тира +1**, а тип узла жёстко
задаётся тиром (не счётчиком слияний, не рандомом):

| Тир | Узел | Редкость | Подпись в ячейке |
|---:|---|---|---|
| 1 | Капля | — | КАПЛЯ 1 |
| 2 | Капля | — | КАПЛЯ 2 |
| 3 | **Чаммик** | Обычный | ТИР 3 |
| 4 | Яйцо | — | ЯЙЦО 4 |
| 5 | **Чаммик** | Необычный | ТИР 5 |
| 6 | Яйцо | — | ЯЙЦО 6 |
| 7 | **Чаммик** | Редкий | ТИР 7 |
| 8 | Яйцо | — | ЯЙЦО 8 |
| 9 | **Чаммик** | Эпический | ТИР 9 |
| 10 | Яйцо | — | ЯЙЦО 10 |
| 11 | **Чаммик** | Легендарный | ТИР 11 · ПРЕДЕЛ |

Ключевые API (`GameLogic.cs:350-448`):

- `BirthLogic.IsChammikTier(int tier) => tier >= 3 && (tier & 1) == 1`;
  `IsEggTier(int tier) => tier >= 4 && (tier & 1) == 0`.
- `BirthLogic.NodeForTier(DropKey resource, int tier, int mergeCount)` — единственная
  точка, где создаётся тип узла; используется и в мерже, и в миграции сейвов.
- `BirthLogic.CanMerge(MergeNode a, MergeNode b)`: равны `Tier`, `IsEgg`, `IsChammik`,
  `EggLevel`, `ChammikLevel`; запрещено `a.IsChammik && a.Tier >= MaxTier`.
- `BirthLogic.CanMix(MergeNode a, MergeNode b)`: `CanMerge` + оба `IsChammik` + разные
  НЕ-гибридные ресурсы. Это и есть «разные стихии не мержатся, только разные Чаммики».
- `BirthLogic.ResolveSpecies(MergeNode node)` → `ChammikCatalog.SpeciesId(node.Resource,
  node.Tier)` с проверкой `ById != null`. **Ротации по каталогу нет**: Пламя тира 3
  ВСЕГДА даёт `pure_Flame_3`; Вода из Пламени не родится.
- `MergeLogic.Merge(MergeState, fromX, fromY, toX, toY)`: `mixed = !from.Resource.Equals(
  to.Resource)`; проверка `mixed ? CanMix : CanMerge`; `nextTier = from.Tier + 1`;
  `mergedCount = Math.Max(from.MergeCount, to.MergeCount) + 1 + (mixed ? HybridMergeUp : 0)`;
  `resource = mixed ? DropKey.Of(from.Resource.Element, to.Resource.Element) : from.Resource`;
  `state.TotalMerges++`; результат `NodeForTier(...)`; исходная клетка очищается.
  Возвращает `null` при любой несовместимости (и НЕ трогает поле).
- `MergeLogic.PlaceDrop(MergeState, DropKey, x, y)`: только в пустую клетку, тир 1.
- Цепочка из 1024 капель тира 1 = 1023 слияния = Легендарный Чаммик тира 11
  (проверено симуляцией). Разные капли/яйца/тиры/типы узлов не мержатся.

### 5.3 Рождение Чаммика и коллекция (`GameController.HandleMergedNode`)

`GameController.Merge(...)` (`GameController.cs:172-180`) вызывает
`HandleMergedNode(merged, toX, toY)` только если нет висящего `PendingBirthSpeciesId`.

- Вид определяется `BirthLogic.ResolveSpecies(node)`; если `null` — ничего.
- **Тир 11 (предел):** новый вид → `DiscoveredChammikIds.Add`, `SpeciesOf`,
  `SessionChammiks++`, `OnChammikBorn`; дубликат → опыт. Затем
  `Progress.Merge.SetCell(x, y, null)` и `return` — **окно рождения НЕ показывается**,
  Чаммик сразу уходит в коллекцию и исчезает с поля.
- **Тиры 3/5/7/9, новый вид:** выставляются `PendingBirthSpeciesId`, `PendingBirthNode`,
  `PendingBirthX/Y`, `SessionChammiks++`, `OnChammikBorn?.Invoke(speciesId)`.
  `MergeScreen` рисует модальное окно «Новый вид» с именем, редкостью, описанием,
  загадкой и кнопками «В коллекцию · вечный бафф» / «Оставить на поле для мержа».
- **Дубликат вида** (тиры 3/5/7/9): `sp.Exp += DuplicateExpForTier(tier)`, затем
  `while (sp.Exp >= sp.Level && sp.Level < 5) { sp.Exp -= sp.Level; sp.Level++; }`.
  Окна нет, Чаммик остаётся на поле.
- `ResolveBirth(ChammikFate fate)`: `Collect` → `SetCell(x,y,null)`; `Continue` → оставить.
  Оба сбрасывают Pending* и сохраняются. `CancelBirth()` снимает зависшее окно
  (например, если каталог обновился).
- Если в `MergeScreen.DrawBirthWindow` вид не найден или id разошёлся — вызывается
  `gc.CancelBirth()` (защита от «вечного» окна).

### 5.4 Каталог видов (`ChammikCatalog.cs`)

`static All` = 75 `ChammikSpecies { Id, Name, DropKey Resource, int Threshold, Rarity,
Description, Mystery }`; `_byId`; `ById(string)`, `Find(DropKey,int)`.
`SpeciesId(DropKey, int tier)` → `pure_Flame_3` / `hybrid_Flame_Spring_5` и т.п.

- 5 чистых комбинаций × 5 тиров — ПОЛНОЦЕННЫЕ имена + лор + загадки.
  Пламя: Пламенный феникс / Лавовый дракончик / Магмовый дракон /
  Феникс возрождения / Пепельный архонт. Вода: Росинка-непоседа / Речной хорёк /
  Водяной дракон / Хранительница глубин / Матерь океанов. Ветер: Ветрокрыл /
  Облачный бараш / Смерч-птенец / Повелитель бурь / Дыхание небес. Камень:
  Камнешлёп / Кристальный крот / Гранитный голем / Сердце горы / Страж недр.
  Молния: Искряшка / Грозовой светляч / Шторм-жук / Молниеносный дракон / Громовержец.
- 10 гибридных пар × 5 тиров — **заглушки** «Гибрид A-B 1..5»,
  «Гибрид стихий A и B.», «Загадка гибрида пока не раскрыта.» (Фаза 4, не трогали
  по прямому указанию пользователя: «Оставь пока заглушки»).
- `AllHybridPairs()` = 10 неупорядоченных пар из 5 стихий.

### 5.5 Сброс (prestige) и мета-дерево

- `ResetLogic.ComputePoints(int totalMerges, int chammikCount, int epicCount)` =
  `merges*1 + chammiks*5 + epics*25`. `GameController.ComputeResetPoints()` берёт
  `TotalMerges - SessionStartMerges`, `SessionChammiks` и число Эпических видов из
  `DiscoveredChammikIds`. `GetSessionSummary()` → `{ Chammiks, Merges, Drops }`
  для окна сводки (Esc).
- `Reset()` сохраняет коллекцию/стихии/мета, `RefundMeta()` возвращает все `SpentPoints`,
  чистит `Meta.Nodes` и сбрасывает стихии до одной Пламя.
- `BuyMetaNode(string key)`: `cost = def.CostPerLevel * (level + 1)`, списывает
  `ResetPoints`, пишет `Meta.Nodes[key]`, для узлов стихий зовёт `UnlockElement`,
  затем `RebuildLogic()` (пересоздаёт TapLogic/MergeLogic + `ApplyFieldSize()`).
- `MetaTree.Nodes` — 14 узлов в 4 линиях (`GameLogic.cs:186-205`):
  - **active**: Скорость шкалы (+15%/ур, max5, цена1), Сила тапа (+1 порция, max5, 2),
    Частота событий (+20%, max3, 2), Шанс гибрида (+3%, max5, 2).
  - **passive**: Лимит оффлайна (+2ч, 2ч→10ч, max4, 1), Скорость оффлайна (+10%,
    20%→60%, max4, 1), Смотритель (+1 тап/сек, max3, 3).
  - **synth**: Размер поля (4×4→5×5→6×6, max2, 3), Гибридные слияния (+1 к
    `mergeCount` при смешивании, max3, 2), Ранний порог (max1, 4 — **баланс перка
    пока не настроен**, описание заглушка; перки трогать не велено).
  - **elements**: Стихия Вода (1), Ветер (2), Камень (3), Молния (4).
- Ключи: `tap_speed`, `tap_power`, `mini_event_freq`, `hybrid_chance_up`, `offline_cap`,
  `offline_rate`, `auto_tap`, `field_size`, `hybrid_merge_up`, `threshold_minus`,
  `unlock_element_2..5`.

### 5.6 Оффлайн-жатва (`ClaimOfflineHarvest`, `GameController.cs:360-385`)

Вызывается один раз в `GameUI.Start()`; тост «Пока вас не было: +N капель» на 6 сек.
Если `elapsed < 60000` мс → 0. `capMs = (2 + OfflineCap*2) * 3600000`,
`rate = 0.2f + OfflineRate*0.1f`, `dropsGained = (int)((min(elapsed,capMs) / 10000) * rate)`.
Капли начисляются **каждой** разблокированной чистой стихии; `LastSavedAtMs = now`.

---

## 6. Пользовательский интерфейс (IMGUI)

**`GameUI`** (`Assets/Scripts/UI/GameUI.cs`) создаёт 6 экранов в `Start()` в порядке:
`TapScreen` (0, «Игра»), `MergeScreen` (1, «Чертёж»), `UpgradeScreen` (2, «Улучшения»),
`CollectionScreen` (3, «Книга»), `TreeScreen` (4, «Перерождение»), `DebugScreen` (5, «Отладка»).
Константы `TapIndex..DebugIndex`; `PhoneTabs = 4`; `NavPhoneTabToScreen(i)` маппит
4 телефонных таба + «Ещё» → `RebirthIndex`. `GameUI.Instance`, `GoTo(int|string)`,
`OpenSettings()`, `OpenDailyReward()` — публичные точки для кнопок экранов.

**Оверлеи (модалки, `ModalBase`):** `OnboardingOverlay` (1-й запуск),
`DailyRewardOverlay` (новый день), `BirthOverlay` (по `OnChammikBorn`),
`SettingsOverlay` (шестерня в шапке). Все рисуются в `GameUI.OnGUI()` ПОСЛЕ
экрана/навигации; пока любая открыта, `GUI.enabled=false` для игрового слоя.
`BirthOverlay` закрыть крестиком нельзя — судьба Чаммика выбирается явно.
`LateUpdate` открывает награду сразу после онбординга.

- Навигация — плавающий скруглённый бар снизу; `int visible = _currentScreen == DebugIndex
  ? _screens.Count : Mathf.Min(DebugIndex, _screens.Count);` → **обычно 4 вкладки**,
  5-я появляется только пока открыт Debug (чтобы не ломать референс с 4 табами).
  На телефоне иконка сверху + подпись снизу, на десктопе иконка слева от подписи.
- Хоткеи (`Update`, InputSystem): `1..5` — тап по разблокированным стихиям,
  `R` → «Перерождение», `F8` → 9:16-превью на десктопе, `F9` → Debug,
  `Esc` → закрыть модалку / сводка сессии. `if (_currentScreen >= _screens.Count)
  _currentScreen = 0;` — защита от выхода за диапазон.
- `UIAnchors.Begin/End` (F8) через `GUI.matrix` масштабирует 360×640 в окно;
  `Layout.SafeRect` в превью возвращает `UIAnchors.LogicalFrame`, поэтому все
  существующие экраны автоматически вписываются в рамку телефона. Вне превью —
  identity, реальное устройство не затронуто.
- `OnGUI()`: `UIStyles.ApplySkin()`, затем `GUI.enabled = wasEnabled && !_showSummary`
  вокруг экрана/оверлея/навигации/тоста — **защита от кликов сквозь модалку**;
  после восстановления рисуется `_showSummary` (scrim `new Color(0.105f, 0.135f,
  0.205f, 0.30f)` + центрированная по safe area стеклянная карточка).
- `Layout.SafeRect` переводит `Screen.safeArea` из координат «снизу-влево» в IMGUI
  «сверху-влево»; `ColumnWidth`, `ColumnX`, `IsPhone`, `TopGap` — всё через него.

**`ScreenBase`** — общая «рука»: `DrawBackdrop`, шапка-пилюля (`DrawTopBar`: аватар с
`IconKind`, пилюля капель `GlyphId.Drop`, пилюля очков сброса `GlyphId.Reset` + бейдж),
`GUILayout.BeginArea` + `BeginScrollView` (полосы прокрутки скрыты).
`Card(UITheme t, Action body, float radius = Tokens.RadiusCard, Color? tint = null,
int padTop = 16, bool outlined = true)` использует кэш
`Dictionary<(Color, Color, float, int), GUIStyle> CardStyles` с
`normal.background = UIGfx.RoundTexture(fill, stroke, radius)`.
`HintPill(UITheme, string, Color? accent = null, GlyphId icon = GlyphId.Info)` — 44 px;
`ConfirmHeader(UITheme, string, Color)` — Warning + подпись для разрушающих действий;
`Spaced(string)` — ЗАГЛАВНЫЕ + тонкий пробел U+2009; `FormatCount(long)` → K/M.

**КРИТИЧНО (не повторяй старую ошибку):** в runtime `GUILayout.BeginVertical(style)`
возвращает **void**, в отличие от `EditorGUILayout.BeginVertical`. `GUILayout.Space`
должен вызываться безусловно (и в Layout, и в Repaint), иначе вёрстка «прыгает».
А `UIGfx.Panel` обязан рисоваться в координатах назначения через
`GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
fill * GUI.color, 0f, radius)` с `radius = Mathf.Clamp(radius, 0f,
Mathf.Min(rect.width, rect.height) * 0.5f)`. Попытка растянуть круглую-nine-slice
маску давала «линзы» и растянутые формы — это уже исправляли, не возвращай.

**Экраны:**
- `TapScreen` — карточка инвентаря с чипами капель, подсказка, круги стихий
  (диаметр `Mathf.Clamp(..., 76f, 142f)`, по 3 в ряд). Разблокированный круг **сразу
  тапабелен** (`GUI.Button(disc, ...) → gc.Tap(e)`), отдельной полосы «Тапнуть» нет.
  На круге: иконка `ElementGlyph(e)`, число шкалы, `/50`, имя. `DrawOverlay` рисует
  окно «Повторите последовательность».
- `MergeScreen` — инвентарь с авто-выкладкой (`AutoPlaceDrop` ищет первую пустую
  клетку), сетка 4×4 (`_cellSize` <= 92, gap <= 10), drag&drop на `MouseDown/MouseDrag/
  MouseUp` (клон узла, hover-подсветка Success/Danger, призрак с иконкой).
  `CanDropOn` = `target.Resource.Equals(_dragNode.Resource) ? BirthLogic.CanMerge :
  BirthLogic.CanMix`; пустая клетка → перемещение, занятая → `gc.Merge(...)`.
  Подсказка: «Лестница тиров: 2 капли → Чаммик 3 → яйцо 4 → … → Легендарный 11».
  Окно рождения: крупная иконка `GlyphId.Chammik` (IconXl), имя, чип редкости, лор,
  загадка, две кнопки судьбы.
- `CollectionScreen` — «ОТКРЫТО n / 75», прогресс-бар, карточки всех 75 видов.
  Найденный: аватар в цвете стихии + `GlyphId.Chammik`, уровень/опыт, лор.
  Ненайденный: `GlyphId.Lock` и подсказка «доведите цепочку X до тира N» (знак
  вопроса убран).
- `TreeScreen` — очки сброса, «Сбросить прогресс» / «Откатить вложения» с
  подтверждением, карточка «Сохранение» → «Удалить сохранение…» с двухшаговым
  подтверждением и тостом успеха (`GlyphId.Check`, 4 сек), затем 4 линии мета-дерева
  с пилюлями уровней и кнопками «Купить N» / «МАКС».
- `DebugScreen` (F9) — +10 капель / +10 гибрид / +10 очков / Все стихии / Бомба /
  Последовательность / Мгновенный сброс / Очистить сейв / Сохранить сейчас + панель
  состояния. Название «Отладка», значения на русском, «×» вместо кракозябр.

---

## 7. Дизайн-система (подробности — `DESIGN.md`)

**Тёплая светлая тема (обновлено 2026-11-08).** `UITheme.Root`: Back `#FBF8F3`,
Card white @0.96, Sunken `#F1EDE6`, Stroke `#DBD2C4`@0.72,
Accent (тёплое золото) `#C98A3C`, Neon (мята) `#2F7D6E`, Text `#24262B` (14.6:1),
TextDim `#565B66` (6.8:1), TextMute `#6A707C` (5.2:1), Success `#1E7A52`,
Danger `#C0504D`. Варианты `Game/Merge/Book/Laws/Upgrade/Debug` через
`Overlay(...)` — меняют только акценты, не поверхности. `UITokens` (`UIFx.cs`)
дублирует тёплые токены для новых компонентов.

**Цвета стихий** (`UIStyles.cs:34-46`, проверены по ui-ux-pro-max):
Пламя `#DC2626` / чернила `#991B1B`; Вода `#2563EB` / `#1E40AF`;
Ветер `#22C55E` / `#166534`; Камень `#B45309` / `#92400E`;
Молния `#7C3AED` / `#5B21B6`. Редкости: 3 `#52617A`, 5 `#14855C`, 7 `#296EB8`,
9 `#7545B8`, 11 `#B86E14`.

- `ResourceColor(DropKey)` для гибридов смешивает **в HSV по кратчайшей дуге**
  (`HybridColor`), не в RGB: Пламя+Вода → `#C41AE4`, а не грязный `#814589`.
- `TierFill(DropKey, int tier)` (`UIStyles.cs:450-458`): оттенок и насыщенность
  ФИКСИРОВАНЫ (`sat = clamp(sat*1.06, 0.82, 0.95)`), линейно падает только Value:
  `v * (1 + (0.34 - 1) * t)`, `t = (clamp(tier,1,11)-1)/10`. Тир 1 — чистый
  насыщенный цвет, тир 11 — ~34% яркости. Белый НЕ подмешивается (иначе «розовый
  Пламя» и грязные полутона — это уже чинили).
- `TierText(Color fill)` выбирает максимум WCAG-контраста между тёмным
  `(0.02, 0.025, 0.035)` и белым; минимум по всей лестнице **4.79:1**.
  Рамка ячейки `Color.Lerp(fill, ResourceColor(node.Resource), 0.55f)` остаётся
  насыщенной.
- Редкость и состояние **никогда не передаются только цветом**: рядом всегда
  иконка и текстовая подпись (КАПЛЯ/ЯЙЦО/ТИР, чип редкости).

**Токены** (`Tokens`, `UITheme.cs:113-140`): `Space1..6 = 4/8/12/16/22/30`;
`RadiusCard=26`, `RadiusInner=18`, `RadiusChip=13`, `RadiusPill=999`;
`FontDisplay=24`, `FontTitle=17`, `FontBody=13`, `FontCaption=10`, `FontMicro=9`;
`IconSm=16`, `IconMd=20`, `IconLg=28`, `IconXl=56`. Тач-цели ≥44/48, зазоры ≥8 px.
Размеры иконок берутся ТОЛЬКО из токенов.

**Иконки** (`enum GlyphId`, `UITheme.cs:143-150`): 20 контурных пиктограмм + `None`.
`None=0, Flame, Water, Wind, Stone, Spark, Hybrid, Drop, Egg, Chammik, Pinnacle, Tap,
Blueprint, Book, Rebirth, Sliders, Info, Lock, Check, Warning, Reset`.
Каждая — полилинии/окружности/точки в нормализованных координатах 0..1 (`v=0` сверху),
растеризуется в кэшированную 96×96 SDF-текстуру; `halfStroke = clamp(1/bucket,
0.018, 0.10)` даёт ~2 px обводки при любом размере; бакеты `{12,16,22,32,56}`.
`GlyphCoverage(GlyphId, float u, float v, float halfStroke)` — ЧИСТАЯ функция (её
можно тестировать вне Unity), `Glyph(Rect, Color, GlyphId)` — отрисовка.
Один стиль, одна толщина, без эмодзи и без смешения залитых/контурных форм.
Маппинг в `UIStyles`: `ElementGlyph(Element)`, `ResourceGlyph(DropKey)`
(Hybrid или ElementGlyph), `NodeGlyph(MergeNode)` → Egg | Chammik | Pinnacle (тир 11) | Drop.

**Происхождение иконок (важно по AGENTS.md):** база `icons.csv` скилла ui-ux-pro-max
содержит 105 Phosphor-иконок и **не имеет** стихийных/игровых совпадений (16 запросов
`--domain icons` дали 0 результатов). Поэтому набор спроектирован по правилам
`pro-rules.md` / `quick-reference.md`, а НЕ «подобран из базы» — не заявляй обратное.

**Проверенный скилл в раунде 2026-11-08:** `--design-system` дал STYLE
**Claymorphism** (soft 3D, двойные тени, rounded 16–24 px, soft press 200 ms,
«best for casual games») — релевантно; pattern «Hero + Testimonials» и палитра
`#EC4899` — **нерелевантны для игрового экрана и не применялись**. Применённые
правила: 44/48 тач-цели, ≥8 px зазоры, tap feedback 80–150 ms, reduced motion,
контраст ≥4.5:1, press без сдвига вёрстки, safe area, ≤5 табов, цвет не единственный
индикатор. Приоритет скилла: доступность → тач → производительность → стиль →
вёрстка → типографика/цвет → анимация → формы → навигация → графики.

---

## 8. Как собирать и проверять

**Полная компиляция игровых исходников (без запуска Unity):**

```
& "C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor/Data/DotNetSdk/dotnet.exe" \
  "C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor/Data/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll" \
  "@Temp/UIRepairCheck.rsp"
```

`Temp/UIRepairCheck.rsp` собирается из
`Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp` (605 строк, 14 игровых .cs
в строках 578–591): замени `-out:` на `"Temp/UIRepairCheck.dll"`, `-refout:` на
`"Temp/UIRepairCheck.ref.dll"`, **и допиши 7 новых UI-файлов** (`UIFx.cs`,
`ModalBase.cs`, `OnboardingOverlay.cs`, `DailyRewardOverlay.cs`, `BirthOverlay.cs`,
`SettingsOverlay.cs`, `UpgradeScreen.cs`) — в текущем rsp они уже добавлены после
последнего `Assets/Scripts/UI/*.cs`. **Каталог `Temp/` периодически полностью
удаляется Unity** — харнессы надо пересоздавать. На диске только SDK `8.0.318`.

**Собранный билд обновляется копированием DLL:**
`cp Temp/UIRepairCheck.dll Builds/Faunaria_Data/Managed/Assembly-CSharp.dll`.
Запуск: `./Builds/Faunaria.exe -screen-width 480 -screen-height 900 -screen-fullscreen 0`.
Скриншоты живого окна — inline PowerShell `Add-Type` + `PrintWindow(flags=2)`
(`.ps1`-файлы заблокированы политикой; `CopyFromScreen` может схватить чужое окно).
**Проверено 2026-11-08:** EXIT=0, 0 исключений в Player.log, визуально проверены
Игра / Чертёж / Улучшения / Книга / Перерождение / Настройки / Награда / Онбординг.

**Ожидаемый результат:** `EXIT=0`, ошибок нет. Допустимые ПРЕДУПРЕЖДЕНИЯ (не
регрессии, не исправлять без отдельной задачи):
- `CS0618` — `Object.FindFirstObjectByType<T>()` устарел,
  `Assets/Scripts/Core/GameBootstrap.cs(20,17)`;
- `UAC1015` — Dictionary не сериализуется: `Nodes` (`GameLogic.cs:148`), `Scales`
  (`:28`), `Drops` (`:29`).

**Симуляции** (чистый .NET, `-target:exe`, `Sim.runtimeconfig.json` с net8.0
`rollForward: LatestMinor`; рядом с `Sim.dll` надо положить 5 UnityEngine DLL из
`C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor/Data/Managed/UnityEngine/`:
CoreModule, IMGUIModule, TextRenderingModule, JSONSerializeModule, InputLegacyModule,
иначе `FileNotFoundException: UnityEngine.CoreModule`):
- `Temp/BirthSim` — **57/57 PASS**: лестница 1–11, 1024 капли → тир 11, пределы,
  смешение, дубликаты, миграция сейвов, каталог 75 видов.
- `Temp/ColorSim` — **27/27 PASS**: точные hex баз, монотонное затемнение,
  WCAG ≥4.5, насыщенные гибриды.
- `Temp/IconSim` — **84/84 PASS**: 20 глифов, SDF-покрытие, уникальность,
  масштабирование штриха.
- `RegressSim` — **41/41 PASS** (минимум контраста текста ячеек 4.7888:1).

**Визуальная проверка:** редактор Unity на момент написания **ЗАКРЫТ**
(shutdown 07.11.2026 20:27). Для живых скриншотов использовался inline PowerShell
`Add-Type` + `PrintWindow(flags=2)`; `.ps1`-файлы заблокированы политикой выполнения,
поэтому только inline-команды. Синтетические клавиатурные события (`SendKeys`,
`keybd_event`) **не доходят** до `UnityEngine.InputSystem.Keyboard.current` в этом
окружении — проверяй хоткеи кодом/компиляцией, а клики — `mouse_event`.
Цвета и иконки в последних раундах проверялись рендером из СКОМПИЛИРОВАННОГО кода
(`UIGfx.GlyphCoverage`, `UIStyles.TierFill`), а не эмуляцией.
Никаких Probe-файлов в `Assets/Scripts` не осталось; сейв в реестре не изменялся.

---

## 9. История решений (почему код именно такой)

1. **Старт:** UI был сломан другими агентами; восстановлен по 7 референсам
   (коммит `83c1192`). Ключевые починки: геометрия `UIGfx.Panel`, кэш стилей `Card`,
   `Layout.SafeRect`, предотвращение кликов сквозь модалку.
2. **Светлая тема** (`b0f4fb2`): пользователь попросил светлые цвета, круги стихий
   без отдельных карточек и переименовать вкладку «Законы» → «Перерождение».
   Промежуточная v3 растягивала круглую маску → «линзы»; откатили на проверенную v2
   и заменили только палитру (v4).
3. **Рождение Чаммиков:** сначала сделали глобальный счётчик «каждые 3 слияния»,
   затем «каждые 3 слияния комбинации» (3/6/9/12) с ротацией видов. Пользователь
   отверг оба варианта и дал точную лестницу: **2 одинаковые капли → следующий тир;
   Чаммики на 3/5/7/9/11; яйца на 4/6/8/10; 11 тир — предел**. Реализовано
   детерминированно: вид = f(комбинация, тир), без ротации и без каденций. Отсюда
   «лишние» `MergeCounters` в `MergeState` и `SaveMigration` (`_8`→`_7`, `_10`→`_9`).
   Прямые указания, которые всё ещё действуют: «Разные стихии не мержатся, только
   разные чаммики», «Оставь пока заглушки» (гибриды), «Оставь Воду и Молнию»,
   «Перки пока не трогай, их потом».
4. **Смешение Чаммиков:** раньше `MixEggs` принимал только яйца и не вызывался из UI
   — цепочка была недостижима. Теперь `BirthLogic.CanMix` разрешает два разных чистых
   Чаммика одного тира → гибридное яйцо тира +1; `GameController.MixEggs` удалён.
5. **Сброс сейва:** Debug-экран был недостижим (`Mathf.Min(4, …)` + клэмп индекса).
   Добавили карточку «Сохранение» на «Перерождение» с подтверждением и F9-тоггл.
6. **Цвета тиров:** первая версия смешивала белый и интерполировала RGB к чёрному →
   «розовый Пламя» и грязные тёмные оттенки. По скиллу ui-ux-pro-max заменено на
   насыщенные базы + HSV-рамп только по Value.
7. **Иконки/полировка (последний раунд):** единый `GlyphId`, убраны эмодзи,
   кракозябры `?` → `×`, хардкод `#4C5D78` → `ColorUtility.ToHtmlStringRGB(t.TextMute)`,
   мёртвый `NavTitle` удалён, `DESIGN.md` переписан. Коммит `880fbf7` был СДЕЛАН
   ДО этих правок по просьбе пользователя; сами правки иконок — **не закоммичены**.

---

## 10. Git-состояние

`HEAD = 880fbf7` «Привести UI и игровую логику к референсам: светлая тема, лестница
тиров, палитра, сброс сейва» (17 файлов, +962/−347). Цепочка:
`880fbf7 → b0f4fb2 → 83c1192 → 59b0abb`.

**Не закоммичено (связная работа, можно коммитить отдельно):** 10 файлов
`Assets/Scripts/UI/{CollectionScreen,DebugScreen,GameUI,MergeScreen,ScreenBase,
TapScreen,TreeScreen,UIStyles,UITheme}.cs` + `DESIGN.md` (иконки/полировка,
~+676/−566 вместе со смежными правками).

**НЕ трогать и НЕ коммитить без разбора (чужое/несвязанное):** удалённые
`Assets/Editor/*` (`HubForceResolve.cs` и `.meta`), изменённые
`Assets/Settings/UniversalRP.asset`,
`Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`,
`Assets/Welcome/2d-template.png`, `ProjectSettings/EditorBuildSettings.asset`,
`ProjectSettings/ProjectSettings.asset`,
`ProjectSettings/Packages/com.unity.learn.iet-framework/Settings.json`,
`?? ProjectSettings/Packages/com.unity.ai.assistant/`, а также `shot.png`,
`shot2.png`, `shot3.png`, `shot4.png` — это **скриншоты Dota 2, НЕ референсы игры**,
не использовать как доказательство по UI.

---

## 11. Известные ограничения и TODO (читай перед правками!)

1. **`JsonUtility` не сериализует Dictionary** → теряются `Tap.Scales`, `Tap.Drops`,
   `Meta.Nodes` (UAC1015). После перезапуска инвентарь капель, шкалы и **уровни
   купленных перков** обнуляются, хотя очки сброса остаются. Потенциально крупный
   баг геймплея; решение — заменить словари на `List<...Entry>` по образцу
   `List<MergeCounter>` + миграция. Не делалось, потому что пользователь не просил.
2. **`GameController.ToggleActive(Element)` не имеет вызывающих вообще** (grep
   подтверждает: только объявление в `GameController.cs:141`). `UnlockElement()`
   добавляет стихию лишь в `UnlockedElements`, а `ActiveElements` навсегда остаётся
   `{Flame}`. Следствие: все разблокированные круги рисуются и кликаются, но
   `TapLogic.Tap` (`GameLogic.cs:229`) сразу возвращает `Progressed` для неактивной
   стихии → тап по Воде/Ветру/Камню/Молнии **ничего не даёт**, а ветка «2 активные
   стихии, 60/40, 15% гибридной капли» недостижима без Debug-экрана. Гибридные
   капли сейчас выдаёт только кнопка «+10 гибрид». Если нужно включать вторую
   стихию — добавь UI-переключатель, вызывающий `gc.ToggleActive(e)`.
3. **Гибридные виды — заглушки** (10 пар × 5 тиров): имена «Гибрид A-B N», лор
   «Загадка гибрида пока не раскрыта.». Фаза 4, оставлено по прямому указанию.
4. **`ThresholdMinus` («Ранний порог») инертен**: описание «Баланс перка будет
   настроен позже». `HybridMergeUp` влияет только на `mergeCount` при смешивании.
   Перки не трогать без команды.
5. **`MergeCounters` / `MergesOf` / `AddMerge`** — мёртвое наследие каденционной
   модели. Не источник рождения; при желании удалить вместе с миграцией.
6. **Расхождения в документах (код — истина):** `design/GDD.md:22-24,118-119` и
   `design/development-plan.md:24,28,130-131` всё ещё говорят «100 порций», «5%
   замедления», «1000 сессий»; в коде **50 порций / 2%**. Бриф
   `design/PROJECT_BRIEF.md:113-115` содержит старую KMP-палитру — актуальная в
   `DESIGN.md`. `development-plan.md` сохраняет исторические пункты про KMP/Compose/
   kotlinx.serialization — это план, не текущее состояние. `Assets/Scripts/README.md`
   в кодировке **Windows-1251** (read как UTF-8 падает) и строка 8 всё ещё говорит
   «UI/ — экраны (пока пусто)» — устарело.
7. **Скриншоты `shot*.png` в корне — Dota 2**, не референсы. Настоящие референсы
   только в `reference/photo_*.jpg`.
8. **Редактор Unity закрыт**; `Temp/` вычищается Unity. Любые харнессы/бэкапы
   (`Temp/*.rsp`, `Temp/*Sim`, бэкапы сейва) пересоздавать заново.
9. **F9 / хоткеи не проверены живым скриншотом** (синтетическая клавиатура не
   доходит до InputSystem в этом окружении) — проверены компиляцией и кодом.
   Полный сброс сейва при этом достижим МЫШЬЮ на «Перерождении».
10. **`PlayerPrefsException: Could not store preference value` в собранном билде**
    (Windows low integrity / политика реестра, ключ `HKCU\Software\DefaultCompany\Faunaria`
    не создаётся). Это ограничение окружения, НЕ баг кода: `GameController.Save()`
    всегда писал на каждое действие. С 2026-11-08 `Save/Load/ClearSave` и
    `FaunariaSettings.Persist` / `DailyReward.Claim` обёрнуты в `try/catch` с
    однократным `Debug.LogWarning`; игра работает в RAM, формат сейва не менялся.
    В нормальном окружении (редактор, устройство) сохранение работает как прежде.
11. **Новые ключи PlayerPrefs:** `faunaria_settings` (звук/вибрация/Reduced Motion/
    превью/флаг онбординга) и `faunaria_daily` (lastDayUtc, streak). Они НЕ в
    `PlayerProgress`, поэтому миграция сейва не затрагивается. Если реестр
    недоступен — настройки живут до выхода, онбординг показывается при каждом
    запуске (ожидаемо для этого окружения).

---

## 12. Правила работы для следующего агента

- Обязательные инструкции: `$DSH_HOME/AGENTS.md`. Любая задача, меняющая внешний вид
  или взаимодействие, **сначала грузит скилл `ui-ux-pro-max`** (`skill` tool) и
  соблюдает приоритет доступность → тач → производительность → стиль → вёрстка →
  типографика/цвет → анимация → формы → навигация → графики. Для новых экранов —
  `--design-system`, для точечного вопроса — один `--domain`. Поиск:
  `python "C:/Users/alexa/.dsh/skills/ui-ux-pro-max/scripts/search.py" "<query>"
  --domain <style|color|chart|landing|product|ux|typography|icons|gsap|react|web|google-fonts>
  [-p "Project Name"] [--full]`. Перед сдачей — чек-лист
  `references/pro-rules.md`. **Не выдавать направление за «проверенное скиллом»,
  если скрипт не вернул его** (правило 5 AGENTS.md) — пустой/нерелевантный результат
  помечать как fallback.
- Для Word/Excel/PPT/PDF/картинок — офисные скиллы, не самописные форматы.
- Не ломать проверенную геометрию `UIGfx.Panel` / `RoundTexture`, тёплую светлую
  тему, HSV-палитру тиров, WCAG-`TierText`, `GlyphId`, 44/48-цели и 8px-зазоры.
  Перед сдачей UI — чек-лист `references/pro-rules.md` скилла ui-ux-pro-max.
- Новые модалки наследовать от `ModalBase`; новые экраны — от `ScreenBase`.
  Анимации брать из `UIMotion`/`UIFx`, цвета — из `UITokens`/`UITheme.Root`.
  `FaunariaSettings.ReducedMotion` обязателен для любого нового движения.
- `design/UI_UX_SPEC.md` — источник истины по UX-решениям; обновлять вместе с кодом.
- Не добавлять эмодзи как структурные иконки, не хардкодить hex в разметке
  (используй `ColorUtility.ToHtmlStringRGB(token)`), не смешивать размеры иконок
  «от руки» — только `Tokens.Icon*`.
- При изменении правил рождения/каталога — обновляй `SaveMigration`, симуляции,
  `DESIGN.md`, `PROJECT_BRIEF.md`, `GDD.md`, `development-plan.md` и этот файл.
- Коммитить только связные файлы; не подмешивать чужие правки из §10.
- Команды компиляции/симуляций и ожидаемые предупреждения — §8. `Assets/Scripts/README.md`
  править только с учётом cp1251 (`[System.Text.Encoding]::GetEncoding(1251)`).

---

*Конец передаточного документа. При расхождении с кодом — править этот файл вместе
с кодом и уведомить следующего агента.*

