using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Globalization;

namespace Pulse {
    // Both window hosts route clicks, source switches, saved settings and
    // scene changes through one controller and the same game clock.
    partial class Widget {
        readonly Face face=new Face(new Fishery(UsageReader.Local));
        readonly AgentUsage reader=new AgentUsage(UsageReader.Home,UsageReader.Local);
        readonly string prefs=Path.Combine(UsageReader.Local,"placement.txt");
        bool pending;
        Point? held;
        string releaseTarget="";
        Point petPosition;
        double displayScale=1;
        Point ScenePosition {get{return new Point(Left+face.Stage.X*displayScale,Top+face.Stage.Y*displayScale);}}
        // Older placements used "1" for the cabin and "0" for a desktop
        // pet. Keep those values distinct from the deck on restart.
        string startScene="1";
        internal void OpenSavedScene(string[] args){
            BindDshSwitch(args);
            if(args.Contains("--island"))OpenIsland();
            else if(args.Contains("--cabin"))OpenCabin();
            else if(!face.Mini && startScene=="deck")OpenIsland();
            else if(!face.Mini && startScene=="1")OpenCabin();
        }
        bool desktopFromDeck,retiredFlag;
        void LoadPrefs() {
            try {
                var v=File.ReadAllLines(prefs);
                if(v.Length<6) return;
                double l=double.Parse(v[0],CultureInfo.InvariantCulture),t=double.Parse(v[1],CultureInfo.InvariantCulture);
                if(!double.IsNaN(l+t) && !double.IsInfinity(l+t)) {Left=l; Top=t;}
                face.Mini=v[2]=="1"; face.Pinned=v[3]=="1";
                startScene=v.Length<11?"1":v[10];
                if(v.Length>11)face.YachtOpen=v[11]=="1";
                if(v.Length>12)face.SuiteOpen=v[12]=="1";
                desktopFromDeck=v.Length>13 && v[13]=="deck";
                face.AutoFeed=v.Length<15 || v[14]!="0";
                int mask;
                if(v.Length>15 && int.TryParse(v[15],out mask))face.LightsOff=mask&63;
                face.MusicOn=v.Length<17 || v[16]!="0";
                face.EffectsOn=v.Length<18 || v[17]!="0";
                // Retired sandbox flag (line 7) is ignored. Keep both ledgers intact.
                retiredFlag=v.Length>6 && v[6]=="1";
                int days=int.Parse(v[4]),scale=int.Parse(v[5]);
                if(new[]{1,7,30}.Contains(days)) face.Days=days;
                if(v.Length>=10){
                    if(scale==60 || scale==80 || scale==100)face.Scale=scale;
                    face.FishLeft=v[9]=="1";
                    face.RestorePetFacing(desktopFromDeck);
                }
            } catch(Exception) {}
        }
        void SavePrefs() {
            try {
                Directory.CreateDirectory(UsageReader.Local);
                Point pos=face.Island && !face.CompactStage?petPosition:ScenePosition;
                File.WriteAllLines(prefs,new[]{pos.X.ToString(CultureInfo.InvariantCulture),pos.Y.ToString(CultureInfo.InvariantCulture),
                    face.Mini?"1":"0",face.Pinned?"1":"0",face.Days.ToString(),face.Scale.ToString(),"0","0","0",face.FishLeft?"1":"0",
                    face.InCabin?"1":face.Island?"deck":"0",face.YachtOpen?"1":"0",face.SuiteOpen?"1":"0",desktopFromDeck?"deck":"cabin",face.AutoFeed?"1":"0",
                    face.LightsOff.ToString(),face.MusicOn?"1":"0",face.EffectsOn?"1":"0"});
            } catch(Exception) {}
        }
        void Fit() {
            var area=WorkArea();
            Left=Math.Max(area.Left,Math.Min(Left,area.Right-Width));
            Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-Height));
        }
        Point PanelScreen(Point raw){
            return new Point(Left+raw.X*displayScale,Top+raw.Y*displayScale);
        }
        void MovePanel(Point raw){
            var origin=ScenePosition;
            if(face.MovePanelPress(PanelScreen(raw),WorkArea(),origin,displayScale)){
                if(!face.SeparatePanel)PlacePanelHost(origin);
                UpdatePopup();
            }
        }
        void DismissPanel(){
            CancelPanel();
            face.ClearTools();face.Details=false;face.Overlay="";
            if(face.Island && !face.CompactStage)face.IslandAction("tab0");
            SyncPanels();
        }
        void SyncPanels(){
            if(face.LayoutPending){
                if(face.PanelPressed)CancelPanel();
                if(face.SeparatePanel && face.Stage.Size==face.StageSize){
                    var area=WorkArea();var origin=ScenePosition;
                    face.LayoutFace(new Rect((area.X-origin.X)/displayScale,(area.Y-origin.Y)/displayScale,
                        area.Width/displayScale,area.Height/displayScale),displayScale);
                }else Resize(true);
                PointAt(new Point(-1,-1));
            }
            UpdatePopup();
        }
        static bool DeferToRelease(string hit){
            return hit=="bucket" || hit=="creel" || hit=="port" || hit=="lamp" || hit=="sofa" || hit=="piano";
        }
        void HoldStage(Point p,string target){
            // Capture may synchronously update Hover. Retain the coordinates
            // from the press, never the position of a later hover event.
            if(!CaptureMouse())return;
            held=p;releaseTarget=target;
            if(target=="bucket")face.HoldBucket(p);
        }
        void StopBucket(){
            if(!face.HoldingBowl)return;
            face.CancelBucket();held=null;releaseTarget="";
            if(IsMouseCaptured)ReleaseMouseCapture();
        }
        bool PressAt(Point raw,int clicks,ModifierKeys modifiers,bool pressed) {
            if(face.Travelling){
                face.Hover=face.StagePoint(raw);
                if(face.Hit()=="walkBack"){face.IslandAction("walkBack");WakeFrames();}
                return true;
            }
            releaseTarget="";
            Point stagePoint=face.StagePoint(raw);
            if(face.PanelOpen && !face.Side.Contains(raw)){
                string target=face.OverFeedButton(stagePoint)?"":face.SwitchTarget(stagePoint);
                if(face.Details || face.Overlay!=""){DismissPanel();return true;}
                if(face.ToolsOpen)face.ClearTools();
                else if(face.Island)face.IslandAction("tab0");
                if(DeferToRelease(target))HoldStage(stagePoint,target);
                else if(target!=""){face.Hover=stagePoint;face.IslandAction(target);}
                else if(face.CompactStage && face.DeckTarget(stagePoint)!="")HoldStage(stagePoint,"dismiss");
                return true;
            }
            PointAt(face.LocalPoint(raw));
            string hit=face.Hit();
            if(face.Details || face.Overlay!="" || face.QuickOpen && (hit=="details" || hit=="menu")){
                if(face.Clickable(hit) || hit=="back")face.Select(hit);
                SyncPanels();return true;
            }
            if(face.QuickOpen && face.SetSound(hit)){
                SyncAudio();SavePrefs();return true;
            }
            if(hit=="quick" || hit=="dismiss"){
                if(hit=="quick")face.ToggleQuick();else face.ClearTools();
                WakeFrames();
                return true;
            }
            if(face.Island){
                if(DeferToRelease(hit))HoldStage(stagePoint,hit);
                else if(hit=="house")LeaveIsland();
                else if(hit!=""){
                    face.IslandAction(hit);
                    if(face.CompactStage)petPosition=ScenePosition;
                    if(hit=="tab4" || hit=="tab0" || hit=="autoFeed")SavePrefs();
                    TrayInfo();
                }
                else if(face.CompactStage && !face.ToolsOpen)HoldStage(stagePoint,"");
                return true;
            }
            if(face.Clickable(hit) || hit=="back") {face.Select(hit);return false;}
            if(!face.CanGrab(stagePoint))return false;
            if(face.EdgeSheltered){
                edgeGrab=stagePoint;
                if(CaptureMouse())face.HoldEdge();else ReleaseEdge();
                return true;
            }
            // Reserve both presses of the shortcut. The first one must
            // not start a blush, count as a tickle, or cancel a routine.
            if(modifiers==ModifierKeys.Control && !face.Napping && !face.Reading && !face.Waking) {
                if(clicks==2)Action("mini");
                return true;
            }
            if(pressed && CaptureMouse())held=stagePoint;
            return false;
        }
        bool ReleaseAt(Point raw) {
            if(face.EdgeHeld){ReleaseEdge();return true;}
            if(draggingPet){DropPet();return true;}
            if(held.HasValue){
                var start=held.Value;
                string target=releaseTarget;
                bool bowl=target=="bucket" && face.DropBowl(face.StagePoint(raw));
                held=null;releaseTarget="";ReleaseMouseCapture();
                if(bowl){TrayInfo();SyncPanels();return true;}
                if((face.StagePoint(raw)-start).Length<=4){
                    if(target==""){
                        face.Tap(start);FollowMotion(face.SmoothMotion);
                    }else if(DeferToRelease(target) && face.CompactStage && !face.PanelOpen){
                        PointAt(start);
                        if(face.Hit()==target){
                            face.IslandAction(target);
                            if(target=="port" || target=="lamp")SavePrefs();
                            SyncPanels();
                        }
                    }
                }
                return true;
            }
            return false;
        }
        public void OpenCabin() {
            face.ForgetEdge();
            // The desktop menu shares its host with the pet. Contract that
            // host before attaching independent cabin and deck popups.
            bool resize=face.Mini || face.Details || !face.Side.IsEmpty;
            face.ShowCabin();SyncAudio();desktopFromDeck=false;
            if(resize)Resize(true);
            petPosition=ScenePosition;
            PointAt(new Point(-1,-1));SavePrefs();
        }
        public void OpenIsland() {
            face.ForgetEdge();
            if(face.Island)return;
            face.OpenSea();SyncAudio();Resize(true);petPosition=ScenePosition;
            PointAt(new Point(-1,-1));SavePrefs();Activate();
        }
        void LeaveIsland() {
            if(!face.Island || face.Travelling)return;
            StopBucket();desktopFromDeck=!face.InCabin;
            face.PrepareSwitch(desktopFromDeck);
            petPosition=ScenePosition;
            face.Mini=false;face.Details=false;
            face.CloseSea();SyncAudio();
            face.BeginSwitch();
            Resize(true);
            WakeFrames();
            PointAt(new Point(-1,-1));
            SavePrefs();
        }
        void Action(string item) {
            face.ForgetEdge();
            StopBucket();
            if(item.StartsWith("enable-")){ChangeMeter(item.Substring(7));return;}
            switch(item) {
                case "house":
                    if(face.Island || face.Travelling)return;
                    face.PrepareSwitch(desktopFromDeck);
                    if(desktopFromDeck)OpenIsland();
                    else OpenCabin();
                    face.BeginSwitch();
                    return;
                case "exit": Close(); return;
                case "details": face.Details=!face.Details;face.PanelDirty=true;SyncPanels();break;
                case "mini":
                    if(face.Island){face.Overlay="";LeaveIsland();}
                    face.Details=false;face.Mini=!face.Mini;Resize(true);break;
                case "pin": Topmost=face.Pinned=!face.Pinned;break;
                case "hide": Hide();return;
                case "refresh": Refresh();return;
                case "1": case "7": case "30": face.Days=int.Parse(item);face.PanelDirty=true;break;
                default:return;
            }
            PointAt(new Point(-1,-1)); face.Invalidate(); TrayInfo(); SavePrefs();
        }
        async void ChangeMeter(string id){
            if(face.MeterBusy!="" || face.Data==null || face.Data.Sources==null)return;
            var row=face.Data.Sources.FirstOrDefault(r=>r.Id==id);
            if(row==null || row.Id=="codex" || row.Protected)return;
            face.MeterBusy=id;face.MeterError="";face.PanelDirty=true;face.Invalidate();
            var instant=DateTime.Now;
            try{
                if(!await Task.Run(()=>reader.SetEnabled(id,!row.Enabled,instant)))face.MeterError=id;
                else row.Enabled=!row.Enabled;
            }catch(Exception){face.MeterError=id;}
            finally{face.MeterBusy="";face.PanelDirty=true;face.Invalidate();Refresh();}
        }
        async void Refresh() {
            if(pending || !IsVisible) return;
            pending=true;
            try {
                face.Update(await Task.Run(()=>reader.Read(DateTime.Now)));
                face.Failed=false;
                TrayInfo();
            } catch(Exception) {face.Failed=true;if(face.Details)face.PanelDirty=true;}
            finally {pending=false; face.Invalidate();}
        }
    }
}
