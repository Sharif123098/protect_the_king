using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The pause of the phone: go on, how fast the view turns, help with aiming, picture, sound, leave.
    public sealed partial class Glass
    {
        const int Entries = 6;
        readonly RectTransform[] entryAt = new RectTransform[Entries];
        readonly Text[] entry = new Text[Entries];
        float timeBefore = 1;
        bool sure;
        Text trouble;

        void OpenMenu(bool open)
        {
            if (open == menuOpen || open && (Journey.Over || Choices.Open)) return;
            if (menuCanvas == null) BuildMenu();
            menuOpen = open;
            menuCanvas.enabled = open;
            sure = false;
            Release();
            if (sneaks) Controls.Press(Act.Sneak, true);
            if (open)
            {
                if (Commander.Instance != null) Commander.Instance.DropWheel();
                timeBefore = Time.timeScale;
                Time.timeScale = 0;
                Write();
            }
            else Time.timeScale = timeBefore > 0 ? timeBefore : 1;
            AudioListener.pause = open;
        }

        void Write()
        {
            entry[0].text = "Go on";
            entry[1].text = "Turning speed    -    " + Phone.Feeling.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "    +";
            entry[2].text = "Help with aiming:  " + (Phone.Help > 0 ? "on" : "off");
            entry[3].text = "Picture:  " + Phone.Picture + (Phone.State.Length > 0 ? "   (" + Phone.State + ")" : "");
            entry[4].text = "Sound:  " + (Phone.Sound ? "on" : "off");
            trouble.text = Phone.Trouble;
            entry[5].text = sure ? "Really leave? The journey ends." : "Leave the game";
        }

        /// A finger came down on the menu.
        void Pick(Vector2 at)
        {
            Vector2 middle = size * 0.5f;
            for (int i = 0; i < Entries; i++)
            {
                Vector2 off = at - middle - entryAt[i].anchoredPosition, half = entryAt[i].sizeDelta * 0.5f;
                if (Mathf.Abs(off.x) > half.x || Mathf.Abs(off.y) > half.y) continue;
                switch (i)
                {
                    case 0: OpenMenu(false); return;
                    case 1: Phone.Feel(off.x < 40 ? -0.1f : 0.1f); break;
                    case 2: Phone.TurnHelp(); break;
                    case 3: Phone.TurnPicture(); break;
                    case 4: Phone.TurnSound(); break;
                    case 5: if (sure) { PlayerPrefs.Save(); Application.Quit(); } sure = !sure; Write(); return;
                }
                sure = false;
                Write();
                return;
            }
        }

        void BuildMenu()
        {
            menuCanvas = Layer("Menu", 30, transform, out var place);
            var dark = Box("Dark", place, Vector2.zero, null, new Color(0.008f, 0.01f, 0.014f, 0.93f), out _);
            dark.anchorMax = Vector2.one;
            trouble = Word("Trouble", place, Vector2.zero, 13, "");
            trouble.enabled = true;
            trouble.rectTransform.anchorMin = trouble.rectTransform.anchorMax = new Vector2(0.5f, 0);
            trouble.rectTransform.anchoredPosition = new Vector2(0, 22);
            trouble.color = new Color(0.95f, 0.5f, 0.4f);
            for (int i = 0; i < Entries; i++)
            {
                var back = Box("Entry", place, new Vector2(520, 74), null, i == 0 ? new Color(0.16f, 0.12f, 0.06f, 0.95f) : new Color(0.06f, 0.07f, 0.09f, 0.95f), out _);
                back.anchorMin = back.anchorMax = Vector2.one * 0.5f;
                back.anchoredPosition = new Vector2(0, 215 - i * 86);
                entryAt[i] = back;
                entry[i] = Word("Words", back, Vector2.zero, 26, "");
                entry[i].enabled = true;
                entry[i].color = i == 0 ? Gold : Bone;
            }
        }
    }
}
