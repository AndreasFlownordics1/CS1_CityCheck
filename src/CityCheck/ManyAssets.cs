using System;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CS1CityCheck
{
    /// <summary>
    /// Keeps the game open with thousands of assets. Each of them is a button in the menus, and every button and text in the game asks to be
    /// told when Unity has drawn its sheet of letters anew. The game's old Mono tells them in calls inside each other, and a text that is
    /// measured meanwhile can start all of it once more inside the first. There is 1 MB for such calls, and the game closes when it is full.
    /// Here one listener tells them all, one after the other, from the list the game already has of the texts in use.
    /// </summary>
    public static class ManyAssets
    {
        /// <summary>The line is made short each time the menus have got this many more buttons.</summary>
        public const int Step = 500;
        /// <summary>How many times in a row the texts are told at most. The game itself has no end to this.</summary>
        private const int MostRounds = 10;
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;

        private static readonly FieldInfo Line = typeof(Font).GetField("textureRebuilt", Hidden), InUse = typeof(UITextComponent).GetField("sInstances", Hidden);
        private static readonly Action<Font> Ours = Tell;

        private static PoolList<UITextComponent> _texts;
        private static Action<Font> _known;
        private static bool _on, _telling, _again;
        private static int _longest;

        public static void Listen(bool on)
        {
            if (on == _on) return;
            if (!on)
            {
                // The texts that are there keep our listener until the game closes. Without it they would show wrong letters.
                _on = false;
                UIFontManager.callbackRequestCharacterInfo -= Shorten;
                SceneManager.sceneLoaded -= Follow;
                return;
            }
            _texts = InUse == null ? null : InUse.GetValue(null) as PoolList<UITextComponent>;
            if (_texts == null || Line == null || Line.FieldType != typeof(Action<Font>))
            {
                Mod.Log("This version of the game tells its texts about new letters in another way, so nothing is done for many assets.");
                return;
            }
            _on = true;
            // The game calls the first right before it asks Unity for letters. The second comes before a new interface fills its menus.
            UIFontManager.callbackRequestCharacterInfo += Shorten;
            SceneManager.sceneLoaded += Follow;
            Shorten();
        }

        /// <summary>Writes in the log how many there would have been in line.</summary>
        public static void Report()
        {
            if (!_on) return;
            Shorten();
            Mod.Log(_texts.Count + " texts in the interface. At most " + _longest + " were in line for new letters at the same time, and now " + _known.GetInvocationList().Length + ".");
        }

        private static void Follow(Scene scene, LoadSceneMode mode)
        {
            Shorten();
            // The game copies this one for every asset in its menus, and makes them all before it draws the next picture.
            UIComponent button = Singleton<UITemplateManager>.exists ? UITemplateManager.Peek(GeneratedScrollPanel.kPlaceableItemTemplate) : null;
            if (button != null && button.GetComponent<MenuButton>() == null) button.gameObject.AddComponent<MenuButton>();
        }

        /// <summary>Takes the texts that have come since last time out of the line. Everybody else stays in it.</summary>
        public static void Shorten()
        {
            if (!_on) return;
            Action<Font> now = (Action<Font>)Line.GetValue(null);
            if (now != null && ReferenceEquals(now, _known)) return;
            Action<Font> line = Ours;
            if (now != null)
            {
                Delegate[] all = now.GetInvocationList();
                _longest = Math.Max(_longest, all.Length);
                foreach (Delegate d in all)
                    if (!d.Equals(Ours) && !(d.Target is UITextComponent && d.Method.DeclaringType == typeof(UITextComponent))) line += (Action<Font>)d;
            }
            Line.SetValue(null, line);
            _known = line;
        }

        /// <summary>Does what each text does by itself when the game tells it.</summary>
        private static void Tell(Font font)
        {
            // Unity has drawn the letters once more while the texts are told. They all hear it again, but after this round and not inside it.
            if (_telling) { _again = true; return; }
            _telling = true;
            try
            {
                int round = 0;
                do
                {
                    _again = false;
                    for (int i = 0; i < _texts.Count; i++)
                    {
                        UITextComponent text = _texts[i];
                        if (text == null) continue;
                        text.UpdateFontInfo();
                        text.Invalidate();
                    }
                }
                while (_again && ++round < MostRounds);
            }
            finally { _telling = false; }
        }
    }

    /// <summary>Sits on every button in the menus and counts them, so the line stays short while the game is still making them.</summary>
    public class MenuButton : MonoBehaviour
    {
        private static int _made;

        private void OnEnable() { if (++_made % ManyAssets.Step == 0) ManyAssets.Shorten(); }
    }
}
