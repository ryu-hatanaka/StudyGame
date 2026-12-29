using TMPro;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>問題の表示直後だけ、ライバルが考えている様子を文字で見せます。回答操作は待たせません。</summary>
    public sealed class UiRivalThinking : MonoBehaviour
    {
        private const float THINKING_SECONDS = 1.5f;
        private const float DOT_SECONDS = 0.3f;
        private const string THINKING_TEXT = "ライバル 考え中";
        private const string DECIDED_TEXT = "ライバル 回答ずみ";

        [SerializeField] private TextMeshProUGUI _label;
        private float _elapsedSeconds;

        /// <summary>Prefab生成時に、表示先の文字を登録します。</summary>
        public void Configure(TextMeshProUGUI label)
        {
            _label = label;
        }

        /// <summary>次の問題に合わせて、考え中の表示を最初から始めます。</summary>
        public void Restart()
        {
            _elapsedSeconds = 0f;
            ShowCurrent();
        }

        /// <summary>考え中の点を動かし、時間が過ぎたら回答ずみの表示へ切り替えます。</summary>
        private void Update()
        {
            if (_elapsedSeconds < THINKING_SECONDS)
            {
                _elapsedSeconds += Time.unscaledDeltaTime;
                ShowCurrent();
            }
        }

        /// <summary>経過時間に合う文字を表示します。</summary>
        private void ShowCurrent()
        {
            _label.text = _elapsedSeconds >= THINKING_SECONDS
                ? DECIDED_TEXT
                : THINKING_TEXT + new string('.', 1 + (int)(_elapsedSeconds / DOT_SECONDS) % 3);
        }
    }
}
