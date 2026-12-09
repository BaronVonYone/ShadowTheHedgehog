using UnityEngine;
using UnityEngine.UI;

namespace ShadowTheHedgehog.Components
{
    // A full-screen colour flash that fades out (used by the Super Chaos Blast). Local only.
    public class ScreenFlash : MonoBehaviour
    {
        private Image image;
        private Color color;
        private float duration;
        private float age;

        public static void Play(Color color, float duration)
        {
            GameObject root = new GameObject("ShadowScreenFlash");
            Object.DontDestroyOnLoad(root);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(root.transform, false);
            RectTransform rect = fill.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = fill.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;

            ScreenFlash flash = root.AddComponent<ScreenFlash>();
            flash.image = image;
            flash.color = color;
            flash.duration = Mathf.Max(0.1f, duration);
        }

        private void Update()
        {
            this.age += Time.unscaledDeltaTime;
            float t = this.age / this.duration;
            if (t >= 1f || !this.image)
            {
                Destroy(base.gameObject);
                return;
            }
            // Stays bright for a moment, then fades
            float alpha = t < 0.15f ? 1f : 1f - (t - 0.15f) / 0.85f;
            Color c = this.color;
            c.a *= alpha * alpha;
            this.image.color = c;
        }
    }
}
