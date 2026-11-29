using UnityEngine;

namespace MestreDaObra.Core
{
    /// <summary>Nuvem que anda devagar e volta pelo outro lado.</summary>
    public class CloudDrift : MonoBehaviour
    {
        public float speed = 12f;
        private RectTransform rt;
        private void Awake() => rt = (RectTransform)transform;
        private void Update()
        {
            var p = rt.anchoredPosition;
            p.x += speed * Time.deltaTime;
            if (p.x > 720f) p.x = -720f;
            rt.anchoredPosition = p;
        }
    }

    /// <summary>Gira um RectTransform (raios do sol).</summary>
    public class Spin : MonoBehaviour
    {
        public float speed = 6f;
        private void Update() => transform.Rotate(0f, 0f, speed * Time.deltaTime);
    }
}
