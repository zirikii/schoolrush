using System.Runtime.InteropServices;

namespace SchoolRush;

/// <summary>
/// The window calls MonoGame keeps to itself: maximizing, a minimum size, and how much of the screen is free.
/// They go to the same SDL library MonoGame has already loaded.
/// </summary>
internal static class SdlNative
{
    private const string Library = "SDL2";

    [Flags]
    public enum WindowFlags : uint
    {
        Shown = 0x4,
        Minimized = 0x40,
        Maximized = 0x80
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int X, Y, W, H;
    }

    static SdlNative() => NativeLibrary.SetDllImportResolver(typeof(SdlNative).Assembly, (name, _, _) =>
    {
        if (name != Library) return IntPtr.Zero;
        var file = OperatingSystem.IsWindows() ? "SDL2.dll" : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(Path.Combine(AppContext.BaseDirectory, file), out var handle) ? handle : NativeLibrary.Load(file);
    });

    [DllImport(Library, EntryPoint = "SDL_GetWindowFlags", CallingConvention = CallingConvention.Cdecl)]
    public static extern WindowFlags GetFlags(IntPtr window);

    [DllImport(Library, EntryPoint = "SDL_MaximizeWindow", CallingConvention = CallingConvention.Cdecl)]
    public static extern void Maximize(IntPtr window);

    [DllImport(Library, EntryPoint = "SDL_RestoreWindow", CallingConvention = CallingConvention.Cdecl)]
    public static extern void Restore(IntPtr window);

    [DllImport(Library, EntryPoint = "SDL_SetWindowMinimumSize", CallingConvention = CallingConvention.Cdecl)]
    public static extern void SetMinimumSize(IntPtr window, int w, int h);

    [DllImport(Library, EntryPoint = "SDL_GetWindowDisplayIndex", CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetDisplayIndex(IntPtr window);

    [DllImport(Library, EntryPoint = "SDL_GetDisplayUsableBounds", CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetUsableBounds(int display, out Rect rect);

    [DllImport(Library, EntryPoint = "SDL_GetWindowBordersSize", CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetBorders(IntPtr window, out int top, out int left, out int bottom, out int right);

    [DllImport(Library, EntryPoint = "SDL_GetCurrentVideoDriver", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr GetCurrentVideoDriver();

    [DllImport(Library, EntryPoint = "SDL_GL_GetProcAddress", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr GetGlFunction([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    private delegate IntPtr GetGlString(uint name);

    public const uint GlRenderer = 0x1F01;
    public const uint GlVersion = 0x1F02;

    public static string VideoDriver => Marshal.PtrToStringUTF8(GetCurrentVideoDriver()) ?? "none";

    /// <summary>What the graphics driver calls itself. Only works on the thread that draws.</summary>
    public static string GlString(uint name) =>
        Marshal.PtrToStringUTF8(Marshal.GetDelegateForFunctionPointer<GetGlString>(GetGlFunction("glGetString"))(name)) ?? "unknown";
}
