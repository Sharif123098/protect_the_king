using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The pause of the phone: go on, how fast the view turns, help with aiming, picture, sound, main menu, leave.
    public sealed partial class Glass
    {
        const int Entries = 8;
        readonly RectTransform[] entryAt = new RectTransform[Entries];
        readonly Text[] entry = new Text[Entries];
        readonly Image[] crest = new Image[Entries];
        static readonly Crest[] crests = { Crest.Crown, Crest.Wheel, Crest.Aim, Crest.Picture, Crest.Horn, Crest.Tower, Crest.Door, Crest.Coin };
        int pressed = -1; // gives way under the finger
        float pressedAt;
        float timeBefore = 1;
        int sure; // the entry that has asked back
        Text trouble, feeling;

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
            entry[1].text = "Turning speed";
            feeling.text = MenuKit.Number(Phone.Feeling);
            entry[2].text = "Help with aiming:  " + (Phone.Help > 0 ? "on" : "off");
            entry[3].text = "Picture:  " + Phone.Picture + (Phone.State.Length > 0 ? "   (" + Phone.State + ")" : "");
            entry[4].text = "Sound:  " + (Phone.Sound ? "on" : "off");
            crest[4].sprite = MenuArt.Of(Phone.Sound ? Crest.Horn : Crest.Mute);
            trouble.text = Phone.Trouble;
            string really = Game.CanContinue ? "Really? You go on from the last rest" : "Really leave? The journey ends.";
            entry[5].text = sure == 5 ? really : "Main menu";
            entry[7].text = "Shop:  " + Purse.Coins + " coins";
            entry[6].text = sure == 6 ? really : "Leave the game";
        }

        /// A finger came down on the menu.
        void Pick(Vector2 at)
        {
            if (Curtain.Covers || ShopScreen.Now != null) return; // on the way out, or in the shop
            Vector2 middle = size * 0.5f;
            for (int i = 0; i < Entries; i++)
            {
                Vector2 off = at - middle - entryAt[i].anchoredPosition, half = entryAt[i].sizeDelta * 0.5f;
                if (Mathf.Abs(off.x) > half.x || Mathf.Abs(off.y) > half.y) continue;
                if (pressed >= 0) entryAt[pressed].localScale = Vector3.one;
                pressed = i;
                pressedAt = Time.unscaledTime;
                switch (i)
                {
                    case 0: OpenMenu(false); return;
                    case 1: if (off.x < 60) return; Phone.Feel(off.x < 166 ? -0.1f : 0.1f); break; // the words themselves change nothing
                    case 2: Phone.TurnHelp(); break;
                    case 3: Phone.TurnPicture(); break;
                    case 4: Phone.TurnSound(); break;
                    case 7: sure = 0; ShopScreen.Open(Write); return;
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

        /// The entry that was touched springs back.
        void Spring()
        {
            if (pressed < 0) return;
            float k = Mathf.Clamp01((Time.unscaledTime - pressedAt) / 0.22f), size = 1 - 0.055f * (1 - k) * (1 - k);
            entryAt[pressed].localScale = new Vector3(size, size, 1);
            if (k >= 1) pressed = -1;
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
                bool main = i == 0;
                var back = Box("Entry", place, new Vector2(560, main ? 78 : 62), MenuArt.Fill, main ? new Color(1, 0.79f, 0.38f) : i == 6 ? new Color(0.14f, 0.175f, 0.24f) : new Color(0.2f, 0.26f, 0.37f), out var plate);
                back.anchorMin = back.anchorMax = Vector2.one * 0.5f;
                back.anchoredPosition = new Vector2(0, main ? 288 : i == 7 ? 206 : 206 - i * 73);
                plate.type = Image.Type.Sliced;
                MenuKit.Framed(plate).color = main ? Color.white : new Color(0.85f, 0.83f, 0.79f);
                crest[i] = MenuKit.Box("Sign", back, new Vector2(0, 0.5f), new Vector2(18, 0), Vector2.one * (main ? 44 : 36), main ? MenuKit.Ink : MenuKit.Gold, MenuArt.Of(crests[i]));
                entryAt[i] = back;
                entry[i] = Word("Words", back, new Vector2(18, 0), main ? 33 : 26, "");
                entry[i].enabled = true;
                entry[i].color = main ? MenuKit.Ink : Bone;
                if (i == 1)
                {
                    entry[i].rectTransform.anchoredPosition = new Vector2(-90, 0);
                    foreach (int side in new[] { -1, 1 })
                    {
                        var plus = MenuKit.Plate("Plate", back, Vector2.one * 0.5f, new Vector2(166 + side * 71, 0), new Vector2(76, 54), new Color(0.14f, 0.175f, 0.24f), out _);
                        MenuKit.Label("Sign", plus.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(60, 50), 32, TextAnchor.MiddleCenter, Bone, side < 0 ? "-" : "+");
                    }
                    feeling = Word("Number", back, new Vector2(166, 0), 26, "");
                    feeling.enabled = true;
                }
                if (main) entry[i].GetComponent<Shadow>().effectColor = new Color(1, 0.95f, 0.75f, 0.4f);
            }
        }
    }
}
