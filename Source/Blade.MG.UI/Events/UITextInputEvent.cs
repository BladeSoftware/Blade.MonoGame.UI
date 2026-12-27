namespace Blade.MG.UI.Events
{
    /// <summary>Text that was typed, as the operating system understood it for the user's own keyboard.</summary>
    public class UITextInputEvent : UIEvent
    {
        public string Text;
    }
}
