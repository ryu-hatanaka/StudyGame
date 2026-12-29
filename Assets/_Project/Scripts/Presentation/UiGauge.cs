using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>HP、EXP、習熟度の割合を横長のゲージで表示します。</summary>
    public sealed class UiGauge : MonoBehaviour
    {
        private const float CHANGE_PER_SECOND = 1.2f;

        [SerializeField] private RectTransform _track;
        [SerializeField] private RectTransform _fill;
        private float _shownRatio;
        private float _targetRatio;

        /// <summary>Prefab生成時に、溝と塗りの参照を登録します。</summary>
        public void Configure(RectTransform track, RectTransform fill)
        {
            _track = track;
            _fill = fill;
        }

        /// <summary>現在値と最大値からゲージの長さを決めます。最大値が0以下なら空にします。</summary>
        public void SetValue(double currentValue, double maximumValue)
        {
            _targetRatio = GetRatio(currentValue, maximumValue);
            ShowRatio(_targetRatio);
        }

        /// <summary>今の長さから指定した値の長さまで、短い時間で滑らかに変えます。</summary>
        public void AnimateValue(double currentValue, double maximumValue)
        {
            _targetRatio = GetRatio(currentValue, maximumValue);
        }

        /// <summary>目標の長さへ少しずつ近づけます。</summary>
        private void Update()
        {
            if (!Mathf.Approximately(_shownRatio, _targetRatio))
            {
                ShowRatio(Mathf.MoveTowards(
                    _shownRatio,
                    _targetRatio,
                    CHANGE_PER_SECOND * Time.unscaledDeltaTime));
            }
        }

        /// <summary>現在値と最大値の割合を0～1で返します。</summary>
        private static float GetRatio(double currentValue, double maximumValue)
        {
            return maximumValue <= 0d
                ? 0f
                : Mathf.Clamp01((float)(currentValue / maximumValue));
        }

        /// <summary>指定した割合の長さで塗りを表示します。</summary>
        private void ShowRatio(float ratio)
        {
            _shownRatio = ratio;
            _fill.gameObject.SetActive(ratio > 0f);

            // 端の丸みが潰れないよう、わずかな値でも高さと同じ幅を確保する。
            Vector2 trackSize = _track.rect.size;
            _fill.sizeDelta = new Vector2(
                Mathf.Max(trackSize.y, trackSize.x * ratio),
                _fill.sizeDelta.y);
        }
    }
}
