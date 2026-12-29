using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>uGUIの図形へ上下2色のグラデーションを掛けます。</summary>
    public sealed class UiVerticalGradient : BaseMeshEffect
    {
        [SerializeField] private Color _topColor = Color.white;
        [SerializeField] private Color _bottomColor = Color.white;

        /// <summary>上端と下端の色を設定し、図形を再描画します。</summary>
        public void SetColors(Color topColor, Color bottomColor)
        {
            _topColor = topColor;
            _bottomColor = bottomColor;
            if (graphic != null)
            {
                graphic.SetVerticesDirty();
            }
        }

        /// <summary>頂点の高さに応じて、元の色へ上下の色を掛け合わせます。</summary>
        public override void ModifyMesh(VertexHelper vertexHelper)
        {
            if (!IsActive() || vertexHelper.currentVertCount == 0)
            {
                return;
            }

            UIVertex vertex = new UIVertex();
            float bottom = float.MaxValue;
            float top = float.MinValue;
            for (int index = 0; index < vertexHelper.currentVertCount; index++)
            {
                vertexHelper.PopulateUIVertex(ref vertex, index);
                bottom = Mathf.Min(bottom, vertex.position.y);
                top = Mathf.Max(top, vertex.position.y);
            }

            for (int index = 0; index < vertexHelper.currentVertCount; index++)
            {
                vertexHelper.PopulateUIVertex(ref vertex, index);
                float ratio = Mathf.InverseLerp(bottom, top, vertex.position.y);
                vertex.color = (Color)vertex.color * Color.Lerp(_bottomColor, _topColor, ratio);
                vertexHelper.SetUIVertex(vertex, index);
            }
        }
    }
}
