using Blade.MG.UI.Components;
using Blade.MG.UI.Events;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Framework.Utilities;

namespace Blade.MG.UI.Controls
{
    public enum OnScreenKeyboardUse
    {
        /// <summary>On phones and consoles, and wherever a text box is chosen with a gamepad.</summary>
        Auto,
        Always,
        Never
    }

    /// <summary>
    /// For typing without a real keyboard. Text boxes open it by themselves, see Use. This is the system's own
    /// keyboard if MonoGame can show one, and otherwise this window, which works with touch, a mouse or a
    /// gamepad: A types, X deletes, Y is shift, the shoulder buttons move the cursor, Start is done and B cancels.
    /// </summary>
    public class OnScreenKeyboard : ModalBase
    {
        public static OnScreenKeyboardUse Use { get; set; } = OnScreenKeyboardUse.Auto;

        private const int Columns = 10;

        // Each has the same number of keys. Shift only makes a difference for letters.
        private static readonly string[][] pages =
        {
            new[] { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.?" },
            new[] { "1234567890", "!@#$%&*()_", "-+=/\\|:;\"~", "<>[]{}^`€£" },
            new[] { "àáâãäåæçèé", "êëìíîïñòóô", "õöøœùúûüýÿ", "ßąćęłńśźżž" },
        };

        private static bool isOpen;

        private readonly List<List<Button>> rows = new(); // Including the last, with Shift etc.
        private readonly string initialText;
        private readonly string title;
        private readonly int maxLength;

        private TextBox preview;
        private int page;
        private bool isShifted;

        internal string EditedText => preview.Text.Value ?? "";

        /// <summary>The user's answer, or null if they cancelled.</summary>
        private string result;

        private OnScreenKeyboard(string text, string title, int maxLength)
        {
            initialText = text;
            this.title = title;
            this.maxLength = maxLength;
        }

        /// <summary>Whether tapping or clicking a text box should open it.</summary>
        internal static bool IsNeeded => !isOpen && Use switch
        {
            OnScreenKeyboardUse.Always => true,
            OnScreenKeyboardUse.Never => false,
            _ => PlatformInfo.MonoGamePlatform
                is MonoGamePlatform.Android or MonoGamePlatform.iOS or MonoGamePlatform.tvOS
                or MonoGamePlatform.XboxOne or MonoGamePlatform.XboxSeries
                or MonoGamePlatform.PlayStation4 or MonoGamePlatform.PlayStation5 or MonoGamePlatform.NintendoSwitch
        };

        /// <summary>The same for choosing a text box with a gamepad.</summary>
        internal static bool IsNeededForGamePad => !isOpen && Use != OnScreenKeyboardUse.Never;

        // Title, description, text and whether it's a password. Null once it turns out there isn't one.
        internal static Func<string, string, string, bool, Task<string>> SystemKeyboard { get; set; } = KeyboardInput.Show;

        /// <summary>Asks the user to change some text.</summary>
        /// <returns>The new text, or null if they cancelled, or if they're already typing something else.</returns>
        public static async Task<string> EditAsync(Game game, string text, string title = null, int maxLength = 250)
        {
            if (isOpen)
            {
                return null;
            }

            isOpen = true;
            try
            {
                string edited = null;
                if (SystemKeyboard != null)
                {
                    try
                    {
                        edited = await SystemKeyboard(title ?? "", "", text ?? "", false);

                        // That can end on any thread
                        var onMainThread = new TaskCompletionSource();
                        game.Services.GetService<UIManager>().QueueOnMainThread(onMainThread.SetResult);
                        await onMainThread.Task;
                    }
                    catch (Exception ex) when (ex is NotImplementedException or NotSupportedException)
                    {
                        // Don't try again: MonoGame would say that it's already showing one
                        SystemKeyboard = null;
                    }
                }

                if (SystemKeyboard == null)
                {
                    var keyboard = new OnScreenKeyboard(text ?? "", title, maxLength);
                    await keyboard.ShowAsync(game);
                    edited = keyboard.result;
                }

                return edited?.Length > maxLength ? edited[..maxLength] : edited;
            }
            finally
            {
                isOpen = false;
            }
        }

        public override void LoadContent()
        {
            base.LoadContent();

            // Big enough for fingers, but at most the bottom half or so of the screen
            var screen = Game.GraphicsDevice.Viewport;
            int keyHeight = Math.Clamp(Math.Min(screen.Width / Columns, screen.Height / 11), 24, 96);
            int width = Math.Min(screen.Width - 8, keyHeight * 16);

            var overlay = new Grid
            {
                Background = new Color(Theme.Shadow, 0.5f),
                IsHitTestVisible = true // Not to what's behind
            };
            AddChild(overlay);

            var layout = new Grid { Margin = new Thickness(6) };
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(GridUnitType.Star, 1f) });
            int titleHeight = string.IsNullOrEmpty(title) ? 0 : 30;
            foreach (int height in new[] { titleHeight, 50 }.Concat(Enumerable.Repeat(keyHeight, pages[0].Length + 1)))
            {
                layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Pixel, height) });
            }

            overlay.AddChild(new Border
            {
                Content = layout,
                Width = width,
                Height = titleHeight + 50 + keyHeight * (pages[0].Length + 1) + 14,
                HorizontalAlignment = HorizontalAlignmentType.Center,
                VerticalAlignment = VerticalAlignmentType.Bottom,
                Margin = new Thickness(0, 0, 0, 4),
                Background = Theme.Surface,
                BorderColor = Theme.Primary,
                BorderThickness = new Thickness(1f),
                CornerRadius = new CornerRadius(12)
            }, 0, 0);

            if (titleHeight > 0)
            {
                layout.AddChild(new Label
                {
                    Text = title,
                    TextColor = Theme.OnSurface,
                    HorizontalAlignment = HorizontalAlignmentType.Center,
                    VerticalAlignment = VerticalAlignmentType.Center
                }, 0, 0);
            }

            preview = new TextBox
            {
                MaxLength = maxLength,
                Text = initialText,
                Margin = new Thickness(8, 0),
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Center,
                IsTabStop = false,
                CanFocus = false // The keys take turns having focus, but this always looks and works as if it does
            };
            layout.AddChild(preview, 0, 1);
            preview.HasFocus.Value = true;
            preview.CursorPosition = preview.SelectionStart = initialText.Length;

            for (int row = 0; row < pages[0].Length; row++)
            {
                int keyRow = row;
                var keys = Enumerable.Range(0, Columns).Select(column => CreateKey("", () => Type(CharacterAt(keyRow, column)))).ToArray();
                AddRow(layout, row + 2, keys.Select(key => (key, 1f)).ToArray());
            }

            AddRow(layout, pages[0].Length + 2,
                (CreateKey("Shift", ToggleShift), 1.4f),
                (CreateKey("&=", () => ShowPage(page == 1 ? 0 : 1)), 1f),
                (CreateKey("éü", () => ShowPage(page == 2 ? 0 : 2)), 1f),
                (CreateKey("Space", () => Type(" ")), 2f),
                (CreateKey("<", () => MoveCursor(-1)), 0.8f),
                (CreateKey(">", () => MoveCursor(1)), 0.8f),
                (CreateKey("Delete", Backspace), 1.6f),
                (CreateKey("Cancel", CloseModal), 1.6f),
                (CreateKey("Done", Accept), 1.4f));

            ShowPage(0);
            _ = SetFocusAsync(rows[1][0]);
        }

        // Also when the app removes all windows, which nobody waiting for this one hears about
        public override void Dispose()
        {
            isOpen = false;
            base.Dispose();
        }

        private Button CreateKey(string text, Action press)
        {
            var key = new Button
            {
                Text = text,
                Margin = new Thickness(2),
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Stretch,
                OnActivate = (sender, uiEvent) =>
                {
                    uiEvent.Handled = true;
                    press();
                }
            };

            // With a gamepad you have to see from a distance where you are
            key.OnFocusChanged = (sender, uiEvent) =>
            {
                if (uiEvent.Focused)
                {
                    key.SetStyleOverride(nameof(Button.Background), Theme.Primary);
                    key.SetStyleOverride(nameof(Button.TextColor), Theme.OnPrimary);
                }
                else
                {
                    key.ClearStyleOverride(nameof(Button.Background));
                    key.ClearStyleOverride(nameof(Button.TextColor));
                }
            };

            return key;
        }

        private void AddRow(Grid layout, int layoutRow, params (Button Key, float Width)[] keys)
        {
            var row = new Grid();
            row.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Star, 1f) });
            foreach (var (key, width) in keys)
            {
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(GridUnitType.Star, width) });
                row.AddChild(key, row.ColumnDefinitions.Count - 1, 0);
            }

            layout.AddChild(row, 0, layoutRow);
            rows.Add(keys.Select(k => k.Key).ToList());
        }

        private string CharacterAt(int row, int column)
        {
            string character = pages[page][row][column].ToString();
            return isShifted ? character.ToUpperInvariant() : character;
        }

        private void ShowPage(int newPage)
        {
            page = newPage;
            for (int row = 0; row < pages[page].Length; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    rows[row][column].Text.Value = CharacterAt(row, column);
                }
            }
        }

        private void Type(string character)
        {
            preview.AddChar(character);
            if (isShifted)
            {
                ToggleShift(); // For one letter, as on phones
            }
        }

        // ---=== Also for gamepad buttons ===---

        internal void ToggleShift()
        {
            isShifted = !isShifted;
            ShowPage(page);
        }

        internal void Backspace() => preview.HandleBackspace();

        internal void MoveCursor(int direction) => preview.MoveCursor(direction, false, false);

        internal void Accept()
        {
            result = EditedText;
            CloseModal();
        }

        /// <summary>Moves focus to the key in that direction. Goes round at the edges.</summary>
        internal async Task MoveFocusAsync(int x, int y)
        {
            int row = rows.FindIndex(r => r.Contains(FocusedComponent));
            if (row < 0)
            {
                await SetFocusAsync(rows[0][0]);
                return;
            }

            if (y == 0)
            {
                int column = rows[row].IndexOf((Button)FocusedComponent) + x;
                await SetFocusAsync(rows[row][(column + rows[row].Count) % rows[row].Count]);
                return;
            }

            // The last row has other widths
            int center = FocusedComponent.FinalRect.Center.X;
            await SetFocusAsync(rows[(row + y + rows.Count) % rows.Count].MinBy(key => Math.Abs(key.FinalRect.Center.X - center)));
        }

        // With a real keyboard everything goes to the text, except these
        public override async Task HandleKeyPressAsync(UIWindow uiWindow, UIKeyEvent uiEvent)
        {
            if (!uiEvent.Handled && uiEvent.Key == Keys.Enter)
            {
                uiEvent.Handled = true;
                Accept();
                return;
            }

            await base.HandleKeyPressAsync(uiWindow, uiEvent);
        }
    }
}
