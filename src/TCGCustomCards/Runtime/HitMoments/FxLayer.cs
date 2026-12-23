using UnityEngine;
using UnityEngine.UI;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>Shows a layer of shapes (<see cref="FxShapes"/>) in the pack opening.</summary>
    internal class FxLayer : Graphic
    {
        private static readonly Texture2D[] Pictures = new Texture2D[3];
        private readonly UIVertex[] _quad = { UIVertex.simpleVert, UIVertex.simpleVert, UIVertex.simpleVert, UIVertex.simpleVert };
        private FxShapes _shapes;

        public override Texture mainTexture => _shapes == null ? s_WhiteTexture : PictureOf(_shapes.Picture);

        /// <param name="shader">null = the normal UI shader.</param>
        public static FxLayer Add(Transform parent, string name, Shader shader)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<FxLayer>();
            l.raycastTarget = false;
            if (shader != null) l.material = new Material(shader) { name = "TCGCC " + name };
            return l;
        }

        /// <summary>null = nothing.</summary>
        public void Show(FxShapes shapes)
        {
            if (shapes == null && _shapes == null) return;
            if (shapes != null && (_shapes == null || _shapes.Picture != shapes.Picture)) SetMaterialDirty();
            _shapes = shapes;
            SetVerticesDirty();
        }

        protected override void OnDestroy()
        {
            if (m_Material != null) Destroy(m_Material); // ours (Add)
            base.OnDestroy();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_shapes == null) return;
            var c = _shapes.Corners;
            for (int i = 0; i + 3 < _shapes.CornerCount; i += 4)
            {
                for (int k = 0; k < 4; k++)
                {
                    int n = (i + k) * FxShapes.PerCorner;
                    _quad[k].position = new Vector3(c[n], c[n + 1], 0f);
                    _quad[k].uv0 = new Vector4(c[n + 2], c[n + 3]);
                    _quad[k].color = new Color(c[n + 4], c[n + 5], c[n + 6], c[n + 7]);
                }
                vh.AddUIVertexQuad(_quad);
            }
        }

        private static Texture2D PictureOf(FxPicture picture)
        {
            var t = Pictures[(int)picture];
            if (t != null) return t;
            var alpha = FxShapes.Paint(picture, out int w, out int h);
            var px = new Color32[alpha.Length];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, alpha[i]);
            t = Pictures[(int)picture] = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "TCGCC moment " + picture, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }
    }
}
