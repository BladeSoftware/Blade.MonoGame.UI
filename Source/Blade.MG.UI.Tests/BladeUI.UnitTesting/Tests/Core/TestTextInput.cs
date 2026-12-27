using Blade.MG.Input;
using Blade.MG.UI;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace BladeUI.UnitTesting.Tests.Core
{
    /// <summary>What's typed comes from the operating system, so that it suits the user's keyboard.</summary>
    [TestClass]
    public class TestTextInput
    {
        private FakeUIManager uiManager;
        private EmptyUI ui;
        private TextBox textBox;

        [TestInitialize]
        public void ShowTextBox()
        {
            uiManager = new FakeUIManager();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
            FakeGame.Instance.Services.AddService(typeof(UIManager), uiManager);
            ui = new EmptyUI();
            textBox = new TextBox { Text = "", Width = 180, Height = 40 };
            ui.AddChild(textBox);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            ui.SetFocusAsync(textBox).GetAwaiter().GetResult();
        }

        [TestCleanup]
        public void LetGo()
        {
            Keyboard();
            uiManager.Dispose();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
        }

        private void Keyboard(params Keys[] down)
        {
            typeof(Blade.MG.Input.KeyboardInput).GetMethod("UpdateState", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(InputManager.Keyboard, new object[] { new KeyboardState(down) });
            uiManager.PerformLayout();
        }

        private class KeyCounter : EmptyUI
        {
            public int Presses;

            public override System.Threading.Tasks.Task HandleKeyPressAsync(UIWindow uiWindow, Blade.MG.UI.Events.UIKeyEvent uiEvent)
            {
                Presses++;
                return System.Threading.Tasks.Task.CompletedTask;
            }
        }

        [TestMethod]
        public void HeldKey_RepeatsAtAFixedRate()
        {
            var counter = new KeyCounter();
            uiManager.AddUI(counter);

            // Many more frames than there are repeats
            var time = System.Diagnostics.Stopwatch.StartNew();
            while (time.ElapsedMilliseconds < 450)
            {
                Keyboard(Keys.Left);
            }

            Assert.AreEqual(1, counter.Presses);

            while (time.ElapsedMilliseconds < 1200)
            {
                Keyboard(Keys.Left);
            }

            // The press itself, and 700 ms / 35 ms = 20 repeats
            Assert.IsTrue(counter.Presses >= 17 && counter.Presses <= 23, $"{counter.Presses} presses");
        }

        // As MonoGame does
        private static void Send(string text)
        {
            var window = FakeGame.Instance.Window;
            var handlers = (EventHandler<TextInputEventArgs>)typeof(GameWindow).GetField("TextInput", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window);
            foreach (char c in text)
            {
                handlers?.Invoke(window, new TextInputEventArgs(c, Keys.None));
            }
        }

        private void Type(string text, params Keys[] keys)
        {
            Send(text);
            Keyboard(keys);
            Keyboard();
        }

        [TestMethod]
        public void WhatTheSystemSends_IsTyped_NotTheUSKey()
        {
            Type("a", Keys.A);
            Type("é", Keys.D2); // French
            Type("q", Keys.A);
            Type("ö", Keys.OemTilde); // German
            Assert.AreEqual("aéqö", textBox.Text.Value);
        }

        [TestMethod]
        public void KeyThatTypesNothingYet_AddsNothing()
        {
            Type("", Keys.OemQuotes); // An accent, waiting for its letter
            Assert.AreEqual("", textBox.Text.Value);
            Type("ë", Keys.E);
            Assert.AreEqual("ë", textBox.Text.Value);
        }

        [TestMethod]
        public void ControlCharacters_AreLeftToTheKeys()
        {
            Type("ab");
            Type("\b", Keys.Back);
            Assert.AreEqual("a", textBox.Text.Value);
            Type("\u0013", Keys.LeftControl, Keys.S);
            Type(" ", Keys.LeftControl, Keys.Space);
            Type("\ud83d\ude00");
            Assert.AreEqual("a", textBox.Text.Value);
        }

        [TestMethod]
        public void AltGr_TypesInsteadOfSelectingAll()
        {
            Type("x");
            Type("ą", Keys.LeftControl, Keys.RightAlt, Keys.A); // Polish
            Assert.AreEqual("xą", textBox.Text.Value);
        }

        [TestMethod]
        public void MaxLength_AlsoCountsSeveralAtOnce()
        {
            textBox.MaxLength = 3;
            Type("abcde");
            Assert.AreEqual("abc", textBox.Text.Value);
        }

        [TestMethod]
        public void NothingIsKept_ForABoxThatGetsFocusLater()
        {
            ui.SetFocusAsync(null).GetAwaiter().GetResult();
            Type("lost");
            ui.SetFocusAsync(textBox).GetAwaiter().GetResult();
            Keyboard();
            Assert.AreEqual("", textBox.Text.Value);
        }

        [TestMethod]
        public void EditableComboBox_CanBeTypedIn_WhileItsListIsOpen()
        {
            var combo = new ComboBox { Width = 200, Height = 40, IsEditable = true, ItemsSource = new List<object> { "Élan", "Zebra" } };
            ui.AddChild(combo);
            uiManager.PerformLayout();
            var editBox = ((Blade.MG.UI.Controls.Templates.ComboBoxTemplate)combo.Content).EditBox;
            ui.SetFocusAsync(editBox).GetAwaiter().GetResult();
            Type("É", Keys.D2);
            Keyboard(Keys.Down);
            Keyboard();
            Assert.AreEqual(2, uiManager.GetWindows.Count, "The list should be open");
            Type("l", Keys.L);
            Assert.AreEqual("Él", combo.Text.Value);
        }

        [TestMethod]
        public void ErrorInAHandler_IsReported()
        {
            var errors = new List<string>();
            void OnError(string doing, Exception ex) => errors.Add($"{doing}: {ex.Message}");
            UIManager.ErrorOccurred += OnError;
            try
            {
                var button = new Blade.MG.UI.Controls.Button { Text = "x", OnActivate = (sender, e) => throw new InvalidOperationException("broken") };
                ui.AddChild(button);
                uiManager.PerformLayout();
                ui.SetFocusAsync(button).GetAwaiter().GetResult();
                Keyboard(Keys.Enter);
                Keyboard();
                CollectionAssert.AreEqual(new[] { "processing keyboard input: broken" }, errors);
            }
            finally
            {
                UIManager.ErrorOccurred -= OnError;
            }
        }
    }
}
