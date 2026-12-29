using System;
using System.Collections.Generic;
using StudyRPG.Application;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>ホームとバトルの上に開く「あそび方」の一覧です。</summary>
    internal sealed class HelpOverlay
    {
        private readonly GameObject _overlay;
        private readonly Transform _list;
        private readonly TextMeshProUGUI _sectionTemplate;
        private readonly RectTransform _topicTemplate;
        private readonly Button _closeButton;
        private readonly IReadOnlyList<HelpTopic> _topics;
        private bool _hasRows;

        /// <summary>一覧を閉じた状態で用意します。案内をもう一度見る操作がなければ、そのボタンを隠します。</summary>
        public HelpOverlay(
            ScreenUiBuilder ui,
            string openButtonName,
            string openButtonLabel,
            string title,
            IReadOnlyList<HelpTopic> topics,
            Action onReplay)
        {
            _topics = topics;
            _overlay = ui.Get<RectTransform>("HelpOverlay").gameObject;
            _list = ui.CreateVerticalList("HelpList");
            _sectionTemplate = ui.Get<TextMeshProUGUI>("HelpSectionTemplate");
            _topicTemplate = ui.Get<RectTransform>("HelpTopicTemplate");
            ui.AddLabel("HelpTitle", title);
            ui.AddButton(openButtonName, openButtonLabel, Open);
            _closeButton = ui.AddButton("HelpCloseButton", "閉じる", Close);
            Button replayButton = ui.AddButton(
                "HelpReplayButton",
                "案内をもう一度見る",
                delegate
                {
                    Close();
                    onReplay();
                });
            if (onReplay == null)
            {
                replayButton.gameObject.SetActive(false);
                RectTransform close = (RectTransform)_closeButton.transform;
                RectTransform screen = (RectTransform)_overlay.transform;
                close.anchoredPosition = new Vector2(
                    (screen.rect.width - close.rect.width) * 0.5f,
                    close.anchoredPosition.y);
            }

            _overlay.SetActive(false);
        }

        /// <summary>一覧を表示している間だけtrueです。</summary>
        public bool IsOpen
        {
            get { return _overlay.activeSelf; }
        }

        /// <summary>一覧を先頭から開きます。行は初めて開いたときに作ります。</summary>
        public void Open()
        {
            _overlay.SetActive(true);
            if (!_hasRows)
            {
                _hasRows = true;
                CreateRows();
            }

            RectTransform list = (RectTransform)_list;
            list.anchoredPosition = new Vector2(list.anchoredPosition.x, 0f);
            EventSystem.current.SetSelectedGameObject(_closeButton.gameObject);
        }

        /// <summary>一覧を閉じ、元の画面へ戻ります。</summary>
        public void Close()
        {
            _overlay.SetActive(false);
        }

        /// <summary>分類が変わるところに見出しを入れながら、すべての項目を並べます。</summary>
        private void CreateRows()
        {
            string section = null;
            for (int index = 0; index < _topics.Count; index++)
            {
                HelpTopic topic = _topics[index];
                if (!string.Equals(section, topic.Section, StringComparison.Ordinal))
                {
                    section = topic.Section;
                    TextMeshProUGUI heading =
                        UnityEngine.Object.Instantiate(_sectionTemplate, _list, false);
                    heading.text = section;
                    heading.gameObject.SetActive(true);
                }

                RectTransform row = UnityEngine.Object.Instantiate(_topicTemplate, _list, false);
                row.Find("TopicTitle").GetComponent<TextMeshProUGUI>().text = topic.Title;
                row.Find("TopicBody").GetComponent<TextMeshProUGUI>().text = topic.Body;
                row.gameObject.SetActive(true);
            }
        }
    }
}
