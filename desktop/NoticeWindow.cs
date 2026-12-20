using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

namespace Pulse {
    internal sealed class NoticeWindow:Window {
        internal readonly StartupNotice Note=new();
        internal readonly ScreenView Art;
        internal Action<string> OpenLink=StartupNotice.Browse;
        internal NoticeWindow(Face face,System.Windows.Rect box,double dpi){
            Title=StartupNotice.Title+" · 使用说明";
            AutomationProperties.SetHelpText(this,StartupNotice.Description);
            Width=box.Width;Height=box.Height;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Position=new PixelPoint((int)Math.Round(box.X*dpi),(int)Math.Round(box.Y*dpi));
            SystemDecorations=SystemDecorations.None;CanResize=false;
            TransparencyLevelHint=[WindowTransparencyLevel.Transparent];
            Background=Brushes.Transparent;ShowInTaskbar=false;
            var page=new Canvas{Width=StartupNotice.Width,Height=StartupNotice.Height};
            Content=new Viewbox{Child=page};
            Art=new ScreenView((dc,_)=>face.PaintNotice(dc,Note)){Width=page.Width,Height=page.Height};
            Art.PointerPressed+=(_,e)=>{
                if(e.GetCurrentPoint(Art).Properties.IsLeftButtonPressed && e.GetPosition(Art).Y<92)BeginMoveDrag(e);
            };
            page.Children.Add(Art);
            var hand=new Cursor(StandardCursorType.Hand);
            var empty=new FuncControlTemplate<Button>((_,_)=>new Border{Background=Brushes.Transparent});
            for(int i=0;i<StartupNotice.Targets.Length;i++){
                int id=i;var r=StartupNotice.Targets[id];
                Button key=id==StartupNotice.Skip?new CheckBox():new Button{IsDefault=id==StartupNotice.Done};
                key.Template=empty;key.Width=r.Width;key.Height=r.Height;key.Cursor=hand;
                Canvas.SetLeft(key,r.X);Canvas.SetTop(key,r.Y);
                AutomationProperties.SetName(key,StartupNotice.Labels[id]);
                key.PointerEntered+=(_,_)=>{Note.Hover=id;Art.InvalidateVisual();};
                key.PointerExited+=(_,_)=>{Note.Hover=-1;Art.InvalidateVisual();};
                key.GotFocus+=(_,_)=>{Note.Focus=id;Art.InvalidateVisual();};
                key.LostFocus+=(_,_)=>{Note.Focus=-1;Art.InvalidateVisual();};
                key.Click+=(_,_)=>{
                    if(id==StartupNotice.Done || id==StartupNotice.Close){Close();return;}
                    if(key is CheckBox check){
                        Note.Toggle(check.IsChecked==true);
                        check.IsChecked=Note.Muted;
                    }else Note.Visit(id,OpenLink);
                    Art.InvalidateVisual();
                };
                page.Children.Add(key);
            }
            KeyboardNavigation.SetTabNavigation(page,KeyboardNavigationMode.Cycle);
            KeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
            page.Opacity=0;
            page.Transitions=[new DoubleTransition{Property=OpacityProperty,Duration=TimeSpan.FromMilliseconds(155)}];
            Opened+=(_,_)=>Dispatcher.UIThread.Post(()=>page.Opacity=1);
            Closed+=(_,_)=>{Art.Dispose();hand.Dispose();};
        }
    }
}
