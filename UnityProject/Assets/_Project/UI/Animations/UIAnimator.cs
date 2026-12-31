using System.Collections;
using UnityEngine;

namespace NepalTrek.UI.Animations
{
    /// <summary>
    /// Lightweight, allocation-minimal UI animation utilities (fade, scale punch, smooth hover).
    /// </summary>
    public static class UIAnimator
    {
        public static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration, bool deactivateOnZero = false)
        {
            if (group == null) yield break;
            group.gameObject.SetActive(true);
            float t = 0f;
            group.alpha = from;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, duration)));
                yield return null;
            }
            group.alpha = to;
            group.interactable = to > 0.5f;
            group.blocksRaycasts = to > 0.5f;
            if (deactivateOnZero && to <= 0.01f) group.gameObject.SetActive(false);
        }

        public static IEnumerator ScalePunch(Transform target, float peakScale = 1.06f, float duration = 0.16f)
        {
            if (target == null) yield break;
            Vector3 start = Vector3.one;
            Vector3 peak = Vector3.one * peakScale;
            float half = duration * 0.5f;
            float t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(start, peak, t / half);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(peak, start, t / half);
                yield return null;
            }
            target.localScale = start;
        }
    }
}
