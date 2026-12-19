using System;
using System.Collections.Generic;
using EnemySystem;
using UnityEditor;
using UnityEngine;

namespace CoreSystem
{
    public sealed class ArcadeBalanceEditor : EditorWindow
    {
        internal const string ConfigPath = "Assets/_Presentation/Configs/ArcadeConfig.asset";

        [SerializeField] private int _tab, _profile, _archetype;
        [SerializeField] private int _first = 1, _count = 30, _seed = 42;
        [SerializeField] private int _testProfile, _testArchetype;
        private ArcadeConfig _config;
        private SerializedObject _data, _progression, _melee, _ranged;
        private Vector2 _page, _table, _previewScroll;
        private WaveParameters[] _preview;
        private string _warning;

        [MenuItem("Tools/One Man Army/Arcade Balance Editor")]
        public static void Open() => GetWindow<ArcadeBalanceEditor>("Arcade Balance Editor");

        private void OnEnable()
        {
            minSize = new Vector2(740, 540);
            Undo.undoRedoPerformed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            DisposeEditors();
        }

        private void DisposeEditors()
        {
            _data?.Dispose();
            _progression?.Dispose();
            _melee?.Dispose();
            _ranged?.Dispose();
        }

        private static SerializedObject LoadSettings(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Presentation/Configs/" + name + ".asset");
            return asset ? new SerializedObject(asset) : null;
        }

        private void Refresh()
        {
            DisposeEditors();
            _config = AssetDatabase.LoadAssetAtPath<ArcadeConfig>(ConfigPath);
            _progression = LoadSettings("ProgressionConfig");
            _melee = LoadSettings("MeleeEnemyConfig");
            _ranged = LoadSettings("RangedEnemyConfig");
            _data = _config ? new SerializedObject(_config) : null;
            Invalidate();
        }

        private void Invalidate()
        {
            _preview = null;
            _warning = _config ? ValidateConfig(_config) : null;
            Repaint();
        }

        private void OnGUI()
        {
            if (!_config)
            {
                EditorGUILayout.HelpBox("Нужен файл " + ConfigPath, MessageType.Error);
                if (GUILayout.Button("Обновить")) Refresh();
                return;
            }

            float width = EditorGUIUtility.labelWidth;
            try
            {
                EditorGUIUtility.labelWidth = 260;
                DrawWindow();
            }
            finally
            {
                EditorGUIUtility.labelWidth = width;
            }
        }

        private void DrawWindow()
        {
            _data.UpdateIfRequiredOrScript();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Аркада", EditorStyles.boldLabel, GUILayout.Width(80));
                GUILayout.Label($"{_config.Profiles.Count} профилей  /  {_config.Archetypes.Count} архетипов");
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Показать ассет", EditorStyles.toolbarButton))
                    EditorGUIUtility.PingObject(_config);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("Сохранить", EditorStyles.toolbarButton))
                    {
                        GUI.FocusControl(null);
                        Save();
                    }
            }

