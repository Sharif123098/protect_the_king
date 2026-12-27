using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The pause of the phone: go on, how fast the view turns, help with aiming, picture, sound, main menu, leave.
    public sealed partial class Glass
    {
        const int Entries = 7;
        readonly RectTransform[] entryAt = new RectTransform[Entries];
        readonly Text[] entry = new Text[Entries];
        float timeBefore = 1;
        int sure; // the entry that has asked back
        Text trouble;

        void OpenMenu(bool open)
        {
            if (open == menuOpen || open && (Journey.Over || Choices.Open || Curtain.Covers)) return;
            if (menuCanvas == null) BuildMenu();
            menuOpen = open;
            menuCanvas.enabled = open;
            sure = 0;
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
            string really = Game.CanContinue ? "Really? You go on from the last rest" : "Really leave? The journey ends.";
            entry[5].text = sure == 5 ? really : "Main menu";
            entry[6].text = sure == 6 ? really : "Leave the game";
        }

        /// A finger came down on the menu.
        void Pick(Vector2 at)
        {
            if (Curtain.Covers) return; // on the way out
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
                    case 5: case 6:
                        if (sure != i) { sure = i; Write(); return; }
                        PlayerPrefs.Save();
                        if (i == 5) Game.ToMenu(); else Application.Quit();
                        return;
                }
                sure = 0;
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
                var back = Box("Entry", place, new Vector2(520, 66), null, i == 0 ? new Color(0.16f, 0.12f, 0.06f, 0.95f) : new Color(0.06f, 0.07f, 0.09f, 0.95f), out _);
                back.anchorMin = back.anchorMax = Vector2.one * 0.5f;
                back.anchoredPosition = new Vector2(0, 234 - i * 76);
                entryAt[i] = back;
                entry[i] = Word("Words", back, Vector2.zero, 26, "");
                entry[i].enabled = true;
                entry[i].color = i == 0 ? Gold : Bone;
            }
        }
    }
}
