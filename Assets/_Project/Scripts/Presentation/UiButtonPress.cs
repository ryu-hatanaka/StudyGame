using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>ボタンを押している間、表面を下へ沈めて押した感触を伝えます。</summary>
    public sealed class UiButtonPress : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private RectTransform _content;
        [SerializeField] private float _pressDepth;

        /// <summary>Prefab生成時に、対象ボタン、沈める表面、沈む量を登録します。</summary>
        public void Configure(Button button, RectTransform content, float pressDepth)
        {
            _button = button;
            _content = content;
            _pressDepth = pressDepth;
        }

        /// <summary>操作できるボタンが押されたとき、表面を沈めます。</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button.IsInteractable())
            {
                SetOffset(_pressDepth);
            }
        }

        /// <summary>指を離したとき、表面を元の位置へ戻します。</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            SetOffset(0f);
        }

        /// <summary>指がボタンの外へ出たとき、表面を元の位置へ戻します。</summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            SetOffset(0f);
        }

        /// <summary>押したまま非表示になった場合に備え、表面を元の位置へ戻します。</summary>
        private void OnDisable()
        {
            SetOffset(0f);
        }

        /// <summary>表面を指定した量だけ下へずらします。</summary>
        private void SetOffset(float offset)
        {
            _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, -offset);
        }
    }
}
