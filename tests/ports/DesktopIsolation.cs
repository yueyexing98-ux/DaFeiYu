using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Reflection;
using Forms=System.Windows.Forms;

// The real WPF host needs native HWNDs for capture/restore and popup tests.
// Never present those HWNDs on the user's desktop, even for one compositor
// frame. The test owns no shell and never changes the active input desktop.
static class DesktopIsolation {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,IntPtr dev,IntPtr mode,int flags,uint access,IntPtr security);
    [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr handle);
    [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint threadId);
    [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool GetUserObjectInformation(IntPtr obj,int index,StringBuilder data,int size,out int needed);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Startup {
        public int cb;
        public string reserved,desktop,title;
        public int x,y,width,height,xCount,yCount,fill,flags;
        public short show,bytes;
        public IntPtr reserved2,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo {
        public IntPtr process,thread;
        public int processId,threadId;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcess(string path,StringBuilder args,IntPtr p,IntPtr t,bool inherit,uint flags,IntPtr env,string cwd,ref Startup si,out ProcessInfo pi);
    [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr handle,uint timeout);
    [DllImport("kernel32.dll")]static extern bool GetExitCodeProcess(IntPtr process,out int code);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
    internal static int Run(Func<int> start){
        // STA initialization can already own an OLE window, which prevents
        // SetThreadDesktop. Bind a new process before it creates any HWNDs.
        const string prefix="DaFeiYuTests-";
        var name=new StringBuilder(128);int needed;
        if(!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,name.Capacity*2,out needed))
            throw new System.ComponentModel.Win32Exception();
        if(name.ToString().StartsWith(prefix,StringComparison.Ordinal))return start();
        string target=prefix+Guid.NewGuid().ToString("N");
        var desktop=CreateDesktop(target,IntPtr.Zero,IntPtr.Zero,0,0xc7,IntPtr.Zero);
        if(desktop==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
        try {
            var si=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop=target};
            ProcessInfo pi;
            if(!CreateProcess(Assembly.GetExecutingAssembly().Location,new StringBuilder(Environment.CommandLine),IntPtr.Zero,IntPtr.Zero,true,0,IntPtr.Zero,null,ref si,out pi))
                throw new System.ComponentModel.Win32Exception();
            try{
                int code;
                if(WaitForSingleObject(pi.process,uint.MaxValue)!=0 || !GetExitCodeProcess(pi.process,out code))
                    throw new System.ComponentModel.Win32Exception();
                return code;
            }finally{CloseHandle(pi.thread);CloseHandle(pi.process);}
        }finally{CloseDesktop(desktop);}
    }
}

partial class LiveWidget {
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd,uint message,IntPtr wParam,IntPtr lParam);
    void PrimeMouse(){
        // This desktop has no physical mouse. Dispatch a local WM_MOUSEMOVE
        // after the first native capture to bind WPF's logical mouse device.
        if(!win.CaptureMouse()){
            var hwnd=new System.Windows.Interop.WindowInteropHelper(win).Handle;
            SendMessage(hwnd,0x0200,IntPtr.Zero,new IntPtr(0x00080008));
            Require(win.CaptureMouse(),"mouse provider");
        }
        win.ReleaseMouseCapture();
    }
    void SavedScene(){
        string prefs=System.IO.Path.Combine(dir,"placement.txt");
        Action<string> restart=expected=>{
            W("SavePrefs");
            var v=System.IO.File.ReadAllLines(prefs);
            Require(v[10]==expected,"saved scene "+expected);
            F("CloseSea");
            W("LoadPrefs");
            W("OpenSavedScene",(object)new string[0]);
            Sample(6);
            Require(Is("AtLake")==(expected=="deck") && Is("InCabin")==(expected=="1")
                    && Is("Island")==(expected!="0"),"restored scene "+expected);
        };
        W("OpenCabin");Sample(1);restart("1");
        F("IslandAction","tab0");Sample(6);restart("deck");
        F("IslandAction","creel");Sample(1);restart("deck");
        F("IslandAction","tab4");Sample(6);restart("1");
        W("LeaveIsland");Sample(1);restart("0");
        W("Action","mini");Sample(1);restart("0");
        Require(Is("Mini"),"mini on restart");
        W("OpenSavedScene",(object)new[]{"--island"});Sample(1);
        Require(Is("AtLake") && !Is("Mini"),"explicit deck launch");
        W("OpenSavedScene",(object)new[]{"--cabin"});Sample(1);
        Require(Is("InCabin"),"explicit cabin launch");
        Console.WriteLine("PASS restart in cabin, deck, creel, desktop, mini and explicit launch overrides.");
    }
    void TrayRestore(){
        var tray=(Forms.NotifyIcon)Get(win,"tray");
        Require(tray.Visible && tray.Icon!=null && tray.ContextMenuStrip!=null,"registered tray icon and menu");
        var commands=tray.ContextMenuStrip.Items;
        Require(commands.Count==3 && commands[0].Text=="显示挂件" && commands[2].Text=="退出挂件","tray commands");
        Set(Get(face,"Data"),"Lifetime",30000000L);
        W("OpenIsland");Sample(2);
        Require((bool)F("DineOnDeck"),"start a paid meal");
        Sample(5);
        long next=(long)Get(Ledger,"Next");
        const string rightClick="right-click must not also show the widget";
        W("Action","hide");
        Call(tray,"OnMouseClick",new Forms.MouseEventArgs(Forms.MouseButtons.Right,1,0,0,0));
        Require(!win.IsVisible,rightClick);
        Require(!win.IsVisible && tray.Visible && (long)Get(Ledger,"PausedAt")>0,"hide keeps tray and freezes fishing");
        Sample(120);
        Call(tray,"OnMouseClick",new Forms.MouseEventArgs(Forms.MouseButtons.Left,1,0,0,0));
        Require(win.IsVisible && (long)Get(Ledger,"PausedAt")==0 && (long)Get(Ledger,"Next")==next+1200000000L,
            "left-click restores paused bite");
        W("Action","hide");Sample(4);
        commands[0].PerformClick();
        Require(win.IsVisible && (long)Get(Ledger,"Meals")==1 && Is("AtLake"),"menu restores existing session");
        W("Action","hide");Sample(4);W("Restore");
        Require(win.IsVisible && tray.Visible && (long)Get(Ledger,"Meals")==1,"second launch restore");
        win.WindowState=System.Windows.WindowState.Minimized;Sample(2);
        commands[0].PerformClick();
        Require(win.WindowState==System.Windows.WindowState.Normal && win.IsVisible,"minimized window restored");
        W("OpenCabin");Sample(1);W("Action","hide");commands[0].PerformClick();
        Require(Is("InCabin") && win.IsVisible && (long)Get(Ledger,"PausedAt")!=0,"restore cabin without fishing");
        W("LeaveIsland");Sample(1);W("Action","hide");commands[0].PerformClick();
        Require(!Is("Island") && win.IsVisible && (long)Get(Ledger,"PausedAt")!=0,"restore pet without fishing");
        Console.WriteLine("PASS tray registration, left/right click, menu, restore all modes and minimized window, main rod pause/resume.");
    }
}
