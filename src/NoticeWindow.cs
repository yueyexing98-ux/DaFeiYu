#if !PORTABLE
using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Pulse {
    sealed class NoticeWindow : Window {
        sealed class Artwork : FrameworkElement {
            internal Face Painter;
            internal readonly StartupNotice Note=new StartupNotice();
            protected override void OnRender(DrawingContext dc){Painter.PaintNotice(dc,Note);}
        }
        readonly Artwork art;
        internal Action<string> OpenLink=StartupNotice.Browse;
        internal NoticeWindow(Face face,Rect box){
            Width=box.Width;Height=box.Height;Left=box.Left;Top=box.Top;
            Title=StartupNotice.Title+" · 使用说明";
            AutomationProperties.SetHelpText(this,StartupNotice.Description);
            WindowStartupLocation=WindowStartupLocation.Manual;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;
            var page=new Canvas{Width=StartupNotice.Width,Height=StartupNotice.Height};
            Content=new Viewbox{Child=page};
            art=new Artwork{Painter=face,Width=page.Width,Height=page.Height};
            RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
            art.MouseLeftButtonDown+=(s,e)=>{if(e.GetPosition(art).Y<92)DragMove();};
            page.Children.Add(art);
            // Native controls provide standard mouse capture, Tab order,
            // accessibility and checkbox semantics over the shared artwork.
            var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty,Brushes.Transparent);
            var empty=new ControlTemplate(typeof(ButtonBase)){VisualTree=border};
            for(int i=0;i<StartupNotice.Targets.Length;i++){
                int id=i;var r=StartupNotice.Targets[id];
                var key=id==StartupNotice.Skip?(ButtonBase)new CheckBox():new Button{IsDefault=id==StartupNotice.Done};
                key.Template=empty;key.FocusVisualStyle=null;
                key.Width=r.Width;key.Height=r.Height;key.Cursor=Cursors.Hand;
                Canvas.SetLeft(key,r.X);Canvas.SetTop(key,r.Y);
                AutomationProperties.SetName(key,StartupNotice.Labels[id]);
                key.MouseEnter+=(s,e)=>{art.Note.Hover=id;art.InvalidateVisual();};
                key.MouseLeave+=(s,e)=>{art.Note.Hover=-1;art.InvalidateVisual();};
                key.GotKeyboardFocus+=(s,e)=>{art.Note.Focus=id;art.InvalidateVisual();};
                key.LostKeyboardFocus+=(s,e)=>{art.Note.Focus=-1;art.InvalidateVisual();};
                key.Click+=(s,e)=>{
                    if(id==StartupNotice.Close || id==StartupNotice.Done){Close();return;}
                    if(id==StartupNotice.Skip){
                        var check=(CheckBox)key;
                        art.Note.Toggle(check.IsChecked==true);
                        check.IsChecked=art.Note.Muted;
                    }else art.Note.Visit(id,OpenLink);
                    art.InvalidateVisual();
                };
                page.Children.Add(key);
            }
            KeyboardNavigation.SetTabNavigation(page,KeyboardNavigationMode.Cycle);
            PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
            if(SystemParameters.ClientAreaAnimation)
                Loaded+=(s,e)=>page.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(155)));
        }
    }
}
#endif
