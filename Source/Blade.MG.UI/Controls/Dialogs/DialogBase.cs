using Blade.MG.UI.Models;

namespace Blade.MG.UI.Controls.Dialogs
{
    public class DialogBase : ModalBase
    {
        public List<DialogButton> Buttons { get; set; }
        public DialogResult Result { get; set; }

        public Action<DialogResult> OnClose { get; set; }
        public Func<DialogResult, Task> OnCloseAsync { get; set; }


        // Dismissed without pressing a button (e.g. Escape): Id is null, Result itself never is.
        protected override Task DismissAsync() => DialogButtonPressedAsync(null);

        protected async Task DialogButtonPressedAsync(string buttonId)
        {
            // Result must be in place before CloseModal releases whoever awaits ShowAsync.
            Result = new DialogResult
            {
                Id = buttonId,
                Data = null
            };

            CloseModal();

            OnClose?.Invoke(Result);
            await (OnCloseAsync?.Invoke(Result) ?? Task.CompletedTask);

            ReturnAsyncResult();
        }

    }
}
