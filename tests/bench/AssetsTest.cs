using System;
using System.Collections;
using System.Reflection;
using ColossalFramework.UI;
using CS1CityCheck;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bench
{
    /// <summary>
    /// Thousands of assets in the menus, made from the button in the game's own files. The game closes when too many are in line for new
    /// letters, so this looks at how long the line gets, that all are told all the same, and that every letter on the screen is right.
    /// </summary>
    public class AssetsTest : ModTest
    {
        private const int Many = 6000, Some = 600, InMenu = 200;
        private static readonly FieldInfo Line = typeof(Font).GetField("textureRebuilt", Hidden), Telling = typeof(ManyAssets).GetField("_telling", Hidden);
        private static int _drawn, _size;
        /// <summary>Every other one keeps its text. Those are the ones that show wrong letters when nobody tells them.</summary>
        private readonly UILabel[] _signs = new UILabel[12];
        private int _words;
        private string _said;

        protected override IEnumerator Play()
        {
            Application.logMessageReceived += delegate(string message, string stack, LogType type) { if (message.StartsWith("[CS1_CityCheck]") && message.Contains("texts in the interface")) _said = message; };
            for (int i = 0; i < _signs.Length; i++)
            {
                _signs[i] = (UILabel)Stage.View.AddUIComponent(typeof(UILabel));
                _signs[i].textScale = 1f + i * 0.1f;
                _signs[i].relativePosition = new Vector3(300f, 90f + i * 60f);
                _signs[i].text = "Sign number " + i + " keeps its text";
            }
            yield return Without();
            yield return With();
            yield return OffAndOn();
        }

        // The line

        private static int InLine { get { Delegate line = (Delegate)Line.GetValue(null); return line == null ? 0 : line.GetInvocationList().Length; } }

        private static int Texts { get { return ((ICollection)typeof(UITextComponent).GetField("sInstances", Hidden).GetValue(null)).Count; } }

        /// <summary>Fills hidden menus in one go, as the game does. Gives the most that were in line meanwhile.</summary>
        private int Fill(int buttons)
        {
            UIPanel menu = null;
            int most = 0;
            for (int i = 0; i < buttons; i++)
            {
                if (i % InMenu == 0) menu = (UIPanel)Stage.View.AddUIComponent(typeof(UIPanel));
                menu.isVisible = false;
                menu.AttachUIComponent(UITemplateManager.GetAsGameObject(GeneratedScrollPanel.kPlaceableItemTemplate));
                if (i % 50 == 49) most = Math.Max(most, InLine);
            }
            return most;
        }

        // The letters

        private static void Drawn(Font font) { _drawn++; }

        /// <summary>What Unity does when it has drawn its sheet of letters anew.</summary>
        private static void Tell(UIFont font) { ((Action<Font>)Line.GetValue(null))(((UIDynamicFont)font).baseFont); }

        /// <summary>Half of the signs get another text. Then a few more letters in every picture fill the sheet, until Unity has to give all of them another place.</summary>
        private IEnumerator Write()
        {
            _words++;
            char[] text = new char[30], more = new char[60];
            for (int i = 1; i < _signs.Length; i += 2)
            {
                int from = _words % 3 == 0 ? 0x21 : _words % 3 == 1 ? 0xc0 : 0x410;
                for (int k = 0; k < text.Length; k++) text[k] = (char)(from + (_words * 17 + i * 7 + k) % 60);
                _signs[i].text = new string(text);
            }
            for (int k = 0; k < more.Length; k++) more[k] = (char)(0x410 + k);
            int before = _drawn;
            for (int i = 0; i < 200 && _drawn == before; i++)
            {
                ((UIDynamicFont)_signs[0].font).baseFont.RequestCharactersInTexture(new string(more), 40 + _size++ % 40);
                yield return null;
            }
            Check(_drawn > before, "Unity draws its letters anew");
        }

        private byte[] Picture()
        {
            RenderTexture was = RenderTexture.active;
            CameraClearFlags clear = Stage.Camera.clearFlags;
            Stage.Camera.clearFlags = CameraClearFlags.SolidColor;
            Stage.Camera.backgroundColor = Color.black;
            Stage.Camera.Render();
            RenderTexture.active = Stage.Camera.targetTexture;
            Texture2D t = new Texture2D(Stage.Camera.pixelWidth, Stage.Camera.pixelHeight, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = was;
            Stage.Camera.clearFlags = clear;
            byte[] all = t.GetRawTextureData();
            Destroy(t);
            return all;
        }

        private int _wrong, _lit;

        /// <summary>A text that was not told still points to the places of its old letters. Then the picture changes when all of them are drawn once more.</summary>
        private IEnumerator Compare()
        {
            yield return Write();
            yield return Frames(3);
            byte[] now = Picture();
            foreach (UITextComponent t in Stage.View.GetComponentsInChildren<UITextComponent>()) t.Invalidate();
            yield return Frames(3);
            byte[] again = Picture();
            _lit = _wrong = 0;
            for (int i = 0; i < now.Length; i++) { if (again[i] > 100) _lit++; if (now[i] != again[i]) _wrong++; }
        }

        private IEnumerator Right(string when)
        {
            yield return Compare();
            Check(_lit > 10000 && _wrong == 0, when + ", every letter is right, but " + _wrong + " of " + _lit + " points differ");
        }

        /// <summary>It is measured with new letters each time it is told about the last ones, so all of them are drawn once more in the middle of it.</summary>
        public class Shy : UILabel
        {
            public int Left, Asked, Deepest;
            private int _inside;

            public override void UpdateFontInfo()
            {
                base.UpdateFontInfo();
                if (Left == 0 || !(bool)Telling.GetValue(null)) return;
                Left--;
                Asked++;
                Deepest = Math.Max(Deepest, ++_inside);
                Tell(font);
                _inside--;
            }
        }

        // What happens

        private IEnumerator Without()
        {
            yield return Turn(false);
            Check(UITemplateManager.Peek(GeneratedScrollPanel.kPlaceableItemTemplate) != null, "the game's own button is there");
            int before = InLine, texts = Texts;
            Fill(Some);
            Note("The interface has " + texts + " texts, and " + Some + " assets bring " + (Texts - texts) + " more.");
            Check(Texts - texts >= Some && InLine - before == Texts - texts, "without the mod every one of them is in line: " + (InLine - before));
        }

        private IEnumerator With()
        {
            Font.textureRebuilt += Drawn;
            yield return Turn(true);
            int others = InLine;
            Check(others < 20, "with the mod only a few are left of " + Texts + ": " + others);
            // Unity tells about a new scene when it has read one, and the game's interface is a scene of its own.
            typeof(SceneManager).GetMethod("Internal_SceneLoaded", Hidden).Invoke(null, new object[] { SceneManager.GetActiveScene(), LoadSceneMode.Additive });
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            int most = Fill(Many);
            Note(Many + " assets are put in the menus in " + clock.ElapsedMilliseconds + " ms, with at most " + most + " in line.");
            Check(most <= 2 * ManyAssets.Step, "the line stays short while the menus are filled: " + most);
            yield return Right("with " + Texts + " texts");

            // The same with nobody told, to see that wrong letters would be noticed.
            object line = Line.GetValue(null);
            Line.SetValue(null, (Action<Font>)Drawn);
            UIFontManager.callbackRequestCharacterInfo -= ManyAssets.Shorten;
            yield return Compare();
            Check(_wrong > 1000, "a text that is not told shows wrong letters: " + _wrong);
            UIFontManager.callbackRequestCharacterInfo += ManyAssets.Shorten;
            Line.SetValue(null, line);

            Shy shy = (Shy)Stage.View.AddUIComponent(typeof(Shy));
            shy.text = "Shy";
            yield return Frames(3);
            int drawn = _drawn;
            shy.Left = 6;
            yield return Right("when a text is measured in the middle of it");
            Check(shy.Asked == 6 && shy.Deepest == 1, "all are told again, and never one inside the other: " + shy.Asked + ", " + shy.Deepest);
            Check(_drawn - drawn >= 7, "everybody else in line hears it each time: " + (_drawn - drawn));
            // One that is never content would go on until the game closes.
            shy.Left = 1000;
            shy.Asked = 0;
            Tell(shy.font);
            shy.Left = 0;
            Check(shy.Asked == 10 && shy.Deepest == 1, "it ends, also when a text never has enough: " + shy.Asked);
            yield return Right("after that");
            Check(InLine <= others + 1, "the line is still short: " + InLine);

            int texts = Texts;
            yield return StartMod();
            Note(_said);
            Check(_said != null && _said.StartsWith("[CS1_CityCheck] " + texts + " texts in the interface. At most "), "the log tells how many there are");
            yield return Shoot("1 letters");
        }

        private IEnumerator OffAndOn()
        {
            int before = InLine;
            yield return Turn(false);
            int texts = Texts;
            Fill(Some);
            Check(Mod == null && InLine - before >= Texts - texts, "after the mod is turned off the game does it its own way again: " + InLine);
            yield return Right("then");
            yield return Turn(true);
            Check(InLine <= before, "on again it is short again: " + InLine);
            yield return Right("and then");
            Font.textureRebuilt -= Drawn;
        }
    }
}
