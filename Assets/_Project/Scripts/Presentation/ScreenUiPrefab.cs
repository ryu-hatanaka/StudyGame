using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>各画面Prefab内の固定UI要素と反復行Prefabへの参照を保持します。</summary>
    public sealed class ScreenUiPrefab : MonoBehaviour
    {
        private const int CURRENT_CONFIGURATION_VERSION = 1;

        [SerializeField] private int _configurationVersion;
        [SerializeField] private int _readabilityRevision;
        [SerializeField] private RectTransform _safeArea;
        [SerializeField] private Image _illustratedBackground;
        [SerializeField] private Button _unitListItemPrefab;
        [SerializeField] private Button _subjectListItemPrefab;
        [SerializeField] private Sprite[] _subjectIcons;

        /// <summary>実行に必要なレイアウト・行Prefab・科目画像参照が揃っているか返します。</summary>
        public bool IsConfigured
        {
            get
            {
                return _configurationVersion == CURRENT_CONFIGURATION_VERSION &&
                    _safeArea != null &&
                    _illustratedBackground != null &&
                    _unitListItemPrefab != null &&
                    _subjectListItemPrefab != null &&
                    _subjectIcons != null &&
                    _subjectIcons.Length == 9;
            }
        }

        /// <summary>最後に適用したPrefab読みやすさ調整の版を取得します。</summary>
        public int ReadabilityRevision
        {
            get { return _readabilityRevision; }
        }

        /// <summary>Inspectorで調整したPrefabを保持しつつ読みやすさ調整の版を記録します。</summary>
        public void SetReadabilityRevision(int revision)
        {
            if (revision < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(revision));
            }

            _readabilityRevision = revision;
        }

        /// <summary>Editor生成時に画面Prefab内の必須参照を登録します。</summary>
        public void ConfigurePrefab(
            RectTransform safeArea,
            Image illustratedBackground,
            Button unitListItemPrefab,
            Button subjectListItemPrefab,
            Sprite[] subjectIcons)
        {
            if (safeArea == null)
            {
                throw new ArgumentNullException(nameof(safeArea));
            }
            if (illustratedBackground == null)
            {
                throw new ArgumentNullException(nameof(illustratedBackground));
            }
            if (unitListItemPrefab == null)
            {
                throw new ArgumentNullException(nameof(unitListItemPrefab));
            }
            if (subjectListItemPrefab == null)
            {
                throw new ArgumentNullException(nameof(subjectListItemPrefab));
            }
            if (subjectIcons == null || subjectIcons.Length != 9)
            {
                throw new ArgumentException(
                    "SubjectSelectには9つの科目アイコンが必要です。",
                    nameof(subjectIcons));
            }

            _configurationVersion = CURRENT_CONFIGURATION_VERSION;
            _safeArea = safeArea;
            _illustratedBackground = illustratedBackground;
            _unitListItemPrefab = unitListItemPrefab;
            _subjectListItemPrefab = subjectListItemPrefab;
            _subjectIcons = (Sprite[])subjectIcons.Clone();
        }

        /// <summary>Prefab内のSafe Areaを取得します。</summary>
        internal RectTransform SafeArea
        {
            get { return RequireReference(_safeArea, nameof(_safeArea)); }
        }

        /// <summary>Prefab内のイラスト背景Imageを取得します。</summary>
        internal Image IllustratedBackground
        {
            get { return RequireReference(_illustratedBackground, nameof(_illustratedBackground)); }
        }

        /// <summary>単元一覧のボタンPrefabを取得します。</summary>
        internal Button UnitListItemPrefab
        {
            get { return RequireReference(_unitListItemPrefab, nameof(_unitListItemPrefab)); }
        }

        /// <summary>科目一覧のボタンPrefabを取得します。</summary>
        internal Button SubjectListItemPrefab
        {
            get { return RequireReference(_subjectListItemPrefab, nameof(_subjectListItemPrefab)); }
        }

        /// <summary>名前付きPanelまたはImageのImageコンポーネントを取得します。</summary>
        internal Image GetImage(string elementName)
        {
            return GetRequiredComponent<Image>(elementName);
        }

        /// <summary>ゲージや選択肢など、名前付き要素の専用コンポーネントを取得します。</summary>
        internal T GetElement<T>(string elementName)
            where T : Component
        {
            return GetRequiredComponent<T>(elementName);
        }

        /// <summary>名前付き固定テキストのTextMeshProUGUIを取得します。</summary>
        internal TextMeshProUGUI GetLabel(string elementName)
        {
            return GetRequiredComponent<TextMeshProUGUI>(elementName);
        }

        /// <summary>名前付き固定ボタンのButtonコンポーネントを取得します。</summary>
        internal Button GetButton(string elementName)
        {
            return GetRequiredComponent<Button>(elementName);
        }

        /// <summary>名前付きScrollRectとそのContentテキストを取得します。</summary>
        internal TextMeshProUGUI GetScrollableLabel(string elementName)
        {
            Transform scrollTransform = FindSafeAreaElement(elementName);
            ScrollRect scrollRect = scrollTransform.GetComponent<ScrollRect>();
            if (scrollRect == null || scrollRect.content == null)
            {
                throw new InvalidOperationException(
                    "画面PrefabのScrollRectまたはContentが設定されていません: " + elementName);
            }

            TextMeshProUGUI label = scrollRect.content.GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                throw new InvalidOperationException(
                    "画面PrefabのScrollRect ContentにTextMeshProUGUIがありません: " + elementName);
            }

            return label;
        }

        /// <summary>名前付き縦一覧のContent Transformを取得します。</summary>
        internal Transform GetListContent(string elementName)
        {
            Transform listTransform = FindSafeAreaElement(elementName);
            ScrollRect scrollRect = listTransform.GetComponent<ScrollRect>();
            if (scrollRect == null || scrollRect.content == null)
            {
                throw new InvalidOperationException(
                    "画面Prefabの一覧ScrollRectまたはContentが設定されていません: " + elementName);
            }

            return scrollRect.content;
        }

        /// <summary>科目名とindexを含む診断付きでPrefabまたはSceneのアイコンを取得します。</summary>
        internal Sprite GetSubjectIcon(
            string screenName,
            int index,
            Sprite[] fallbackIcons)
        {
            if (_subjectIcons != null &&
                index >= 0 &&
                index < _subjectIcons.Length &&
                _subjectIcons[index] != null)
            {
                return _subjectIcons[index];
            }

            if (fallbackIcons != null &&
                index >= 0 &&
                index < fallbackIcons.Length &&
                fallbackIcons[index] != null)
            {
                return fallbackIcons[index];
            }

            throw new InvalidOperationException(
                "Sprite参照がありません: 画面=" + screenName +
                ", 要素=科目アイコン, 科目=" + SubjectDefinitionName(index) +
                ", index=" + index +
                ", 参照=Prefab(" + GetSubjectIconReference(index) +
                ")/Scene(" + GetFallbackIconReference(index, fallbackIcons) + ")" +
                ", Sprite=" + SubjectIconAssetName(index));
        }

        /// <summary>科目indexに対応する表示名を取得します。</summary>
        private static string SubjectDefinitionName(int index)
        {
            StudyRPG.Domain.SubjectDefinition[] subjects =
                StudyRPG.Domain.SubjectDefinition.GetAll();
            if (index < 0 || index >= subjects.Length)
            {
                return "不明";
            }

            return subjects[index].DisplayName;
        }

        /// <summary>Prefabアイコン配列でindexが設定されているか説明します。</summary>
        private string GetSubjectIconReference(int index)
        {
            if (_subjectIcons == null)
            {
                return "配列未設定";
            }
            if (index < 0 || index >= _subjectIcons.Length)
            {
                return "index範囲外(length=" + _subjectIcons.Length + ")";
            }

            return _subjectIcons[index] == null
                ? "Sprite未設定"
                : _subjectIcons[index].name;
        }

        /// <summary>Sceneのfallbackアイコン配列でindexが設定されているか説明します。</summary>
        private static string GetFallbackIconReference(int index, Sprite[] fallbackIcons)
        {
            if (fallbackIcons == null)
            {
                return "配列未設定";
            }
            if (index < 0 || index >= fallbackIcons.Length)
            {
                return "index範囲外(length=" + fallbackIcons.Length + ")";
            }

            return fallbackIcons[index] == null
                ? "Sprite未設定"
                : fallbackIcons[index].name;
        }

        /// <summary>科目アイコンindexに対応する期待アセット名を返します。</summary>
        private static string SubjectIconAssetName(int index)
        {
            string[] assetNames =
            {
                "icon_ruler_compass.png",
                "icon_open_book.png",
                "icon_speech_medal.png",
                "icon_diploma_hourglass.png",
                "icon_globe_shield.png",
                "icon_lightbulb.png",
                "icon_flask.png",
                "icon_palette.png",
                "icon_computer.png"
            };
            if (index < 0 || index >= assetNames.Length)
            {
                return "不明";
            }

            return assetNames[index];
        }

        /// <summary>Safe Area直下の名前付き要素から指定コンポーネントを取得します。</summary>
        private T GetRequiredComponent<T>(string elementName)
            where T : Component
        {
            Transform element = FindSafeAreaElement(elementName);
            T component = element.GetComponent<T>();
            if (component == null)
            {
                throw new InvalidOperationException(
                    "画面Prefabの要素に必要なComponentがありません: " +
                    elementName + " (" + typeof(T).Name + ")");
            }

            return component;
        }

        /// <summary>Safe Area直下を優先し、カードの子などへ移された要素も名前で取得します。</summary>
        private Transform FindSafeAreaElement(string elementName)
        {
            Transform element = SafeArea.Find(elementName);
            if (element == null)
            {
                element = FindDescendant(SafeArea, elementName);
            }

            if (element == null)
            {
                throw new InvalidOperationException(
                    "画面Prefabに要素がありません: " + elementName);
            }

            return element;
        }

        /// <summary>指定した親の子孫から名前が一致する最初の要素を探します。</summary>
        private static Transform FindDescendant(Transform parent, string elementName)
        {
            foreach (Transform child in parent)
            {
                if (string.Equals(child.name, elementName, StringComparison.Ordinal))
                {
                    return child;
                }

                Transform descendant = FindDescendant(child, elementName);
                if (descendant != null)
                {
                    return descendant;
                }
            }

            return null;
        }

        /// <summary>Inspector参照が欠けているPrefab設定を明示的に報告します。</summary>
        private static T RequireReference<T>(T reference, string referenceName)
            where T : UnityEngine.Object
        {
            if (reference == null)
            {
                throw new InvalidOperationException(
                    "画面Prefabの参照が設定されていません: " + referenceName);
            }

            return reference;
        }
    }
}
