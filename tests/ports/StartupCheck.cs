using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Uses the actual release window on an isolated desktop. Never launch a browser.
partial class LiveWidget {
    void CheckNotice(){
        string flag=Path.Combine(dir,"startup-notice.off");
        Func<Window> current=()=>(Window)Get(win,"notice");
        win.Hide();
        W("EnableStartupNotice");
        Require(current()==null && !File.Exists(flag),"quiet startup");
        W("Restore");
        var first=current();
        Require(first!=null && first.IsVisible && first.Owner==win,"first show");
        W("Restore");
        Require(current()==first && win.OwnedWindows.Count==1,"single reminder");
        Wait(245);
        var page=(Canvas)((Viewbox)first.Content).Child;
        var description=AutomationProperties.GetHelpText(first);
        foreach(var expected in new[]{"1,000 万 Token","去钓鱼","30 分钟","长按饭桶","鱼筐","金币","禁止商用","星月夜Shy"})
            Require(description.Contains(expected),"startup guide and credit: "+expected);
        Func<int,ButtonBase> key=i=>(ButtonBase)page.Children[i+1];
        string[] labels={"星月夜Shy 的 B 站","GitHub 仓库","不再提醒","我知道了","关闭"};
        for(int i=0;i<labels.Length;i++){
            var button=key(i);
            Require(AutomationProperties.GetName(button)==labels[i] && button.Focusable,"control "+i);
            var box=new Rect(Canvas.GetLeft(button),Canvas.GetTop(button),button.Width,button.Height);
            Require(new Rect(0,0,page.Width,page.Height).Contains(box),"visible target "+i);
            for(int j=0;j<i;j++){
                var other=key(j);
                Require(!box.IntersectsWith(new Rect(Canvas.GetLeft(other),Canvas.GetTop(other),other.Width,other.Height)),"distinct target "+i);
            }
            var p=new Point(Canvas.GetLeft(button)+button.Width/2,Canvas.GetTop(button)+button.Height/2);
            DependencyObject hit=(DependencyObject)page.InputHitTest(p);
            while(hit!=null && hit!=button)hit=VisualTreeHelper.GetParent(hit);
            Require(hit==button,"hit area "+i);
        }
        Action<string> capture=name=>{
            first.UpdateLayout();
            var image=new RenderTargetBitmap((int)page.Width*2,(int)page.Height*2,192,192,PixelFormats.Pbgra32);
            image.Render(page);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using(var data=File.Create(Path.Combine(Directory.GetParent(dir).FullName,name+".png")))encoder.Save(data);
        };
        capture("startup");
        string visited=null;
        Set(first,"OpenLink",new Action<string>(s=>visited=s));
        Call(key(0),"OnClick");
        Require(visited=="https://space.bilibili.com/1668680184?spm_id_from=333.1007.0.0" && first.IsVisible,"author link");
        Call(key(1),"OnClick");
        Require(visited=="https://github.com/yueyexing98-ux/DaFeiYu" && first.IsVisible,"repository link");
        Set(first,"OpenLink",new Action<string>(s=>{throw new InvalidOperationException("no browser");}));
        Call(key(1),"OnClick");
        Require(first.IsVisible && !File.Exists(flag),"browser failure");
        capture("startup-error");
        Call(key(3),"OnClick");
        Require(current()==null && !File.Exists(flag),"ordinary dismissal");
        W("Restore");Require(current()==null,"no duplicate on restore");

        W("EnableStartupNotice");
        page=(Canvas)((Viewbox)current().Content).Child;
        Call(key(4),"OnClick");
        Require(current()==null && !File.Exists(flag),"close and remind next time");
        W("EnableStartupNotice");
        win.Hide();
        Require(current()==null,"hide with owner");
        W("Restore");
        Require(current()==null,"restore hidden session");
        W("EnableStartupNotice");
        first=current();page=(Canvas)((Viewbox)first.Content).Child;
        Wait(245);
        var skip=(CheckBox)key(2);
        Directory.CreateDirectory(flag);
        Call(skip,"OnClick");
        Require(skip.IsChecked==false && first.IsVisible,"safe unwritable setting");
        Directory.Delete(flag);
        Call(skip,"OnClick");
        Require(skip.IsChecked==true && File.Exists(flag),"persist check");
        capture("startup-checked");
        Call(skip,"OnClick");
        Require(skip.IsChecked==false && !File.Exists(flag),"undo check");
        Call(skip,"OnClick");
        var esc=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(first),0,Key.Escape){
            RoutedEvent=Keyboard.PreviewKeyDownEvent
        };
        first.RaiseEvent(esc);
        Require(esc.Handled && current()==null && File.Exists(flag),"escape with preference");
        W("EnableStartupNotice");W("Restore");
        Require(current()==null && win.OwnedWindows.Count==0,"muted on restart");
        Console.WriteLine("PASS startup window, five controls, both link targets, missing browser, hidden launch, tray restore, repeat startup, save failure, check/uncheck, close and Esc.");
    }
}
