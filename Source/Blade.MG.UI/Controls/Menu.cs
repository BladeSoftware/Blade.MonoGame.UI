using Blade.MG.Input;
using Blade.MG.UI.Components;
using Blade.MG.UI.Events;
using Blade.MG.UI.Models;
using Microsoft.Xna.Framework;

namespace Blade.MG.UI.Controls
{
    public class Menu : ModalBase
    {
        public List<IMenuOption> Options { get; set; }

        private MenuResult Result { get; set; }

        public Action<MenuResult> OnClose { get; set; }
        public Func<MenuResult, Task> OnCloseAsync { get; set; }


        public override void LoadContent()
        {
            base.LoadContent();

            BuildScreen(Game);
        }

        public void BuildScreen(Game game)
        {
            // Add a panel that fills the screen and blocks input to underlying controls
            var panel = new Panel
            {
                IsHitTestVisible = true,
                //Background = new Color(Color.DarkGray, 0.75f),
                Background = Color.Transparent,
                Width = new Length(100, LengthUnit.Percent),
                Height = new Length(100, LengthUnit.Percent),
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Stretch
            };

            base.AddChild(panel);

            var border1 = new MenuPopupBorder
            {
                BorderColor = Theme.Outline,
                BorderThickness = new Thickness(1f),
                CornerRadius = new CornerRadius(8),
                Elevation = 4,
                Padding = new Thickness(4),

                Background = Theme.Surface,

                HorizontalAlignment = HorizontalAlignmentType.Absolute,
                VerticalAlignment = VerticalAlignmentType.Absolute,


                Left = InputManager.Mouse.X,
                Top = InputManager.Mouse.Y,
                //Width = 200,
                //Height = 350

            };

            panel.AddChild(border1);


            var optionsStackPanel = new StackPanel()
            {
                Orientation = Orientation.Vertical,
                HorizontalScrollBarVisible = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisible = ScrollBarVisibility.Hidden,
            };

            border1.Content = optionsStackPanel;

            if (Options != null)
            {
                foreach (var option in Options)
                {
                    switch (option)
                    {
                        case MenuOption menuOption:
                            optionsStackPanel.AddChild(new MenuItem
                            {
                                OnActivateAsync = async (sender, uiEvent) => { await OptionSelectedAsync(menuOption.Id); uiEvent.Handled = true; }
                            },
                            this,
                            option);

                            break;

                        case MenuSeparator menuSeparator:
                            optionsStackPanel.AddChild(new MenuItemSeparator
                            {
                                Height = 1,
                                Margin = new Thickness(0, 2),
                                Background = Theme.Outline
                            },
                            this,
                            option);

                            break;

                    }
                }
            }

        }

        protected override void RenderLayout(Rectangle layoutRect)
        {
            base.RenderLayout(layoutRect);
        }

        public new async Task<MenuResult> ShowAsync(Game game)
        {
            await base.ShowAsync(game);

            return Result;
        }

        public override async Task HandleMouseClickEventAsync(UIWindow uiWindow, UIClickEvent uiEvent)
        {
            // Call base first to let children handle the event (menu items)
            await base.HandleMouseClickEventAsync(uiWindow, uiEvent);

            // If a menu item handled the event, don't close the menu here
            if (uiEvent.Handled)
            {
                return;
            }

            // Click was outside menu items (on the transparent panel), close without selecting
            await DismissAsync();

            // Mark as handled to prevent further propagation
            uiEvent.Handled = true;
        }

        protected override Task DismissAsync()
        {
            return CloseWithResultAsync(new MenuResult { Id = null, Data = null, Cancelled = true });
        }

        protected internal void OnMenuItemClicked(MenuItem menuItem)
        {

        }

        protected Task OptionSelectedAsync(string buttonId)
        {
            return CloseWithResultAsync(new MenuResult { Id = buttonId, Data = null, Cancelled = false });
        }

        private async Task CloseWithResultAsync(MenuResult result)
        {
            // Result must be in place before CloseModal releases whoever awaits ShowAsync.
            Result = result;
            CloseModal();

            OnClose?.Invoke(Result);
            await (OnCloseAsync?.Invoke(Result) ?? Task.CompletedTask);

            ReturnAsyncResult();
        }

        // Menu popups are anchored at the mouse position (Left/Top, HorizontalAlignment/
        // VerticalAlignment = Absolute) with no regard for screen edges, so a menu opened near
        // the right or bottom of the screen would otherwise render mostly off-screen. Once
        // Measure has run we know the popup's DesiredSize, so nudge Left/Top back on-screen
        // before the base Arrange turns them into FinalRect - keeping the popup, and everything
        // arranged relative to it, consistent.
        private class MenuPopupBorder : Border
        {
            public override void Arrange(UIContext context, Rectangle layoutBounds, Rectangle parentLayoutBounds)
            {
                float desiredWidth = DesiredSize.Width;
                float desiredHeight = DesiredSize.Height;

                if (!float.IsNaN(desiredWidth) && desiredWidth > 0 && desiredWidth <= parentLayoutBounds.Width)
                {
                    float maxLeft = Math.Max(parentLayoutBounds.Left, parentLayoutBounds.Right - desiredWidth);
                    Left = Math.Clamp(Left, parentLayoutBounds.Left, maxLeft);
                }

                if (!float.IsNaN(desiredHeight) && desiredHeight > 0 && desiredHeight <= parentLayoutBounds.Height)
                {
                    float maxTop = Math.Max(parentLayoutBounds.Top, parentLayoutBounds.Bottom - desiredHeight);
                    Top = Math.Clamp(Top, parentLayoutBounds.Top, maxTop);
                }

                base.Arrange(context, layoutBounds, parentLayoutBounds);
            }
        }
    }
}
