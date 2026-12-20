using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Pulse {
    internal static class DesktopProgram {
        internal static string Sandbox;
        [STAThread]
        public static int Main(string[] args){
            bool test=args.Contains("--self-check") || args.Contains("--window-check");
            if(test){
                Sandbox=Path.Combine(Path.GetTempPath(),"DaFeiYu-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Sandbox);
                Environment.SetEnvironmentVariable("CODEX_HOME",Path.Combine(Sandbox,"codex"));
                Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR",Path.Combine(Sandbox,"claude"));
                Environment.SetEnvironmentVariable("DSH_HOME",Path.Combine(Sandbox,"dsh"));
                AppContext.SetData("Pulse.CheckFolder",Sandbox);
                AppDomain.CurrentDomain.SetData("Pulse.AgentSandbox",Sandbox);
            }
            try{
                if(args.Contains("--self-check"))return PortableCheck.Run();
                return RunDesktop(args);
            }catch(Exception e){
                Log(e);return 1;
            }finally{
                if(test && Directory.Exists(Sandbox))Directory.Delete(Sandbox,true);
            }
        }
        internal static void Log(Exception e){
            Console.Error.WriteLine(e);
            try{
                var folder=Sandbox!=null?Environment.CurrentDirectory:UsageReader.Local;
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"error.log"),e.ToString());
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        static int RunDesktop(string[] args){
            string local=UsageReader.Local;
            Directory.CreateDirectory(local);
            FileStream instance;
            try{
                instance=new FileStream(Path.Combine(local,"widget.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            }catch(IOException){
                File.WriteAllText(Path.Combine(local,"show.request"),"");return 0;
            }
            using(instance){
                return AppBuilder.Configure<DesktopApp>().UsePlatformDetect()
                    .With(new X11PlatformOptions{RenderingMode=[X11RenderingMode.Software]})
                    .StartWithClassicDesktopLifetime(args,ShutdownMode.OnMainWindowClose);
            }
        }
    }
    internal sealed class DesktopApp:Application {
        public override void OnFrameworkInitializationCompleted(){
            if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop){
                var args=desktop.Args??Array.Empty<string>();
                var widget=new Widget(args,args.Contains("--window-check"));
                desktop.MainWindow=widget.MainWindow;
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