            GUILayout.Space(6);
            int next = GUILayout.Toolbar(_tab, new[] { "Общие", "Профили", "Архетипы", "Генерация", "Быстрый тест", "Награды" });
            if (_tab != next)
            {
                _tab = next;
                _page = _table = Vector2.zero;
                GUI.FocusControl(null);
            }
            GUILayout.Space(6);
            if (_warning != null) EditorGUILayout.HelpBox(_warning, MessageType.Warning);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (_tab == 3 || _tab == 4)
                    DrawSimulation();
                else
                {
                    _page = EditorGUILayout.BeginScrollView(_page);
                    if (_tab == 0) DrawSettings();
                    else if (_tab == 5) DrawEconomy();
                    else DrawList(_tab == 1);
                    EditorGUILayout.EndScrollView();
                }
            }

            if (_data.ApplyModifiedProperties()) Invalidate();
        }

        private void Save()
        {
            if (_data.ApplyModifiedProperties()) Invalidate();
            AssetDatabase.SaveAssetIfDirty(_config);
            if (_progression != null) AssetDatabase.SaveAssetIfDirty(_progression.targetObject);
            if (_melee != null) AssetDatabase.SaveAssetIfDirty(_melee.targetObject);
            if (_ranged != null) AssetDatabase.SaveAssetIfDirty(_ranged.targetObject);
        }

        private void DrawEconomy()
        {
            if (_progression == null || _melee == null || _ranged == null)
            {
                EditorGUILayout.HelpBox("Проверьте ProgressionConfig, MeleeEnemyConfig и RangedEnemyConfig в папке Configs.", MessageType.Error);
                return;
            }

            void Rewards(SerializedObject enemy, string label)
            {
                enemy.UpdateIfRequiredOrScript();
                EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
                var gold = enemy.FindProperty("Gold");
                gold.intValue = Mathf.Max(0, EditorGUILayout.IntField("Золото за убийство", gold.intValue));
                EditorGUILayout.PropertyField(enemy.FindProperty("Experience"), new GUIContent("Опыт за убийство"));
                enemy.ApplyModifiedProperties();
            }

            Rewards(_melee, "Ближний бой");
            Rewards(_ranged, "Стрелки");
            EditorGUILayout.HelpBox("Награды умножаются на коэффициенты волны и округляются до целого. Опыт начисляется сразу, золото — при подборе или победе.", MessageType.Info);
            _progression.UpdateIfRequiredOrScript();
            void Field(string name, string label) =>
                EditorGUILayout.PropertyField(_progression.FindProperty(name), new GUIContent(label));

            Field("FirstLevelExperience", "Опыт для уровня 2");
            Field("ExperienceIncrease", "Прибавка к цене уровня");
            Field("MaxLevel", "Максимальный уровень");
            Field("PointsPerLevel", "Очков за уровень");
            EditorGUILayout.LabelField("Монеты", EditorStyles.boldLabel);
            Field("AttractionRadius", "Радиус притяжения");
            Field("PickupRadius", "Радиус подбора");
            Field("AttractionSpeed", "Скорость притяжения");
            Field("Acceleration", "Ускорение");
            if (_progression.FindProperty("PickupRadius").floatValue > _progression.FindProperty("AttractionRadius").floatValue)
                EditorGUILayout.HelpBox("Радиус подбора больше радиуса притяжения. Подбор будет мгновенным.", MessageType.Warning);
            _progression.ApplyModifiedProperties();
        }

        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Порядок волн", EditorStyles.boldLabel);
            Setting("WavesPerProfile", "Волн на профиль");
            Setting("RotationSize", "Последних профилей в ротации");
            Setting("UseArchetypes", "Включить архетипы");
            EditorGUILayout.HelpBox("Первая волна стандартная. После линейной части последние профили перемешиваются без повторов на границах. Базовые интервалы групп заданы на объекте Waves в CombatSandbox.", MessageType.Info);
            Setting("ScaleEndless", "Включить рост");
            using (new EditorGUI.DisabledScope(!_data.FindProperty("ScaleEndless").boolValue))
            {
                Setting("WavesPerIncrease", "Волн между повышениями");
                Setting("HealthIncrease", "Прирост HP за шаг (0,05 = 5%)");
                Setting("DamageIncrease", "Прирост урона за шаг");
                Setting("MaxHealthScale", "Предел роста HP ×");
                Setting("MaxDamageScale", "Предел роста урона ×");
            }
            Setting("EnemyCap", "Одновременно живых врагов");
            Setting("SpawnRateCap", "Частота спавна ×");
            Setting("SpeedCap", "Скорость ×");
            Setting("HealthCap", "Здоровье ×");
            Setting("DamageCap", "Урон ×");
        }

        private void Setting(string property, string label) =>
            EditorGUILayout.PropertyField(_data.FindProperty(property), new GUIContent(label));

        private void DrawList(bool profiles)
        {
            var list = _data.FindProperty(profiles ? "Profiles" : "Archetypes");
            ref int selected = ref (profiles ? ref _profile : ref _archetype);
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, list.arraySize - 1));
            _table = EditorGUILayout.BeginScrollView(_table, GUILayout.Height(185));
            using (new EditorGUILayout.HorizontalScope())
            {
                Cell("Название", 135);
                Cell(profiles ? "Волны" : "С волны", 80);
                Cell(profiles ? "Секунды" : "Вес", 76);
                Cell("Лимит", 78);
                Cell("Спавн ×"); Cell("HP ×"); Cell("Урон ×"); Cell("Скор. ×"); Cell("Золото ×"); Cell("Опыт ×");
            }
            for (int i = 0; i < list.arraySize; i++)
            {
                using var line = new EditorGUILayout.HorizontalScope();
                string title = profiles ? _config.Profiles[i].Name : _config.Archetypes[i].Name;
                if (GUILayout.Toggle(i == selected, title, EditorStyles.miniButton, GUILayout.Width(135)) && i != selected)
                {
                    selected = i;
                    GUI.FocusControl(null);
                }
                if (profiles)
                {
                    var item = _config.Profiles[i];
                    int size = _config.WavesPerProfile;
                    Cell($"{i * size + 1}–{(i + 1) * size}", 80);
                    Cell($"{item.Seconds.x}–{item.Seconds.y}", 76);
                    Cell($"{item.EnemyLimit.x}–{item.EnemyLimit.y}", 78);
                    Summary(item.Modifiers);
                }
                else
                {
                    var item = _config.Archetypes[i];
                    Cell(item.FirstWave.ToString(), 80);
                    Cell($"{item.Weight:0.##}", 76);
                    Cell($"× {item.EnemyCount:0.##}", 78);
                    Summary(item.Modifiers);
                }
            }
            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Добавить")) EditList(profiles, "add");
                using (new EditorGUI.DisabledScope(list.arraySize == 0))
                    if (GUILayout.Button("Дублировать")) EditList(profiles, "copy");
                using (new EditorGUI.DisabledScope(selected == 0))
                    if (GUILayout.Button("Выше")) EditList(profiles, "up");
                using (new EditorGUI.DisabledScope(selected + 1 >= list.arraySize))
                    if (GUILayout.Button("Ниже")) EditList(profiles, "down");
                using (new EditorGUI.DisabledScope(list.arraySize <= (profiles ? 1 : 0)))
                    if (GUILayout.Button("Удалить")) EditList(profiles, "remove");
            }
            if (list.arraySize == 0 || selected >= list.arraySize) return;

            GUILayout.Space(6);
            var row = list.GetArrayElementAtIndex(selected);
            void Field(string name, string label) =>
                EditorGUILayout.PropertyField(row.FindPropertyRelative(name), new GUIContent(label));
            Field("Name", "Название");
            if (profiles)
            {
                Range(row.FindPropertyRelative("Seconds"), "Длительность, сек.");
                Range(row.FindPropertyRelative("EnemyLimit"), "Лимит врагов");
            }
            else
            {
                Field("FirstWave", "Доступен с волны");
                Field("Weight", "Вес выбора (0 выключает)");
                Field("EnemyCount", "Лимит врагов ×");
            }
            var mods = row.FindPropertyRelative("Modifiers");
            void Factor(string name, string label) =>
                EditorGUILayout.PropertyField(mods.FindPropertyRelative(name), new GUIContent(label));
            EditorGUILayout.LabelField("Множители", EditorStyles.boldLabel);
            Factor("SpawnRate", "Частота спавна");
            Factor("Health", "Здоровье");
            Factor("Damage", "Урон");
            Factor("Speed", "Скорость");
            Factor("Gold", "Золото");
            Factor("Experience", "Опыт");
            EditorGUILayout.LabelField("Веса типов врагов", EditorStyles.boldLabel);
            Factor("MeleeWeight", "Ближний бой");
            Factor("RangedWeight", "Стрелки");
            EditorGUILayout.HelpBox("Вес 1 сохраняет долю из расписания, 0 исключает тип. При весах 1 и 2 исходная доля стрелков 20% вырастет до 33%.", MessageType.Info);
        }

        private static void Range(SerializedProperty range, string label)
        {
            using var row = new EditorGUILayout.HorizontalScope();
            EditorGUILayout.PrefixLabel(label);
            Vector2Int value = range.vector2IntValue;
            GUILayout.Label("от", GUILayout.Width(25));
            value.x = EditorGUILayout.IntField(value.x);
            GUILayout.Label("до", GUILayout.Width(25));
            value.y = EditorGUILayout.IntField(value.y);
            if (value != range.vector2IntValue) range.vector2IntValue = value;
        }

        private void EditList(bool profiles, string operation)
        {
            GUI.FocusControl(null);
            _data.ApplyModifiedProperties();
            Undo.RecordObject(_config, "Edit arcade balance");
            if (profiles)
                _profile = Edit(_config.Profiles, _profile, operation);
            else
                _archetype = Edit(_config.Archetypes, _archetype, operation);
            EditorUtility.SetDirty(_config);
            _data.Update();
            Invalidate();
            if (Event.current?.type == EventType.Used) GUIUtility.ExitGUI();
        }

        private static int Edit<T>(List<T> items, int index, string operation) where T : new()
        {
            switch (operation)
            {
                case "add":
                    items.Add(new T());
                    return items.Count - 1;
                case "copy":
                    var copy = JsonUtility.FromJson<T>(JsonUtility.ToJson(items[index]));
                    if (copy is DifficultyProfile profile) profile.Name += " копия";
                    if (copy is WaveArchetype archetype) archetype.Name += " копия";
                    items.Insert(index + 1, copy);
                    return index + 1;
                case "remove":
                    items.RemoveAt(index);
                    return Mathf.Max(0, index - 1);
                default:
                    int other = operation == "up" ? index - 1 : index + 1;
                    (items[index], items[other]) = (items[other], items[index]);
                    return other;
            }
        }

        private static void Cell(string value, int width = 68) => GUILayout.Label(value, GUILayout.Width(width));

        private static void Summary(WaveModifiers m)
        {
            Cell($"{m.SpawnRate:0.##}"); Cell($"{m.Health:0.##}"); Cell($"{m.Damage:0.##}");
            Cell($"{m.Speed:0.##}"); Cell($"{m.Gold:0.##}"); Cell($"{m.Experience:0.##}");
        }

        private void DrawSimulation()
        {
            bool test = _tab == 4;
            EditorGUI.BeginChangeCheck();
            _first = Mathf.Clamp(EditorGUILayout.IntField(test ? "Начальная волна" : "С волны", _first), 1, 1000000);
            _seed = EditorGUILayout.IntField("Seed", _seed);
            if (test)
            {
                _testProfile = Choice("Профиль", _testProfile, _config.Profiles.ConvertAll(p => p.Name));
                _testArchetype = Choice("Архетип", _testArchetype, _config.Archetypes.ConvertAll(a => a.Name));
                EditorGUILayout.HelpBox("Однократный запуск CombatSandbox с тестовой экипировкой. Выбранные вручную профиль и архетип заменят параметры только стартовой волны. Перезапуск через R сохранит их.", MessageType.Info);
            }
            else
                _count = Mathf.Clamp(EditorGUILayout.IntField("Количество волн", _count), 1, 100000);
            if (EditorGUI.EndChangeCheck()) _preview = null;

            using (new EditorGUI.DisabledScope(_config.Profiles.Count == 0))
            {
                if (test)
                {
                    if (GUILayout.Button("Запустить в Play Mode", GUILayout.Height(26)))
                    {
                        Save();
                        ArcadePlayTest.Start(_first, _seed, _testProfile - 1, _testArchetype - 1);
                    }
                    return;
                }
                if (GUILayout.Button("Сгенерировать заново", GUILayout.Height(26))) Generate();
            }
            if (_preview == null) return;

            GUILayout.Space(6);
            EditorGUILayout.LabelField("Итоговые множители относительно базовых характеристик", EditorStyles.boldLabel);
            var extents = GUILayoutUtility.GetRect(0, 10000, 100, 10000, GUILayout.ExpandHeight(true));
            const float height = 21f;
            _previewScroll = GUI.BeginScrollView(extents, _previewScroll,
                new Rect(0, 0, 948, (_preview.Length + 1) * height));
            int from = Mathf.Max(0, (int)(_previewScroll.y / height) - 1);
            int to = Mathf.Min(_preview.Length, from + Mathf.CeilToInt(extents.height / height) + 2);
            for (int i = from; i < to; i++)
            {
                var w = _preview[i];
                float y = (i + 1) * height;
                if (i % 2 == 0) EditorGUI.DrawRect(new Rect(0, y, 948, height), new Color(0, 0, 0, 0.06f));
                DrawRow(y, w.Number.ToString(), w.Profile, w.Archetype, $"{w.Duration / 60:00}:{w.Duration % 60:00}",
                    w.EnemyLimit.ToString(), $"{w.SpawnRate:0.##}", $"{w.Health:0.##}", $"{w.Damage:0.##}",
                    $"{w.Speed:0.##}", $"{w.Gold:0.##}", $"{w.Experience:0.##}", $"{w.MeleeWeight:0.##} / {w.RangedWeight:0.##}");
            }
            EditorGUI.DrawRect(new Rect(0, _previewScroll.y, 948, height),
                EditorGUIUtility.isProSkin ? new Color(0.18f, 0.18f, 0.18f) : new Color(0.8f, 0.8f, 0.8f));
            DrawRow(_previewScroll.y, "Волна", "Профиль", "Архетип", "Время", "Враги", "Спавн", "HP", "Урон", "Скор.", "Золото", "Опыт", "Ближ. / Дальн.");
            GUI.EndScrollView();
        }

        private static int Choice(string label, int index, List<string> options)
        {
            options.Insert(0, "По генератору");
            return EditorGUILayout.Popup(label, Mathf.Clamp(index, 0, options.Count - 1), options.ToArray());
        }

        private static void DrawRow(float y, params string[] columns)
        {
            float x = 5f;
            for (int i = 0; i < columns.Length; i++)
            {
                float width = i == 1 || i == 2 || i == 11 ? 115 : 66;
                GUI.Label(new Rect(x, y, width, 20), columns[i]);
                x += width;
            }
        }

        private void Generate()
        {
            var source = new ArcadeWaveSource(_config, _seed);
            for (int i = 1; i < _first; i++) source.Next();
            _preview = new WaveParameters[_count];
            for (int i = 0; i < _count; i++) _preview[i] = source.Next();
            _previewScroll = Vector2.zero;
        }

        private static string ValidateConfig(ArcadeConfig config)
        {
            if (config.Profiles.Count == 0) return "Добавьте хотя бы один профиль.";
            if (config.WavesPerProfile < 1 || config.RotationSize < 1 || config.WavesPerIncrease < 1)
                return "Размеры последовательностей должны быть положительными.";
            var names = new HashSet<string>();
            foreach (var p in config.Profiles)
            {
                if (string.IsNullOrWhiteSpace(p.Name) || !names.Add(p.Name)) return "Задайте уникальные названия профилей.";
                if (p.Seconds.x < 1 || p.Seconds.y < p.Seconds.x || p.Seconds.y > 5999)
                    return $"{p.Name} — задайте диапазон от 1 до 5999 секунд по возрастанию.";
                if (p.EnemyLimit.x < 1 || p.EnemyLimit.y < p.EnemyLimit.x || p.EnemyLimit.y > config.EnemyCap)
                    return $"{p.Name} — проверьте границы лимита врагов и общий предел {config.EnemyCap}.";
                if (InvalidWeights(p.Modifiers)) return $"{p.Name} — нужен хотя бы один доступный тип врага.";
            }
            names.Clear();
            bool enabled = false;
            foreach (var a in config.Archetypes)
            {
                if (string.IsNullOrWhiteSpace(a.Name) || !names.Add(a.Name)) return "Задайте уникальные названия архетипов.";
                if (InvalidWeights(a.Modifiers)) return $"{a.Name} — оба веса равны нулю. Будут использованы веса профиля.";
                enabled |= a.Weight > 0;
            }
            if (config.UseArchetypes && !enabled) return "Нет активных архетипов. Волны будут стандартными.";
            if (config.RotationSize > config.Profiles.Count) return "В ротации будут участвовать все доступные профили.";
            return null;
        }

        private static bool InvalidWeights(WaveModifiers m) => m.MeleeWeight <= 0f && m.RangedWeight <= 0f;
    }
}
