using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The first picture on a phone: the name of the game and how far the world is loaded. It begins when the player touches the glass.
    public sealed class StartScreen : MonoBehaviour
    {
        static readonly string[] advice =
        {
            "Your men follow your eyes. Look at the danger, and they will too.",
            "Sneak up on a sleeping beast, and it never wakes.",
            "A light in the fog may be a friend. It may be hungry, too.",
            "Raise your shield at the right moment, and the enemy stands open.",
            "The king is safest in his carriage. You are safest near your men.",
            "Run out of arrows? Wait a little. Your quiver fills again.",
            "Not every path beside the road is a trap. Some hide gold.",
            "Help a fallen guard up. He will not forget it.",
        };

        [SerializeField] string world = "World";
        Text title, words, tap;
        Image bar;
        AsyncOperation loading;
        Font font;

        IEnumerator Start()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Build();
            words.text = advice[Random.Range(0, advice.Length)];
            yield return null;
            yield return null; // the picture is there before the work begins
            loading = SceneManager.LoadSceneAsync(world);
            loading.allowSceneActivation = false;
            float shown = 0, next = Time.unscaledTime + 6;
            while (shown < 1)
            {
                shown = Mathf.MoveTowards(shown, loading.progress / 0.9f, Time.unscaledDeltaTime * 1.5f);
                bar.rectTransform.sizeDelta = new Vector2(420 * shown, 3);
                if (Time.unscaledTime > next) { next += 6; words.text = advice[Random.Range(0, advice.Length)]; }
                yield return null;
            }
            tap.text = "Tap to set out";
            while (Input.touchCount == 0 && !Input.anyKeyDown)
            {
                tap.color = new Color(0.92f, 0.72f, 0.36f, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3));
                yield return null;
            }
            tap.color = new Color(0.62f, 0.64f, 0.66f);
            tap.text = "The gates open...";
            yield return null;
            yield return null;
            loading.allowSceneActivation = true;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1;
            title = Label(90, 64, new Color(0.86f, 0.84f, 0.78f));
            title.text = "Protect the King";
            words = Label(-30, 21, new Color(0.62f, 0.64f, 0.66f));
            tap = Label(-190, 24, new Color(0.62f, 0.64f, 0.66f));
            tap.text = "The night falls...";
            Line(new Color(1, 1, 1, 0.12f)).rectTransform.sizeDelta = new Vector2(420, 3);
            bar = Line(new Color(0.92f, 0.72f, 0.36f));
            bar.rectTransform.sizeDelta = Vector2.zero;
        }

        Image Line(Color colour)
        {
            var image = new GameObject("Line").AddComponent<Image>();
            image.color = colour;
            image.rectTransform.SetParent(transform, false);
            image.rectTransform.pivot = new Vector2(0, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(-210, -130);
            return image;
        }

        Text Label(float up, int height, Color colour)
        {
            var text = new GameObject("Words").AddComponent<Text>();
            text.rectTransform.SetParent(transform, false);
            text.rectTransform.anchoredPosition = new Vector2(0, up);
            text.rectTransform.sizeDelta = new Vector2(1100, 80);
            text.font = font; text.fontSize = height; text.color = colour; text.alignment = TextAnchor.MiddleCenter;
            return text;
        }
    }
}
