using Blade.MG.UI.Components;
using Blade.MG.UI.Events;
using Blade.MG.UI.Models;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Blade.MG.UI.Controls
{
    public class ModalBase : UIWindow
    {
        // Services
        private UIManager uiManager;

        // Completed (true = closed, false = timed out) from UIManager's main-thread queue, so
        // whatever awaited ShowAsync resumes inside Update() on the game thread. Deliberately NOT
        // created with RunContinuationsAsynchronously, and deliberately awaited without
        // ConfigureAwait(false): either one would resume callers on a thread-pool thread, where
        // touching the control tree or the GraphicsDevice races the game loop.
        private TaskCompletionSource<bool> closedSource;

        public ModalBase()
        {
            IsModal = true;
            DefaultZIndex = UIManager.MaxZIndex;
        }

        //public override void Initialize(Game game)
        //{
        //    base.Initialize(game);

        //    uiManager = game.Services.GetService<UIManager>();

        //    if (uiManager == null)
        //    {
        //        throw new InvalidOperationException("UIManager service not found. Make sure UIManager is added to the Game Services.");
        //    }

        //    isInitialized = true;
        //}

        /// <summary>
        /// Shows the modal synchronously (non-blocking, does not wait for result)
        /// </summary>
        public void Show(Game game)
        {
            uiManager ??= game.Services.GetService<UIManager>();

            if (uiManager == null)
            {
                throw new InvalidOperationException("UIManager service not found. Make sure UIManager is added to the Game Services.");
            }

            uiManager.Add(this);

            this.Visible = Visibility.Visible;
        }

        //public async Task ShowAsync(Game game)
        //{
        //    manualResetEventSlim.Reset();

        //    uiManager = uiManager ?? game.Services.GetService<UIManager>();
        //    uiManager.Add(this);

        //    manualResetEventSlim.Wait();
        //}

        /// <summary>
        /// Shows the modal asynchronously and waits for user interaction to complete.
        /// The game loop continues to run while waiting.
        /// </summary>
        public async Task ShowAsync(Game game)
        {
            uiManager ??= game.Services.GetService<UIManager>();

            if (uiManager == null)
            {
                throw new InvalidOperationException("UIManager service not found. Make sure UIManager is added to the Game Services.");
            }

            closedSource ??= new TaskCompletionSource<bool>();
            var closed = closedSource;

            uiManager.Add(this);
            this.Visible = Visibility.Visible;

            // Wait for the modal to be closed
            // Game loop continues while waiting here
            await closed.Task;
        }

        /// <summary>
        /// Shows the modal with a timeout
        /// </summary>
        public async Task<bool> ShowAsync(Game game, TimeSpan timeout)
        {
            uiManager ??= game.Services.GetService<UIManager>();

            if (uiManager == null)
            {
                throw new InvalidOperationException("UIManager service not found.");
            }

            closedSource ??= new TaskCompletionSource<bool>();
            var closed = closedSource;

            uiManager.Add(this);
            this.Visible = Visibility.Visible;

            // The timer fires on a thread-pool thread, so it only queues the completion.
            using var timer = new Timer(
                _ => uiManager.QueueOnMainThread(() => closed.TrySetResult(false)),
                null, timeout, Timeout.InfiniteTimeSpan);

            // Returns true if completed, false if timed out
            return await closed.Task;
        }

        /// <summary>
        /// Closes the modal and removes it from the UI manager. Callers awaiting ShowAsync resume
        /// on the game thread at the start of the next Update(), so set any result first.
        /// </summary>
        public void CloseModal()
        {
            uiManager ??= Game.Services.GetService<UIManager>();
            uiManager.Remove(this);

            // Detach the source so the next ShowAsync on this instance waits on a fresh one.
            var closed = closedSource;
            closedSource = null;

            if (closed != null)
            {
                uiManager.QueueOnMainThread(() => closed.TrySetResult(true));
            }
        }

        /// <summary>
        /// Closes the modal without a choice having been made (e.g. Escape). Modals that return
        /// a result override this to supply a "cancelled" one, so callers never see null.
        /// </summary>
        protected virtual Task DismissAsync()
        {
            CloseModal();
            return Task.CompletedTask;
        }

        public void ReturnAsyncResult()
        {
        }

        // Escape closes any modal derived from this base (dialogs, menus - see Menu : ModalBase)
        // without needing each one to implement its own handler, mirroring the existing
        // ComboBox.HandleKeyPressAsync Escape-to-close-dropdown convention. Checked before
        // propagating further so content inside the modal (e.g. a focused TextBox) doesn't
        // also react to the same Escape press.
        public override async Task HandleKeyPressAsync(UIWindow uiWindow, UIKeyEvent uiEvent)
        {
            if (uiEvent.Key == Keys.Escape && !uiEvent.Handled)
            {
                uiEvent.Handled = true;
                await DismissAsync();
                return;
            }

            await base.HandleKeyPressAsync(uiWindow, uiEvent);
        }

    }
}
