using System.Globalization;
using System.Runtime.InteropServices;
namespace DPlayer;
internal sealed class Mpv : IDisposable {
    const string Library = "libmpv-2.dll";
    IntPtr handle;
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr mpv_create();
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int mpv_initialize(IntPtr ctx);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern void mpv_terminate_destroy(IntPtr ctx);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr mpv_error_string(int error);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int mpv_set_option_string(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int mpv_set_property_string(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int mpv_get_property(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, int format, out double value);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int mpv_command_async(IntPtr ctx, ulong reply, IntPtr args);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr mpv_wait_event(IntPtr ctx, double timeout);
    [StructLayout(LayoutKind.Sequential)] struct Event { public int Id; public int Error; public ulong Reply; public IntPtr Data; }
    [StructLayout(LayoutKind.Sequential)] struct EndFile { public int Reason; public int Error; }
    internal static string Error(int code) => Marshal.PtrToStringUTF8(mpv_error_string(code)) ?? $"mpv error {code}";
    static void Check(int code) { if (code < 0) throw new InvalidOperationException(Error(code)); }
    internal Mpv(IntPtr parent, bool smoke = false) {
        handle = mpv_create(); if (handle == IntPtr.Zero) throw new InvalidOperationException("Cannot create playback engine.");
        try {
            Option("config","no"); Option("idle","yes"); Option("terminal","no"); Option("osc","no"); Option("input-default-bindings","no"); Option("input-vo-keyboard","no"); Option("load-scripts","no"); Option("ytdl","no");
            if (smoke) { Option("vo","null"); Option("ao","null"); }
            else { Option("wid", unchecked((uint)parent.ToInt64()).ToString(CultureInfo.InvariantCulture)); Option("hwdec","auto-safe"); }
            Check(mpv_initialize(handle));
        } catch { Dispose(); throw; }
    }
    void Option(string k,string v) => Check(mpv_set_option_string(handle,k,v));
    internal void Set(string k,string v) => Check(mpv_set_property_string(handle,k,v));
    internal double? Number(string k) => mpv_get_property(handle,k,5,out double d)>=0 && double.IsFinite(d) ? d : null;
    internal void Command(params string[] args) {
        IntPtr vector=Marshal.AllocHGlobal((args.Length+1)*IntPtr.Size); var strings=new List<IntPtr>();
        try { foreach(var arg in args) { IntPtr p=Marshal.StringToCoTaskMemUTF8(arg); Marshal.WriteIntPtr(vector,strings.Count*IntPtr.Size,p); strings.Add(p); }
            Marshal.WriteIntPtr(vector,args.Length*IntPtr.Size,IntPtr.Zero); Check(mpv_command_async(handle,0,vector));
        } finally { foreach(var p in strings) Marshal.FreeCoTaskMem(p); Marshal.FreeHGlobal(vector); }
    }
    internal IEnumerable<(int Id,int Error,int Reason)> Events() {
        for(int i=0;i<100;i++) { var p=mpv_wait_event(handle,0); if(p==IntPtr.Zero) yield break; var e=Marshal.PtrToStructure<Event>(p); if(e.Id==0) yield break; var end=e.Id==7&&e.Data!=IntPtr.Zero?Marshal.PtrToStructure<EndFile>(e.Data):default; yield return(e.Id,e.Id==7?end.Error:e.Error,end.Reason); }
    }
    public void Dispose() { if(handle!=IntPtr.Zero) { mpv_terminate_destroy(handle); handle=IntPtr.Zero; } }
}
