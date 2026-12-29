using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StudyRPG.Presentation
{
    /// <summary>誤操作を防ぐため、決まった時間だけ押し続けたときに一度だけ実行するボタンです。</summary>
    public sealed class UiHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float HOLD_SECONDS = 2f;

        [SerializeField] private UiGauge _gauge;
        private Action _onCompleted;
        private bool _isHolding;
        private float _heldSeconds;

        /// <summary>Prefab生成時に、押した時間を示すゲージを登録します。</summary>
        public void Configure(UiGauge gauge)
        {
            _gauge = gauge;
        }

        /// <summary>押し続けたときの処理を設定します。</summary>
        public void Bind(Action onCompleted)
        {
            _onCompleted = onCompleted;
            Cancel();
        }

        /// <summary>押し始めた時点から時間を数えます。</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            _isHolding = true;
        }

        /// <summary>途中で指を離したら、最初からやり直しにします。</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            Cancel();
        }

        /// <summary>指がボタンの外へ出たら、最初からやり直しにします。</summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            Cancel();
        }

        /// <summary>押している時間を進め、必要な時間に達したら一度だけ実行します。</summary>
        private void Update()
        {
            if (!_isHolding)
            {
                return;
            }

            _heldSeconds += Time.unscaledDeltaTime;
            _gauge.SetValue(_heldSeconds, HOLD_SECONDS);
            if (_heldSeconds >= HOLD_SECONDS)
            {
                Cancel();
                _onCompleted();
            }
        }

        /// <summary>押したまま隠された場合も、次に開いたときは最初から数えます。</summary>
        private void OnDisable()
        {
            _isHolding = false;
            _heldSeconds = 0f;
        }

        /// <summary>押した時間を0に戻します。</summary>
        private void Cancel()
        {
            _isHolding = false;
            _heldSeconds = 0f;
            _gauge.SetValue(0d, HOLD_SECONDS);
        }
    }
}
