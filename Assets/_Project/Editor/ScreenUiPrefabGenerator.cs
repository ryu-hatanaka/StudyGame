using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using StudyRPG.Domain;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>既存の画面レイアウトを編集可能なUI Prefabへ生成・補完します。</summary>
    [InitializeOnLoad]
    internal static class ScreenUiPrefabGenerator
    {
        private const string PREFAB_FOLDER = "Assets/_Project/Prefabs/UI";
        private const string UNIT_ROW_PATH = PREFAB_FOLDER + "/UnitListItem.prefab";
        private const string SUBJECT_ROW_PATH = PREFAB_FOLDER + "/SubjectListItem.prefab";
        private const string FONT_GUID = "dc49c57ec52868d4b9f8376029a65e30";
        private const string BOOTSTRAP_SCRIPT_GUID = "41c8223d83b94a3298e3f40b5cc0b002";
        private const string GAME_FLOW_SCRIPT_GUID = "41c8223d83b94a3298e3f40b5cc0b003";
        private const string BATTLE_SCRIPT_GUID = "8ddf81b5b2f4475e9ae21c5a7d1b2c60";
        private const string RESULT_SCRIPT_GUID = "a7f8e3a416194d0dbe6e8a61b7e02c44";
        private const int READABILITY_REVISION = 4;
        // 版5は対象画面だけを個別に調整し、他画面の手作業の配置を上書きしない。
        private const int SCREEN_ADJUSTMENT_REVISION = 5;
        // 版6は全画面へ「絵本風」の見た目を適用する。
        private const int POLISH_REVISION = 6;
        // 版7は起動画面以外へ、ライバル、作戦、ランダム出題の表示を追加する。
        private const int RIVAL_REVISION = 7;
        // 版8は起動画面以外へ、練習、バッジ、設定の表示を追加する。
        private const int PRACTICE_REVISION = 8;
        // 版9は起動画面と単元選択以外へ、はじめての案内と「あそび方」を追加する。
        private const int GUIDE_REVISION = 9;
        // 版10はホームを対戦と練習に分け、強さが効く範囲を示す。
        private const int STRENGTH_SCOPE_REVISION = 10;
        // 「2つ選ぶ」問題の答え方の札と「回答する」を加えた版。
        private const int FORMAT_REVISION = 11;
        // 版12はホームの設定だけへ、BGMと効果音の欄を追加する。
        private const int SOUND_REVISION = 12;
        private const float DESIGN_HEIGHT = 1920f;

        // 1080x1920で各ボタンが高さ132を保ち、互いに重ならない縦アンカー。
        private static readonly float[] BattleChoiceAnchors =
            { 0.42f, 0.345f, 0.27f, 0.195f, 0.12f };

        private static readonly string[] SubjectIconPaths =
        {
            "Assets/_Project/Art/Sprites/icon_ruler_compass.png",
            "Assets/_Project/Art/Sprites/icon_open_book.png",
            "Assets/_Project/Art/Sprites/icon_speech_medal.png",
            "Assets/_Project/Art/Sprites/icon_diploma_hourglass.png",
            "Assets/_Project/Art/Sprites/icon_globe_shield.png",
            "Assets/_Project/Art/Sprites/icon_lightbulb.png",
            "Assets/_Project/Art/Sprites/icon_flask.png",
            "Assets/_Project/Art/Sprites/icon_palette.png",
            "Assets/_Project/Art/Sprites/icon_computer.png"
        };

        /// <summary>Editor起動後に不足しているUI Prefabだけを生成します。</summary>
        static ScreenUiPrefabGenerator()
        {
            EditorApplication.delayCall += GenerateMissingPrefabs;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        /// <summary>生成ツールのメニュー項目から不足Prefabを追加します。</summary>
        [MenuItem("StudyRPG/UI/Generate Missing Screen Prefabs")]
        private static void GenerateFromMenu()
        {
            GenerateMissingPrefabs();
        }

        /// <summary>Play Mode終了後に保留中のPrefab生成を再試行します。</summary>
        private static void HandlePlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += GenerateMissingPrefabs;
            }
        }

        /// <summary>参照設定が不足している画面Prefabを生成または補完します。</summary>
        private static void GenerateMissingPrefabs()
        {
            if (EditorApplication.isCompiling ||
                EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!EnsurePrefabFolder())
            {
                return;
            }

            TMP_FontAsset font = LoadAssetByGuid<TMP_FontAsset>(FONT_GUID);
            if (font == null)
            {
                Debug.LogError(
                    "Screen UI Prefabを生成できません。日本語TMP Font Assetが見つかりません。");
                return;
            }

            Sprite[] subjectIcons = LoadSubjectIcons();
            if (subjectIcons == null)
            {
                return;
            }

            Button unitListItem = LoadPrefabButton(UNIT_ROW_PATH);
            if (unitListItem == null)
            {
                unitListItem = CreateListItemPrefab(
                    UNIT_ROW_PATH,
                    false,
                    font,
                    subjectIcons[0]);
            }

            Button subjectListItem = LoadPrefabButton(SUBJECT_ROW_PATH);
            if (subjectListItem == null)
            {
                subjectListItem = CreateListItemPrefab(
                    SUBJECT_ROW_PATH,
                    true,
                    font,
                    subjectIcons[0]);
            }

            if (unitListItem == null || subjectListItem == null)
            {
                Debug.LogError("画面Prefabの反復行Prefabを生成できませんでした。");
                return;
            }

            CreateMissingScreenPrefab(
                PREFAB_FOLDER + "/Bootstrap.prefab",
                "BootstrapCanvas",
                LoadSprite("back_ground_b.png"),
                unitListItem,
                subjectListItem,
                font,
                subjectIcons,
                BuildBootstrapLayout);
            CreateMissingScreenPrefab(
                PREFAB_FOLDER + "/Home.prefab",
                "HomeCanvas",
                LoadSprite("back_ground_a.png"),
                unitListItem,
                subjectListItem,
                font,
                subjectIcons,
                BuildHomeLayout);
            CreateMissingScreenPrefab(
                PREFAB_FOLDER + "/SubjectSelect.prefab",
                "SubjectSelectCanvas",
                LoadSprite("back_ground_c.png"),
                unitListItem,
                subjectListItem,
                font,
                subjectIcons,
                BuildSubjectSelectLayout);
            CreateMissingScreenPrefab(
                PREFAB_FOLDER + "/UnitSelect.prefab",
                "UnitSelectCanvas",
                LoadSprite("back_ground_c.png"),
                unitListItem,
                subjectListItem,
                font,
                subjectIcons,
                BuildUnitSelectLayout);
            CreateMissingScreenPrefab(
                PREFAB_FOLDER + "/Battle.prefab",
                "BattleCanvas",
                LoadSprite("back_ground_b.png"),
                unitListItem,
                subjectListItem,
                font,
                subjectIcons,
                BuildBattleLayout);
            CreateMissingScreenPrefab(
                PREFAB_FOLDER + "/Result.prefab",
                "ResultCanvas",
                LoadSprite("back_ground_a.png"),
                unitListItem,
                subjectListItem,
                font,
                subjectIcons,
                BuildResultLayout);

            ApplyReadabilityTuning(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AssignScreenPrefabsToScenes();
        }

        /// <summary>UI Prefabフォルダーを作成し、AssetDatabaseへ登録します。</summary>
        private static bool EnsurePrefabFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
            }

            if (!AssetDatabase.IsValidFolder(PREFAB_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");
            }

            return AssetDatabase.IsValidFolder(PREFAB_FOLDER);
        }

        /// <summary>GUIDから型指定されたUnity Assetを読み込みます。</summary>
        private static T LoadAssetByGuid<T>(string guid)
            where T : UnityEngine.Object
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(assetPath)
                ? null
                : AssetDatabase.LoadAssetAtPath<T>(assetPath);
        }

        /// <summary>SubjectSelectの9科目アイコンを定義順に読み込みます。</summary>
        private static Sprite[] LoadSubjectIcons()
        {
            Sprite[] icons = new Sprite[SubjectIconPaths.Length];
            for (int index = 0; index < SubjectIconPaths.Length; index++)
            {
                icons[index] = AssetDatabase.LoadAssetAtPath<Sprite>(SubjectIconPaths[index]);
                if (icons[index] == null)
                {
                    Debug.LogError(
                        "科目アイコンを読み込めません: " + SubjectIconPaths[index]);
                    return null;
                }
            }

            return icons;
        }

        /// <summary>スプライトファイル名からSprite Assetを読み込みます。</summary>
        private static Sprite LoadSprite(string fileName)
        {
            string path = "Assets/_Project/Art/Sprites/" + fileName;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogError("画面Prefab用Spriteが見つかりません: " + path);
            }

            return sprite;
        }

        /// <summary>既存の行PrefabからButtonコンポーネントを取得します。</summary>
        private static Button LoadPrefabButton(string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            return prefab == null ? null : prefab.GetComponent<Button>();
        }

        /// <summary>SubjectまたはUnit用の反復行Prefabを作成します。</summary>
        private static Button CreateListItemPrefab(
            string assetPath,
            bool hasIcon,
            TMP_FontAsset font,
            Sprite previewIcon)
        {
            GameObject item = CreateButtonObject(
                hasIcon ? "SubjectListItem" : "UnitListItem",
                null,
                hasIcon ? "保育原理\n習熟度 0%" : "単元名\n問題数 0",
                34f,
                font,
                hasIcon);
            LayoutElement layout = item.AddComponent<LayoutElement>();
            layout.minHeight = 132f;
            layout.preferredHeight = 132f;

            if (hasIcon)
            {
                Button button = item.GetComponent<Button>();
                button.colors = CreateListButtonColors();
                Image image = item.GetComponent<Image>();
                image.color = button.colors.normalColor;

                TextMeshProUGUI label = item.GetComponentInChildren<TextMeshProUGUI>();
                RectTransform labelRect = label.GetComponent<RectTransform>();
                labelRect.offsetMin = new Vector2(142f, 8f);
                labelRect.offsetMax = new Vector2(-24f, -8f);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.color = new Color(0.14f, 0.2f, 0.32f, 1f);

                Transform iconTransform = item.transform.Find("Icon");
                Image iconImage = iconTransform.GetComponent<Image>();
                iconImage.sprite = previewIcon;
                iconImage.preserveAspect = true;
            }

            return SavePrefab(item, assetPath).GetComponent<Button>();
        }

        /// <summary>画面Prefabを読み込みます。設定が不足して見える場合は、古い読み込み結果のことがあるため一度だけ読み直します。</summary>
        private static GameObject LoadScreenPrefab(string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            ScreenUiPrefab component =
                prefab == null ? null : prefab.GetComponent<ScreenUiPrefab>();
            if (prefab == null || (component != null && component.IsConfigured))
            {
                return prefab;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        }

        /// <summary>未作成の画面Prefabへ定義済み固定UIを構築して保存します。</summary>
        private static void CreateMissingScreenPrefab(
            string assetPath,
            string canvasName,
            Sprite background,
            Button unitListItem,
            Button subjectListItem,
            TMP_FontAsset font,
            Sprite[] subjectIcons,
            Action<ScreenLayoutBuilder> buildLayout)
        {
            GameObject existingPrefab = LoadScreenPrefab(assetPath);
            ScreenUiPrefab existingComponent =
                existingPrefab == null
                    ? null
                    : existingPrefab.GetComponent<ScreenUiPrefab>();
            if (existingComponent != null && existingComponent.IsConfigured)
            {
                return;
            }

            Debug.Log("画面Prefabを生成または補完します: " + assetPath);
            if (background == null)
            {
                Debug.LogError("画面Prefabの背景Spriteが未設定です: " + assetPath);
                return;
            }

            ScreenLayoutBuilder layout = new ScreenLayoutBuilder(
                canvasName,
                background,
                unitListItem,
                subjectListItem,
                font,
                subjectIcons);
            buildLayout(layout);
            layout.Save(assetPath);
        }

        /// <summary>現在のPrefab配置を保ちながら画面文字・選択肢・一覧行を読みやすくします。</summary>
        private static void ApplyReadabilityTuning(TMP_FontAsset font)
        {
            string[] screenPrefabPaths =
            {
                PREFAB_FOLDER + "/Bootstrap.prefab",
                PREFAB_FOLDER + "/Home.prefab",
                PREFAB_FOLDER + "/SubjectSelect.prefab",
                PREFAB_FOLDER + "/UnitSelect.prefab",
                PREFAB_FOLDER + "/Battle.prefab",
                PREFAB_FOLDER + "/Result.prefab"
            };

            for (int index = 0; index < screenPrefabPaths.Length; index++)
            {
                ApplyScreenReadability(screenPrefabPaths[index], font);
            }

            ApplyListItemReadability(UNIT_ROW_PATH, false, font);
            ApplyListItemReadability(SUBJECT_ROW_PATH, true, font);
        }

        /// <summary>画面Prefabの文字階層、タップ領域、対象画面の配置を調整します。</summary>
        private static void ApplyScreenReadability(string prefabPath, TMP_FontAsset font)
        {
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null &&
                prefabStage.scene.isDirty &&
                string.Equals(prefabStage.assetPath, prefabPath, StringComparison.Ordinal))
            {
                Debug.LogWarning(
                    "Prefabに未保存の編集があるため自動調整を見送りました。保存後に再実行してください: " +
                    prefabPath);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                ScreenUiPrefab screenPrefab = root.GetComponent<ScreenUiPrefab>();
                if (screenPrefab == null)
                {
                    Debug.LogError(
                        "読みやすさを調整する画面PrefabにScreenUiPrefabがありません: " +
                        prefabPath);
                    return;
                }

                bool isBattle = string.Equals(root.name, "Battle", StringComparison.Ordinal);
                bool isHome = string.Equals(root.name, "Home", StringComparison.Ordinal);
                bool isBootstrap = string.Equals(root.name, "Bootstrap", StringComparison.Ordinal);
                bool hasRivalElements = !isBootstrap;
                int requiredRevision = isHome
                    ? SOUND_REVISION
                    : hasRivalElements ? FORMAT_REVISION : POLISH_REVISION;
                if (screenPrefab.ReadabilityRevision >= requiredRevision)
                {
                    return;
                }

                bool needsInitialTuning =
                    screenPrefab.ReadabilityRevision < READABILITY_REVISION;
                bool needsAdjustment =
                    screenPrefab.ReadabilityRevision < SCREEN_ADJUSTMENT_REVISION;
                if (needsInitialTuning)
                {
                    ApplyMinimumFontSizes(root, GetScreenFontSizes(root.name));
                    EnsureMinimumButtonTargets(root, 132f);
                }

                if (!needsAdjustment)
                {
                    // 版5の配置は適用済みのため、見た目の適用だけを行う。
                }
                else if (isBattle)
                {
                    EnsureBattleChoices(root.transform);
                    ImproveBattleSpacing(root.transform);
                }
                else if (isHome)
                {
                    if (needsInitialTuning)
                    {
                        MoveElement(root.transform, "HomeReviewButton", 0.285f);
                    }

                    PlaceLevelLabelInsideProgressCard(root.transform);
                }
                else if (isBootstrap)
                {
                    SetVerticalRect(root.transform, "BootstrapCard", 0.4583f, 1060f);
                }
                else if (string.Equals(root.name, "SubjectSelect", StringComparison.Ordinal) ||
                    string.Equals(root.name, "UnitSelect", StringComparison.Ordinal))
                {
                    ImproveListSpacing(root);
                }

                if (screenPrefab.ReadabilityRevision < POLISH_REVISION)
                {
                    ScreenUiPolisher.PolishScreen(root, font);
                }

                if (hasRivalElements && screenPrefab.ReadabilityRevision < RIVAL_REVISION)
                {
                    ScreenUiPolisher.AddRivalElements(root, font);
                }

                if (hasRivalElements && screenPrefab.ReadabilityRevision < PRACTICE_REVISION)
                {
                    ScreenUiPolisher.AddPracticeElements(root, font);
                }

                if (hasRivalElements && screenPrefab.ReadabilityRevision < GUIDE_REVISION)
                {
                    ScreenUiPolisher.AddGuideElements(root, font);
                }

                if (hasRivalElements && screenPrefab.ReadabilityRevision < STRENGTH_SCOPE_REVISION)
                {
                    ScreenUiPolisher.AddStrengthScope(root, font);
                }

                if (hasRivalElements && screenPrefab.ReadabilityRevision < FORMAT_REVISION)
                {
                    ScreenUiPolisher.AddFormatElements(root, font);
                }

                if (isHome)
                {
                    ScreenUiPolisher.AddSoundElements(root, font);
                }

                screenPrefab.SetReadabilityRevision(requiredRevision);
                EditorUtility.SetDirty(screenPrefab);
                if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                {
                    Debug.LogError("可読性調整後の画面Prefabを保存できませんでした: " + prefabPath);
                    return;
                }

                Debug.Log("画面Prefabの可読性を調整しました: " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>画面ごとの見出し・本文・補足文字の最小サイズを返します。</summary>
        private static Dictionary<string, int> GetScreenFontSizes(string canvasName)
        {
            Dictionary<string, int> fontSizes = new Dictionary<string, int>(StringComparer.Ordinal);
            if (string.Equals(canvasName, "Bootstrap", StringComparison.Ordinal))
            {
                fontSizes.Add("BootstrapTitle", 66);
                fontSizes.Add("BootstrapStatus", 42);
            }
            else if (string.Equals(canvasName, "Home", StringComparison.Ordinal))
            {
                fontSizes.Add("HomeTitle", 62);
                fontSizes.Add("HomeLevelLabel", 44);
                fontSizes.Add("HomeStreakLabel", 40);
                fontSizes.Add("HomeMessage", 32);
            }
            else if (string.Equals(canvasName, "SubjectSelect", StringComparison.Ordinal))
            {
                fontSizes.Add("SubjectTitle", 60);
            }
            else if (string.Equals(canvasName, "UnitSelect", StringComparison.Ordinal))
            {
                fontSizes.Add("UnitTitle", 54);
                fontSizes.Add("UnitMessage", 32);
            }
            else if (string.Equals(canvasName, "Battle", StringComparison.Ordinal))
            {
                fontSizes.Add("BattleTitle", 50);
                fontSizes.Add("BattleProgress", 38);
                fontSizes.Add("BattlePlayerHp", 36);
                fontSizes.Add("BattleEnemyHp", 36);
                fontSizes.Add("Problem", 40);
                fontSizes.Add("BattleFeedback", 38);
                fontSizes.Add("Explanation", 32);
                fontSizes.Add("BattleAbortTitle", 48);
                fontSizes.Add("BattleAbortDescription", 34);
            }
            else if (string.Equals(canvasName, "Result", StringComparison.Ordinal))
            {
                fontSizes.Add("ResultTitle", 62);
                fontSizes.Add("ResultCorrectCount", 44);
                fontSizes.Add("ResultBattleMode", 36);
                fontSizes.Add("ResultGainedExp", 40);
                fontSizes.Add("ResultLevel", 38);
                fontSizes.Add("ResultLevelUp", 42);
                fontSizes.Add("ResultStatus", 32);
                fontSizes.Add("IncorrectReview", 32);
            }

            return fontSizes;
        }

        /// <summary>小さなラベルだけを拡大し、既存の大きなInspector設定を保ちます。</summary>
        private static bool ApplyMinimumFontSizes(
            GameObject root,
            Dictionary<string, int> fontSizes)
        {
            bool changed = false;
            TextMeshProUGUI[] labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int index = 0; index < labels.Length; index++)
            {
                TextMeshProUGUI label = labels[index];
                string labelName = label.name;
                ScrollRect scrollRect = label.GetComponentInParent<ScrollRect>();
                if (scrollRect != null)
                {
                    labelName = scrollRect.name;
                }

                int minimumSize;
                if (fontSizes.TryGetValue(labelName, out minimumSize) &&
                    label.fontSize < minimumSize)
                {
                    label.fontSize = minimumSize;
                    changed = true;
                    EditorUtility.SetDirty(label);
                }

                Button parentButton = label.GetComponentInParent<Button>();
                if (parentButton != null && label.fontSize < 38f)
                {
                    label.fontSize = 38f;
                    changed = true;
                    EditorUtility.SetDirty(label);
                }
            }

            return changed;
        }

        /// <summary>固定ボタンの高さが44pt相当を下回らないようにします。</summary>
        private static bool EnsureMinimumButtonTargets(GameObject root, float minimumHeight)
        {
            bool changed = false;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int index = 0; index < buttons.Length; index++)
            {
                RectTransform rect = buttons[index].GetComponent<RectTransform>();
                if (rect != null &&
                    rect.anchorMin.y == rect.anchorMax.y &&
                    rect.sizeDelta.y < minimumHeight)
                {
                    rect.sizeDelta = new Vector2(rect.sizeDelta.x, minimumHeight);
                    changed = true;
                    EditorUtility.SetDirty(rect);
                }
            }

            return changed;
        }

        /// <summary>Homeのレベル表示が進捗カードの上端をまたがないよう、カード中央から上へ38の位置に置きます。</summary>
        private static void PlaceLevelLabelInsideProgressCard(Transform root)
        {
            Transform card = root.Find("SafeArea/ProgressCard");
            Transform label = root.Find("SafeArea/HomeLevelLabel");
            if (card == null || label == null)
            {
                Debug.LogWarning("Homeの進捗カードまたはレベル表示が移動されているため、位置調整を見送りました。");
                return;
            }

            RectTransform cardRect = card.GetComponent<RectTransform>();
            RectTransform labelRect = label.GetComponent<RectTransform>();
            float cardCenter =
                cardRect.anchorMin.y * DESIGN_HEIGHT + cardRect.anchoredPosition.y;
            labelRect.anchoredPosition = new Vector2(
                labelRect.anchoredPosition.x,
                cardCenter + 38f - labelRect.anchorMin.y * DESIGN_HEIGHT);
            EditorUtility.SetDirty(labelRect);
        }

        /// <summary>不足している選択肢ボタンを直前の選択肢から複製し、既存の見た目と描画順を引き継ぎます。</summary>
        private static void EnsureBattleChoices(Transform root)
        {
            for (int index = 1; index < QuestionCsvSchema.CHOICE_COUNT; index++)
            {
                string choiceName = "BattleChoice" + index;
                if (root.Find("SafeArea/" + choiceName) != null)
                {
                    continue;
                }

                Transform previousChoice = root.Find("SafeArea/BattleChoice" + (index - 1));
                if (previousChoice == null)
                {
                    throw new InvalidOperationException(
                        "複製元の選択肢が見つかりません: BattleChoice" + (index - 1));
                }

                GameObject choice = UnityEngine.Object.Instantiate(
                    previousChoice.gameObject,
                    previousChoice.parent,
                    false);
                choice.name = choiceName;
                // 中断確認カードより手前に描画されないよう、直前の選択肢の次へ置く。
                choice.transform.SetSiblingIndex(previousChoice.GetSiblingIndex() + 1);
            }
        }

        /// <summary>Battleの見出し、問題、解説、5つの選択肢を1080x1920で重ならない位置へ整えます。</summary>
        private static void ImproveBattleSpacing(Transform root)
        {
            MoveElement(root, "BattleTitle", 0.965f);
            SetVerticalRect(root, "BattleHeaderCard", 0.883f, 200f);
            MoveElement(root, "BattleProgress", 0.9115f);
            MoveElement(root, "BattlePlayerHp", 0.8815f);
            MoveElement(root, "BattleEnemyHp", 0.8515f);
            SetVerticalRect(root, "QuestionCard", 0.7422f, 320f);
            SetVerticalAnchors(root, "Problem", 0.6693f, 0.8151f);
            SetVerticalRect(root, "FeedbackCard", 0.5573f, 370f);
            MoveElement(root, "BattleFeedback", 0.6328f);
            SetVerticalAnchors(root, "Explanation", 0.4661f, 0.6146f);

            for (int index = 0; index < BattleChoiceAnchors.Length; index++)
            {
                MoveElement(root, "BattleChoice" + index, BattleChoiceAnchors[index]);
            }
        }

        /// <summary>科目・単元リストの行間と上下余白を増やして選択肢を見分けやすくします。</summary>
        private static void ImproveListSpacing(GameObject root)
        {
            VerticalLayoutGroup[] layoutGroups =
                root.GetComponentsInChildren<VerticalLayoutGroup>(true);
            for (int index = 0; index < layoutGroups.Length; index++)
            {
                VerticalLayoutGroup layout = layoutGroups[index];
                layout.spacing = Mathf.Max(layout.spacing, 20f);
                layout.padding.top = Mathf.Max(layout.padding.top, 12);
                layout.padding.bottom = Mathf.Max(layout.padding.bottom, 12);
                EditorUtility.SetDirty(layout);
            }
        }

        /// <summary>名前付き画面要素を指定の縦アンカーへ移動します。</summary>
        private static bool MoveElement(Transform root, string elementName, float anchorY)
        {
            Transform element = root.Find("SafeArea/" + elementName);
            if (element == null)
            {
                throw new InvalidOperationException(
                    "Prefabの配置を調整する要素が見つかりません: " + elementName);
            }

            RectTransform rect = element.GetComponent<RectTransform>();
            if (rect.anchorMin.y == anchorY && rect.anchorMax.y == anchorY)
            {
                return false;
            }

            rect.anchorMin = new Vector2(rect.anchorMin.x, anchorY);
            rect.anchorMax = new Vector2(rect.anchorMax.x, anchorY);
            EditorUtility.SetDirty(rect);
            return true;
        }

        /// <summary>名前付きカードの縦アンカーと高さを設定します。</summary>
        private static bool SetVerticalRect(
            Transform root,
            string elementName,
            float anchorY,
            float height)
        {
            Transform element = root.Find("SafeArea/" + elementName);
            if (element == null)
            {
                throw new InvalidOperationException(
                    "Prefabのカードが見つかりません: " + elementName);
            }

            RectTransform rect = element.GetComponent<RectTransform>();
            bool changed = MoveElement(root, elementName, anchorY);
            if (rect.sizeDelta.y != height)
            {
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(rect);
            }

            return changed;
        }

        /// <summary>名前付きスクロール領域の上下アンカーを設定します。</summary>
        private static bool SetVerticalAnchors(
            Transform root,
            string elementName,
            float minimumY,
            float maximumY)
        {
            Transform element = root.Find("SafeArea/" + elementName);
            if (element == null)
            {
                throw new InvalidOperationException(
                    "Prefabのスクロール領域が見つかりません: " + elementName);
            }

            RectTransform rect = element.GetComponent<RectTransform>();
            if (rect.anchorMin.y == minimumY && rect.anchorMax.y == maximumY)
            {
                return false;
            }

            rect.anchorMin = new Vector2(rect.anchorMin.x, minimumY);
            rect.anchorMax = new Vector2(rect.anchorMax.x, maximumY);
            EditorUtility.SetDirty(rect);
            return true;
        }

        /// <summary>未適用の一覧行Prefabへ、共通の見た目とタップ領域を設定します。</summary>
        private static void ApplyListItemReadability(
            string prefabPath,
            bool isSubject,
            TMP_FontAsset font)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.GetComponent<UiListRow>() != null)
                {
                    return;
                }

                ScreenUiPolisher.PolishListRow(root, isSubject, font);
                if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                {
                    Debug.LogError("見た目を適用した一覧行Prefabを保存できませんでした: " + prefabPath);
                    return;
                }

                Debug.Log("一覧行Prefabの見た目を調整しました: " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>各SceneのPresenterへ該当するPrefab参照だけを追記します。</summary>
        private static void AssignScreenPrefabsToScenes()
        {
            AssignScreenPrefab(
                "Assets/_Project/Scenes/Bootstrap.unity",
                BOOTSTRAP_SCRIPT_GUID,
                PREFAB_FOLDER + "/Bootstrap.prefab");
            AssignScreenPrefab(
                "Assets/_Project/Scenes/Home.unity",
                GAME_FLOW_SCRIPT_GUID,
                PREFAB_FOLDER + "/Home.prefab");
            AssignScreenPrefab(
                "Assets/_Project/Scenes/SubjectSelect.unity",
                GAME_FLOW_SCRIPT_GUID,
                PREFAB_FOLDER + "/SubjectSelect.prefab");
            AssignScreenPrefab(
                "Assets/_Project/Scenes/UnitSelect.unity",
                GAME_FLOW_SCRIPT_GUID,
                PREFAB_FOLDER + "/UnitSelect.prefab");
            AssignScreenPrefab(
                "Assets/_Project/Scenes/Battle.unity",
                BATTLE_SCRIPT_GUID,
                PREFAB_FOLDER + "/Battle.prefab");
            AssignScreenPrefab(
                "Assets/_Project/Scenes/Result.unity",
                RESULT_SCRIPT_GUID,
                PREFAB_FOLDER + "/Result.prefab");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>Scene YAMLの対象PresenterにPrefab Asset参照を追加します。</summary>
        private static void AssignScreenPrefab(
            string scenePath,
            string presenterScriptGuid,
            string prefabPath)
        {
            string projectRoot =
                Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string absolutePath = Path.Combine(projectRoot, scenePath);
            if (!File.Exists(absolutePath))
            {
                Debug.LogError("画面Prefabを割り当てるSceneが見つかりません: " + scenePath);
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            ScreenUiPrefab prefabComponent =
                prefab == null ? null : prefab.GetComponent<ScreenUiPrefab>();
            if (prefabComponent == null)
            {
                Debug.LogError("Sceneへ割り当てる画面Prefabが未生成です: " + prefabPath);
                return;
            }

            string prefabGuid;
            long prefabFileId;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                prefabComponent,
                out prefabGuid,
                out prefabFileId))
            {
                Debug.LogError("PrefabのGUID/FileIDを取得できません: " + prefabPath);
                return;
            }

            string sceneText = File.ReadAllText(absolutePath);
            string[] lines = sceneText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            string lineEnding = sceneText.IndexOf("\r\n", StringComparison.Ordinal) >= 0
                ? "\r\n"
                : "\n";
            bool changed = false;
            int presenterCount = 0;
            for (int blockStart = 0; blockStart < lines.Length; blockStart++)
            {
                if (!lines[blockStart].StartsWith("--- !u!114 &", StringComparison.Ordinal))
                {
                    continue;
                }

                int blockEnd = blockStart + 1;
                while (blockEnd < lines.Length &&
                    !lines[blockEnd].StartsWith("--- !u!", StringComparison.Ordinal))
                {
                    blockEnd++;
                }

                int scriptLine = -1;
                int editorClassLine = -1;
                int prefabReferenceLine = -1;
                for (int lineIndex = blockStart + 1; lineIndex < blockEnd; lineIndex++)
                {
                    if (lines[lineIndex].IndexOf(
                        "m_Script: {fileID: 11500000, guid: " +
                            presenterScriptGuid + ", type: 3}",
                        StringComparison.Ordinal) >= 0)
                    {
                        scriptLine = lineIndex;
                    }
                    if (lines[lineIndex].StartsWith(
                        "  m_EditorClassIdentifier:",
                        StringComparison.Ordinal))
                    {
                        editorClassLine = lineIndex;
                    }
                    if (lines[lineIndex].StartsWith(
                        "  _screenPrefab:",
                        StringComparison.Ordinal))
                    {
                        prefabReferenceLine = lineIndex;
                    }
                }

                if (scriptLine < 0)
                {
                    blockStart = blockEnd - 1;
                    continue;
                }

                presenterCount++;
                if (prefabReferenceLine >= 0)
                {
                    string expectedReference =
                        "  _screenPrefab: {fileID: " + prefabFileId +
                        ", guid: " + prefabGuid + ", type: 3}";
                    if (!string.Equals(
                        lines[prefabReferenceLine],
                        expectedReference,
                        StringComparison.Ordinal))
                    {
                        string existingGuid =
                            Regex.Match(
                                lines[prefabReferenceLine],
                                @"guid: ([a-f0-9]{32})")
                                .Groups[1]
                                .Value;
                        if (string.Equals(
                            existingGuid,
                            prefabGuid,
                            StringComparison.Ordinal))
                        {
                            lines[prefabReferenceLine] = expectedReference;
                            changed = true;
                        }
                        else
                        {
                            Debug.LogWarning(
                                "SceneのPrefab参照は既存値を保持しました: " + scenePath);
                        }
                    }

                    blockStart = blockEnd - 1;
                    continue;
                }

                if (editorClassLine < 0)
                {
                    Debug.LogError(
                        "PresenterにPrefab参照を追加できません。serialized位置が不明です: " +
                        scenePath);
                    blockStart = blockEnd - 1;
                    continue;
                }

                List<string> updatedLines = new List<string>(lines);
                updatedLines.Insert(
                    editorClassLine + 1,
                    "  _screenPrefab: {fileID: " + prefabFileId +
                    ", guid: " + prefabGuid + ", type: 3}");
                lines = updatedLines.ToArray();
                changed = true;
                blockStart = editorClassLine + 1;
            }

            if (presenterCount != 1)
            {
                Debug.LogError(
                    "Scene内の対象Presenter数が1ではありません: " +
                    scenePath + " (" + presenterCount + ")");
                return;
            }

            if (changed)
            {
                File.WriteAllText(
                    absolutePath,
                    string.Join(lineEnding, lines),
                    new UTF8Encoding(false));
                Debug.Log("画面PrefabをScene Presenterへ割り当てました: " + scenePath);
            }
        }

        /// <summary>Bootstrap画面の固定コントロールと配置をPrefabへ定義します。</summary>
        private static void BuildBootstrapLayout(ScreenLayoutBuilder layout)
        {
            layout.AddPanel("BootstrapCard", 0.4583f, 960f, 1060f, Color.white);
            layout.AddImage("BootstrapHero", LoadSprite("mascot_study.png"), 0.5f, 0.86f, 180f, 180f);
            layout.AddImage("BootstrapRainbow", LoadSprite("decoration_cloud.png"), 0.82f, 0.86f, 150f, 105f);
            layout.AddLabel("BootstrapTitle", "Study RPG", 0.7f, 100f, 64);
            layout.AddLabel("BootstrapStatus", "初期化しています…", 0.52f, 220f, 40);
            layout.AddButton("BootstrapRetryButton", "再試行", 0.34f, 132f);
            layout.AddButton("BootstrapQuitButton", "終了", 0.23f, 132f);
        }

        /// <summary>Home画面の固定コントロールと配置をPrefabへ定義します。</summary>
        private static void BuildHomeLayout(ScreenLayoutBuilder layout)
        {
            layout.AddPanel("HomeTitleCard", 0.94f, 850f, 110f, Color.white);
            layout.AddLabel("HomeTitle", "ホーム", 0.94f, 90f, 58, new Color(0.16f, 0.21f, 0.33f, 1f));
            layout.AddImage("HomeHero", LoadSprite("mascot_cheering.png"), 0.5f, 0.78f, 340f, 340f);
            layout.AddImage("HomeMascot", LoadSprite("mascot_joy.png"), 0.83f, 0.79f, 120f, 156f);
            layout.AddPanel("ProgressCard", 0.59f, 920f, 176f, Color.white);
            layout.AddLabel("HomeLevelLabel", "レベル 1　EXP 0", 0.62f, 64f, 42, new Color(0.16f, 0.21f, 0.33f, 1f));
            layout.AddLabel("HomeStreakLabel", "連続学習 0 日", 0.56f, 60f, 38, new Color(0.16f, 0.21f, 0.33f, 1f));
            layout.AddButton("HomeSelectSubjectButton", "科目を選ぶ", 0.39f, 140f);
            layout.AddButton("HomeReviewButton", "復習戦", 0.24f, 140f);
            layout.AddPanel("HomeMessageCard", 0.11f, 920f, 120f, Color.white);
            layout.AddLabel("HomeMessage", "復習対象はありません。復習戦を開始できません。", 0.11f, 100f, 30, new Color(0.16f, 0.21f, 0.33f, 1f));
        }

        /// <summary>SubjectSelect画面の固定UIと一覧領域をPrefabへ定義します。</summary>
        private static void BuildSubjectSelectLayout(ScreenLayoutBuilder layout)
        {
            layout.AddPanel("SubjectTitleCard", 0.93f, 920f, 110f, Color.white);
            layout.AddLabel("SubjectTitle", "科目を選択", 0.93f, 90f, 54, new Color(0.16f, 0.21f, 0.33f, 1f));
            layout.AddVerticalList("SubjectList", 0.8f, 0.14f);
            layout.AddButton("SubjectBackButton", "ホームへ戻る", 0.06f, 132f);
        }

        /// <summary>UnitSelect画面の固定UIと一覧領域をPrefabへ定義します。</summary>
        private static void BuildUnitSelectLayout(ScreenLayoutBuilder layout)
        {
            layout.AddPanel("UnitTitleCard", 0.92f, 960f, 110f, Color.white);
            layout.AddLabel("UnitTitle", "科目名：単元を選択", 0.92f, 90f, 48, new Color(0.16f, 0.21f, 0.33f, 1f));
            layout.AddVerticalList("UnitList", 0.82f, 0.3f);
            layout.AddPanel("UnitMessageCard", 0.23f, 920f, 110f, Color.white);
            layout.AddLabel("UnitMessage", "", 0.23f, 100f, 28);
            layout.AddButton("UnitStartButton", "この単元で学習を開始", 0.13f, 132f);
            layout.AddButton("UnitBackButton", "科目選択へ戻る", 0.045f, 132f);
        }

        /// <summary>Battle画面のカード、選択肢、解説、中断確認をPrefabへ定義します。</summary>
        private static void BuildBattleLayout(ScreenLayoutBuilder layout)
        {
            layout.AddPanel("BattleHeaderCard", 0.883f, 960f, 200f, Color.white);
            layout.AddLabel("BattleTitle", "単元 バトル", 0.965f, 90f, 46);
            layout.AddLabel("BattleProgress", "問題 1 / 1", 0.9115f, 60f, 34);
            layout.AddLabel("BattlePlayerHp", "味方 HP 100", 0.8815f, 58f, 34);
            layout.AddLabel("BattleEnemyHp", "敵 HP 100", 0.8515f, 58f, 34);
            layout.AddPanel("QuestionCard", 0.7422f, 1010f, 320f, Color.white);
            layout.AddScrollableLabel("Problem", "", 0.6693f, 0.8151f, 38);
            layout.AddPanel("FeedbackCard", 0.5573f, 960f, 370f, Color.white);
            layout.AddLabel("BattleFeedback", "", 0.6328f, 60f, 34);
            layout.AddScrollableLabel("Explanation", "", 0.4661f, 0.6146f, 30);
            for (int index = 0; index < BattleChoiceAnchors.Length; index++)
            {
                layout.AddButton(
                    "BattleChoice" + index,
                    "",
                    BattleChoiceAnchors[index],
                    132f);
            }

            layout.AddButton("BattleNextButton", "次の問題へ", 0.04f, 132f);
            layout.AddButton("BattleFinishButton", "戦闘結果を確認", 0.04f, 132f);
            layout.AddButton("BattleBackButton", "バトルを中断", 0.04f, 132f);
            layout.AddPanel(
                "AbortConfirmationCard",
                0.5f,
                1010f,
                1700f,
                new Color(1f, 1f, 1f, 0.98f),
                true);
            layout.AddLabel("BattleAbortTitle", "バトルを中断しますか？", 0.63f, 160f, 44);
            layout.AddLabel("BattleAbortDescription", "中断した戦闘の進捗は記録されません。", 0.52f, 100f, 32);
            layout.AddButton("BattleAbortYesButton", "中断して単元選択へ", 0.42f, 132f);
            layout.AddButton("BattleAbortNoButton", "バトルに戻る", 0.31f, 132f);
        }

        /// <summary>Result画面の結果、進捗、振り返り、遷移UIをPrefabへ定義します。</summary>
        private static void BuildResultLayout(ScreenLayoutBuilder layout)
        {
            layout.AddPanel("ResultTitleCard", 0.94f, 920f, 110f, Color.white);
            layout.AddLabel("ResultTitle", "勝利", 0.94f, 90f, 58, new Color(0.12f, 0.48f, 0.25f, 1f));
            layout.AddPanel("ResultSummaryCard", 0.7f, 960f, 650f, Color.white);
            layout.AddLabel("ResultCorrectCount", "正解 0 / 0", 0.84f, 70f, 40);
            layout.AddLabel("ResultBattleMode", "単元", 0.77f, 60f, 34);
            layout.AddLabel("ResultGainedExp", "獲得EXP 0", 0.69f, 60f, 38);
            layout.AddLabel("ResultLevel", "レベル 1　EXP 0 / 100", 0.62f, 60f, 36);
            layout.AddLabel("ResultLevelUp", "レベルアップ！ +1", 0.55f, 60f, 38);
            layout.AddPanel("ResultStatusCard", 0.32f, 920f, 100f, Color.white);
            layout.AddLabel("ResultStatus", "", 0.32f, 80f, 28);
            layout.AddScrollableLabel("IncorrectReview", "誤答した問題はありません。", 0.40f, 0.53f, 28);
            layout.AddButton("ResultRetryButton", "もう一度バトル", 0.24f, 132f);
            layout.AddButton("ResultUnitSelectButton", "単元選択へ", 0.17f, 132f);
            layout.AddButton("ResultHomeButton", "ホームへ", 0.10f, 132f);
        }

        /// <summary>Unity PrefabUtilityでGameObject階層を保存し、一時Scene Objectを破棄します。</summary>
        private static GameObject SavePrefab(GameObject root, string assetPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            UnityEngine.Object.DestroyImmediate(root);
            if (prefab == null)
            {
                Debug.LogError("UI Prefabを保存できませんでした: " + assetPath);
            }

            return prefab;
        }

        /// <summary>通常の主操作ボタンと同じ配色状態を返します。</summary>
        private static ColorBlock CreatePrimaryButtonColors()
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = new Color(0.36f, 0.29f, 0.62f, 1f);
            colors.highlightedColor = new Color(0.46f, 0.37f, 0.71f, 1f);
            colors.pressedColor = new Color(0.28f, 0.22f, 0.51f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.34f, 0.33f, 0.39f, 1f);
            colors.fadeDuration = 0.12f;
            return colors;
        }

        /// <summary>白い科目行PrefabのButton配色を返します。</summary>
        private static ColorBlock CreateListButtonColors()
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = new Color(0.98f, 0.99f, 1f, 1f);
            colors.highlightedColor = new Color(0.91f, 0.93f, 1f, 1f);
            colors.pressedColor = new Color(0.84f, 0.87f, 0.97f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.12f;
            return colors;
        }

        /// <summary>縦一覧のスクロール構造とLayoutGroupをPrefab内へ作成します。</summary>
        private sealed class ScreenLayoutBuilder
        {
            private readonly RectTransform _safeArea;
            private readonly Image _canvasBackground;
            private readonly Image _illustratedBackground;
            private readonly ScreenUiPrefab _screenPrefab;
            private readonly Button _unitListItemPrefab;
            private readonly Button _subjectListItemPrefab;
            private readonly TMP_FontAsset _font;
            private readonly Sprite[] _subjectIcons;

            /// <summary>ScreenSpaceOverlay CanvasとSafe Areaを持つ画面Rootを作成します。</summary>
            public ScreenLayoutBuilder(
                string canvasName,
                Sprite background,
                Button unitListItemPrefab,
                Button subjectListItemPrefab,
                TMP_FontAsset font,
                Sprite[] subjectIcons)
            {
                _unitListItemPrefab = unitListItemPrefab;
                _subjectListItemPrefab = subjectListItemPrefab;
                _font = font;
                _subjectIcons = subjectIcons;
                Root = new GameObject(
                    canvasName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster),
                    typeof(Image),
                    typeof(ScreenUiPrefab));
                RectTransform rootRect = Root.GetComponent<RectTransform>();
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.sizeDelta = Vector2.zero;
                rootRect.anchoredPosition = Vector2.zero;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;

                Canvas canvas = Root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = Root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;

                _canvasBackground = Root.GetComponent<Image>();
                _canvasBackground.color = new Color(0.82f, 0.9f, 0.96f, 1f);
                _canvasBackground.raycastTarget = false;
                _illustratedBackground = CreateImage(
                    "IllustratedBackground",
                    Root.transform,
                    0f,
                    1f,
                    0f,
                    1f,
                    Vector2.zero,
                    Vector2.zero,
                    background,
                    true);
                _illustratedBackground.transform.SetAsFirstSibling();

                GameObject safeAreaObject = new GameObject(
                    "SafeArea",
                    typeof(RectTransform),
                    typeof(SafeAreaFitter));
                _safeArea = safeAreaObject.GetComponent<RectTransform>();
                _safeArea.SetParent(Root.transform, false);
                _safeArea.anchorMin = Vector2.zero;
                _safeArea.anchorMax = Vector2.one;
                _safeArea.offsetMin = Vector2.zero;
                _safeArea.offsetMax = Vector2.zero;
                _safeArea.SetAsLastSibling();

                _screenPrefab = Root.GetComponent<ScreenUiPrefab>();
            }

            /// <summary>生成中のPrefab Rootを取得します。</summary>
            public GameObject Root { get; private set; }

            /// <summary>名前付きの不透明カードImageを指定のRectTransformで追加します。</summary>
            public void AddPanel(
                string name,
                float anchorY,
                float width,
                float height,
                Color color,
                bool raycastTarget = false)
            {
                Image image = CreateAnchoredImage(
                    name,
                    anchorY,
                    width,
                    height,
                    color);
                image.raycastTarget = raycastTarget;
            }

            /// <summary>名前付きSprite Imageを指定位置とサイズで追加します。</summary>
            public void AddImage(
                string name,
                Sprite sprite,
                float anchorX,
                float anchorY,
                float width,
                float height)
            {
                if (sprite == null)
                {
                    throw new InvalidOperationException("画面Prefab ImageにSpriteがありません: " + name);
                }

                CreateImage(
                    name,
                    _safeArea,
                    anchorX,
                    anchorX,
                    anchorY,
                    anchorY,
                    new Vector2(width, height),
                    Vector2.zero,
                    sprite,
                    true);
            }

            /// <summary>名前付き中央揃えテキストを指定位置と書式で追加します。</summary>
            public void AddLabel(
                string name,
                string text,
                float anchorY,
                float height,
                int fontSize,
                Color? color = null)
            {
                GameObject labelObject = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(_safeArea, false);
                RectTransform rect = labelObject.GetComponent<RectTransform>();
                SetAnchoredRect(
                    rect,
                    new Vector2(0.5f, anchorY),
                    new Vector2(0.5f, anchorY),
                    new Vector2(960f, height));

                TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
                label.text = text;
                label.fontSize = fontSize;
                label.alignment = TextAlignmentOptions.Center;
                label.color = color ?? new Color(0.16f, 0.2f, 0.31f, 1f);
                label.textWrappingMode = TextWrappingModes.Normal;
                label.raycastTarget = true;
                if (_font != null)
                {
                    label.font = _font;
                }
            }

            /// <summary>名前付き主操作ボタンを指定位置とサイズで追加します。</summary>
            public void AddButton(string name, string label, float anchorY, float height)
            {
                GameObject buttonObject = CreateButtonObject(
                    name,
                    _safeArea,
                    label,
                    34f,
                    _font,
                    false);
                RectTransform rect = buttonObject.GetComponent<RectTransform>();
                SetAnchoredRect(
                    rect,
                    new Vector2(0.5f, anchorY),
                    new Vector2(0.5f, anchorY),
                    new Vector2(900f, height));
            }

            /// <summary>可変長テキストを表示するScrollRectをPrefab階層へ作成します。</summary>
            public void AddScrollableLabel(
                string name,
                string text,
                float anchorMinY,
                float anchorMaxY,
                int fontSize)
            {
                GameObject scrollObject = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(ScrollRect));
                scrollObject.transform.SetParent(_safeArea, false);
                RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
                scrollRect.anchorMin = new Vector2(0.08f, anchorMinY);
                scrollRect.anchorMax = new Vector2(0.92f, anchorMaxY);
                scrollRect.offsetMin = Vector2.zero;
                scrollRect.offsetMax = Vector2.zero;
                scrollObject.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.98f);

                GameObject viewportObject = CreateMaskObject(
                    "Viewport",
                    scrollObject.transform);
                RectTransform viewport = viewportObject.GetComponent<RectTransform>();
                viewport.anchorMin = Vector2.zero;
                viewport.anchorMax = Vector2.one;
                viewport.offsetMin = Vector2.zero;
                viewport.offsetMax = Vector2.zero;
                viewportObject.GetComponent<Image>().color = Color.white;

                GameObject contentObject = new GameObject(
                    "Content",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI));
                contentObject.transform.SetParent(viewport, false);
                RectTransform content = contentObject.GetComponent<RectTransform>();
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.sizeDelta = Vector2.zero;
                content.offsetMin = new Vector2(24f, 0f);
                content.offsetMax = new Vector2(-24f, 0f);

                TextMeshProUGUI label = contentObject.GetComponent<TextMeshProUGUI>();
                label.text = text;
                label.fontSize = fontSize;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.color = new Color(0.16f, 0.2f, 0.31f, 1f);
                label.textWrappingMode = TextWrappingModes.Normal;
                if (_font != null)
                {
                    label.font = _font;
                }

                ContentSizeFitter sizeFitter = contentObject.AddComponent<ContentSizeFitter>();
                sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
                scroll.viewport = viewport;
                scroll.content = content;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Elastic;
            }

            /// <summary>縦方向の一覧とScrollRect、LayoutGroupをPrefabへ追加します。</summary>
            public void AddVerticalList(string name, float topAnchor, float bottomAnchor)
            {
                GameObject listObject = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(ScrollRect));
                listObject.transform.SetParent(_safeArea, false);
                RectTransform listRect = listObject.GetComponent<RectTransform>();
                listRect.anchorMin = new Vector2(0.08f, bottomAnchor);
                listRect.anchorMax = new Vector2(0.92f, topAnchor);
                listRect.offsetMin = Vector2.zero;
                listRect.offsetMax = Vector2.zero;
                listObject.GetComponent<Image>().color = new Color(0.96f, 0.96f, 1f, 0.12f);

                GameObject viewportObject = CreateMaskObject(
                    "Viewport",
                    listObject.transform);
                RectTransform viewport = viewportObject.GetComponent<RectTransform>();
                viewport.anchorMin = Vector2.zero;
                viewport.anchorMax = Vector2.one;
                viewport.offsetMin = Vector2.zero;
                viewport.offsetMax = Vector2.zero;
                viewportObject.GetComponent<Image>().color = Color.white;

                GameObject contentObject = new GameObject("Content", typeof(RectTransform));
                contentObject.transform.SetParent(viewport, false);
                RectTransform content = contentObject.GetComponent<RectTransform>();
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;

                VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(0, 0, 8, 8);
                layout.spacing = 16f;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                contentObject.AddComponent<ContentSizeFitter>().verticalFit =
                    ContentSizeFitter.FitMode.PreferredSize;

                ScrollRect scroll = listObject.GetComponent<ScrollRect>();
                scroll.viewport = viewport;
                scroll.content = content;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
            }

            /// <summary>Prefab用シリアライズ参照を設定してRoot階層を保存します。</summary>
            public void Save(string assetPath)
            {
                _screenPrefab.ConfigurePrefab(
                    _safeArea,
                    _illustratedBackground,
                    _unitListItemPrefab,
                    _subjectListItemPrefab,
                    _subjectIcons);
                SavePrefab(Root, assetPath);
            }

            /// <summary>Safe Area直下へImage付きPanelを生成します。</summary>
            private Image CreateAnchoredImage(
                string name,
                float anchorY,
                float width,
                float height,
                Color color)
            {
                GameObject panelObject = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                panelObject.transform.SetParent(_safeArea, false);
                RectTransform rect = panelObject.GetComponent<RectTransform>();
                SetAnchoredRect(
                    rect,
                    new Vector2(0.5f, anchorY),
                    new Vector2(0.5f, anchorY),
                    new Vector2(width, height));
                Image image = panelObject.GetComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
                return image;
            }

            /// <summary>指定RectTransformの位置・サイズを設定します。</summary>
            private static void SetAnchoredRect(
                RectTransform rect,
                Vector2 anchorMin,
                Vector2 anchorMax,
                Vector2 size)
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = size;
            }

            /// <summary>Mask付きViewportを作り、表示するGraphicを隠します。</summary>
            private static GameObject CreateMaskObject(string name, Transform parent)
            {
                GameObject viewport = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(Mask));
                viewport.transform.SetParent(parent, false);
                viewport.GetComponent<Image>().color = Color.white;
                viewport.GetComponent<Mask>().showMaskGraphic = false;
                return viewport;
            }
        }

        /// <summary>ボタンPrefabの見た目、テキスト、任意の科目アイコンを作成します。</summary>
        private static GameObject CreateButtonObject(
            string objectName,
            Transform parent,
            string labelText,
            float fontSize,
            TMP_FontAsset font,
            bool hasIcon)
        {
            GameObject buttonObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            if (parent != null)
            {
                buttonObject.transform.SetParent(parent, false);
            }

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.36f, 0.29f, 0.62f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.colors = CreatePrimaryButtonColors();
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            GameObject labelObject = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(24f, 8f);
            labelRect.offsetMax = new Vector2(-24f, -8f);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = labelText;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            if (font != null)
            {
                label.font = font;
            }

            if (hasIcon)
            {
                GameObject iconObject = new GameObject(
                    "Icon",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                iconObject.transform.SetParent(buttonObject.transform, false);
                RectTransform iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(20f, 0f);
                iconRect.sizeDelta = new Vector2(100f, 100f);
                iconObject.GetComponent<Image>().raycastTarget = false;
            }

            return buttonObject;
        }

        /// <summary>Sprite付きImageを親へ追加し、RectTransformと描画設定を初期化します。</summary>
        private static Image CreateImage(
            string name,
            Transform parent,
            float anchorMinX,
            float anchorMaxX,
            float anchorMinY,
            float anchorMaxY,
            Vector2 size,
            Vector2 offset,
            Sprite sprite,
            bool stretch)
        {
            GameObject imageObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.transform.SetParent(parent, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(anchorMinX, anchorMinY);
            rect.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
            rect.offsetMin = stretch ? Vector2.zero : new Vector2(0f, 0f);
            rect.offsetMax = stretch ? Vector2.zero : new Vector2(0f, 0f);
            rect.sizeDelta = size;
            if (!stretch)
            {
                rect.anchorMin = new Vector2(anchorMinX, anchorMinY);
                rect.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = offset;
            }

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
