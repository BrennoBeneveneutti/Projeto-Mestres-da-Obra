using UnityEngine;

namespace MestreDaObra.Core
{
    /// <summary>Ajusta um RectTransform ao Screen.safeArea (notch, câmera frontal, barra de gestos).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        private Rect last;

        private void Update()
        {
            Rect sa = Screen.safeArea;
            if (sa == last || Screen.width <= 0) return;
            last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
