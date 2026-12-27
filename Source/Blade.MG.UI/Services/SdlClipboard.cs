using Microsoft.Xna.Framework;
using System.Runtime.InteropServices;

namespace Blade.MG.UI.Services
{
    /// <summary>
    /// The clipboard on Linux and macOS, by way of SDL, which MonoGame has already loaded there for its
    /// window. Only for the game's own thread.
    /// </summary>
    internal static class SdlClipboard
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetTextFunction();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SetTextFunction(IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FreeFunction(IntPtr memory);

        private static readonly GetTextFunction getText;
        private static readonly SetTextFunction setText;
        private static readonly FreeFunction free;

        static SdlClipboard()
        {
            // As MonoGame's packages name it
            foreach (string name in new[] { "libSDL2-2.0.so.0", "libSDL2-2.0.0.dylib", "libSDL2.dylib", "SDL2.dll" })
            {
                // Looks where MonoGame's own files are, so this is the same SDL and not another one on the computer
                if (NativeLibrary.TryLoad(name, typeof(Game).Assembly, null, out IntPtr library)
                    && NativeLibrary.TryGetExport(library, "SDL_GetClipboardText", out IntPtr get)
                    && NativeLibrary.TryGetExport(library, "SDL_SetClipboardText", out IntPtr set)
                    && NativeLibrary.TryGetExport(library, "SDL_free", out IntPtr release))
                {
                    getText = Marshal.GetDelegateForFunctionPointer<GetTextFunction>(get);
                    setText = Marshal.GetDelegateForFunctionPointer<SetTextFunction>(set);
                    free = Marshal.GetDelegateForFunctionPointer<FreeFunction>(release);
                    return;
                }
            }
        }

        /// <returns>False if there's no clipboard to use.</returns>
        public static bool TrySetText(string text)
        {
            if (setText == null)
            {
                return false;
            }

            IntPtr memory = Marshal.StringToCoTaskMemUTF8(text);
            try
            {
                return setText(memory) == 0;
            }
            finally
            {
                Marshal.FreeCoTaskMem(memory);
            }
        }

        /// <returns>Empty if there's no text, or null if there's no clipboard to use.</returns>
        public static string GetText()
        {
            if (getText == null)
            {
                return null;
            }

            IntPtr memory = getText();
            if (memory == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                return Marshal.PtrToStringUTF8(memory);
            }
            finally
            {
                free(memory);
            }
        }
    }
}
