using Microsoft.Win32;
namespace Helper;

partial class Shell
{
    GameWindow checkedGame;
    bool pricesChecked;
    string checkedPlacements="";
    void RememberPrices(ScreenReport screen, bool offline)
    {
        pricesChecked=!offline && AutoProfile.VisiblePrices(screen,cal,plan);
        checkedPlacements=pricesChecked ? AutoProfile.PlacementKey(cal,plan) : "";
    }
    string lastReading="Not tested";
    int feature=-1;
    bool diagnostic;
    static StackPanel Disclosure(string label, FrameworkElement details)
    {
        details.Visibility=Visibility.Collapsed;
        var toggle=Btn(label,()=>{});
        toggle.HorizontalAlignment=HorizontalAlignment.Left;
        void Show(bool open)
        {
            details.Visibility=open ? Visibility.Visible : Visibility.Collapsed;
            toggle.Content=Row(Icon(open ? "\uE70D" : "\uE76C","Gold"),T(label).Space(8));
        }
        toggle.Click+=(_,_)=>Show(details.Visibility!=Visibility.Visible);
        Show(false);
        return Stack(toggle,details).Space(0,10);
    }
    ComboBox WindowList(GameWindow selected,Action<GameWindow> select,bool commit=false)
    {
        var windows=test ? new List<GameWindow>() : GameWindow.Find();
        selected=AutoProfile.Choose(windows,selected);
        if(commit && Idle())SelectWindow(selected);
        var titles=windows.Select(w=>w.Title+" · "+w.Pid).ToArray();
        var input=Pick(titles,null,248);
        input.SelectedIndex=windows.FindIndex(w=>w==selected);
        input.SelectionChanged+=(_,_)=>{if(input.SelectedIndex>=0)select(windows[input.SelectedIndex]);};
        input.IsEnabled=Idle();
        return input;
    }
    void SelectWindow(GameWindow nextWindow)
    {
        if(game!=nextWindow){ checkedGame=null; lastReading="Not tested"; pricesChecked=false; }
        game=nextWindow;
    }
    Need Missing(Calibration c,int target=-1)
    {
        if(c.Corrections.Count>0 && c.Digits.Count!=10)return new(c.Corrections.First(),"Finish the corrected number examples.");
        var area=Profiles.Next(c,new Plan());
        if(!c.Areas.ContainsKey("Play area"))return area;
        if(!c.TrackBoard && (c.Digits.Count!=10 || !c.Areas.ContainsKey("Money") || !c.Areas.ContainsKey("Round")))
            return new("Money","Check the screen or teach missing digits.");
        if(target==3 && recordMode=="Manual hotkey")return null;
        if(area!=null)return area;
        if(target<0 || target==3)
            return Profiles.Next(c,plan,target<0 && rounds==Progression[1],target<0 && rounds==Progression[1] && continueRounds);
        if(target==0)
        {
            if(assist.Bananas && !c.Areas.ContainsKey("Banana"))return new("Banana","Mark a visible banana.");
            if(assist.Crates && !c.Areas.ContainsKey("Crate"))return new("Crate","Mark a visible crate.");
            return null;
        }
        string id=target==1 ? AbilityKey : PowerKey;
        foreach(string part in target==1 ? new[]{"Button","Result"} : new[]{"Button","Result","Count"})
            if(!c.Areas.ContainsKey(part+" / "+id))return new(part+" / "+id,"Identify "+id+" · "+part.ToLowerInvariant()+".");
        if(target==2 && (!c.Shortcuts.ContainsKey("Button / "+id) || c.Digits.Count!=10 || o.Input==Methods[1]))
            return new("Button / "+id,"Power needs a dedicated key, digit examples and keyboard input.");
        return null;
    }
    string Blocked(int target=-1)
    {
        if(!live) return "";
        if((target<0 || target==3 && recordMode=="Automatic") && plan.Actions.Count==0)return "Add an action in Editor";
        if(game==null)return "Select a game window";
        if(!keysOk)return "Check keyboard shortcuts";
        if(!cal.Areas.ContainsKey("Play area"))return "Confirm the play area";
        if(cal.Display!=null && !game.Fits(cal))return "Window changed · Repeat setup";
        if(checkedGame!=game)return "Test screen reading";
        var missing=Missing(cal,target);
        if(missing!=null)return missing.Message;
        if(cal.TrackBoard && target<0 && plan.Actions.Any(x=>x.Place) &&
            (!pricesChecked || checkedPlacements!=AutoProfile.PlacementKey(cal,plan)))
            return "Check visible shop prices again before playback";
        if(cal.Corrections.Count!=0 && cal.Digits.Count!=10)return "Complete the missing digit examples";
        if(cal.TrackBoard && cal.Display==null)return "Update the profile with automatic setup";
        return "";
    }
    void GoSetup(int target)
    {
        feature=target;
        category=1; Navigate(4);
    }
    FrameworkElement Readiness(int target)
    {
        string why=Blocked(target);
        if(!live)return Hint("Ready for simulation · No game input");
        if(why=="")return Hint("Setup checked · Live results unverified");
        var row=GridOf([-1,0]);
        Hint(why).At(row);
        Btn("Continue setup",()=>GoSetup(target)).At(row,1);
        return row;
    }
    partial void GameOptions(StackPanel panel)
    {
        var choice=WindowList(game,w=>{SelectWindow(w);Navigate(4);},true);
        var start=Btn("Set up automatically",Wizard,"\uE713",true);
        var check=Btn("Test screen reading",()=>{if(game==null) InspectScreenshot(); else TestScreen();},"\uE722");
        start.IsEnabled=check.IsEnabled=Idle();
        panel.Children.Add(Field("Game window",Row(choice,Tool("\uE72C","Refresh game windows",()=>{
            if(Idle() && !GameWindow.Find().Contains(game)) SelectWindow(null);
            Navigate(4);
        }).Space(8)),188));
        panel.Children.Add(Row(start,check.Space(8)).Space(0,7));
        panel.Children.Add(Hint(!Idle() ? "Stop active sessions before setup." : game==null ?
            choice.Items.Count==0 ? "BTD6 not found. Find again or use a screenshot." : "Choose a game window." : "Read only · Switch to the game within three seconds."));
        var issue=Missing(cal,feature);
        var summary=Stack();
        void Add(string key,string value) => summary.Children.Add(Field(key,Hint(value).Space(),174).Space(0,2));
        Add("Connection",game==null ? "Offline" : choice.SelectedIndex<0 ? "Window unavailable" : "Window selected");
        bool incompatible=cal.Display!=null && game!=null && !game.Fits(cal);
        Add("Layout",incompatible ? "Window changed · Repeat setup" : cal.Areas.ContainsKey("Play area") ? "Saved · "+cal.Origin : "Not configured");
        string TextFor(FieldState? state)=>incompatible ? "Check again" : state==FieldState.Confirmed ? "Confirmed · "+cal.Origin : "Not confirmed";
        Add("Money",TextFor(cal.Interface?.MoneyStatus));
        Add("Round",TextFor(cal.Interface?.RoundStatus));
        Add("Shop prices",incompatible ? "Check again" : cal.Interface is {} info ? info.PriceCount+" read · "+(info.CompleteRows ? cal.Shop.Count+(cal.Shop.Count==1?" item linked":" items linked") : "Needs check") : "Not checked");
        Add("Window check",incompatible?"Check again":lastReading);
        Add(feature<0 ? "Strategy" : feature==3 ? "Recorder" : "Assist",issue?.Message ?? "References present · Verify in game");
        panel.Children.Add(Box(summary,10).Space(0,0,0,9));
    }
    FrameworkElement Advanced()
    {
        var buttons=Row(Btn("Read screenshot",InspectScreenshot),Btn("Load screenshot",()=>OpenCalibration(false)).Space(8),
            Btn("Capture in 3 s",()=>OpenCalibration(true)).Space(8));
        buttons.IsEnabled=Idle();
        return Disclosure("Advanced diagnostics",Stack(Hint("Manual region editor and digit training · Full game window only."),buttons,
            Btn("Export local profile",()=>Guard(()=>{
                var export=new SaveFileDialog{Filter="Local profile (*.json)|*.json",FileName="BTD6-profile.json"};
                if(export.ShowDialog(this)==true){Profiles.Validate(cal);Files.Write(export.FileName,cal);}
            })).Space(0,8),
            Btn("Reset profile",()=>Guard(()=>{
                if(!Idle() || !Yes("Reset local game setup? A backup will be kept. Strategies and preferences stay unchanged."))return;
                var path=FileFor("calibration.json");
                Profiles.Reset(path);
                cal=new(); checkedGame=null; lastReading="Not tested"; Navigate(4);
            })).Space(0,8)));
    }

    sealed class SetupDraft
    {
        public int Page;
        public GameWindow Window;
        public Detection Scan;
        public ScreenReport Report;
        public Frame Image;
        public Calibration Profile;
        public bool Offline,Confirmed,Busy;
        public string Message="";
        public bool CanSave => !Busy && Confirmed && Profiles.Validated(Report) && Report.Panel=="Closed" && Profile!=null;
    }
    void Wizard()
    {
        if(!Idle())return;
        var w=new Window{Title="Automatic setup",Owner=this,Width=700,Height=Math.Min(625,SystemParameters.WorkArea.Height),
            MinWidth=550,MinHeight=425,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("Base"),FontSize=14};
        w.SourceInitialized+=(_,_)=>Caption(w);
        var model=new SetupDraft{Window=game};
        w.Content=SetupPage(model,w);
        w.ShowDialog();
        Navigate(4);
    }
    Grid SetupPage(SetupDraft m,Window w)
    {
        void Refresh(){if(w?.IsVisible==true)w.Content=SetupPage(m,w);}
        var g=GridOf(null,[0,1,-1,1,0]).Space(18,14,18,14);
        g.Background=B("Base");
        System.Windows.Documents.TextElement.SetFontSize(g,14);
        string[] titles=["Connect","Check screen","Review readiness","Save"];
        var head=Row().Space(0,0,0,13).At(g);
        for(int i=0;i<4;i++) head.Children.Add(T((i+1)+"  "+titles[i],double.NaN,i==m.Page,i==m.Page?"Gold":"Muted").Space(0,0,22));
        Line().At(g,0,1);
        var body=Stack().Space(0,12,10,8);
        Scroll(body).At(g,0,2);
        void Add(FrameworkElement e)=>body.Children.Add(e);
        var footer=Row().Space(0,12,0,0).At(g,0,4);
        footer.HorizontalAlignment=HorizontalAlignment.Right;
        Line().At(g,0,3);
        var back=Btn("Back",()=>{m.Page--;Refresh();});
        back.IsEnabled=m.Page>0 && !m.Busy;
        footer.Children.Add(back);
        var cancel=Btn("Cancel",()=>w.Close()).Space(8);
        cancel.IsCancel=true;
        footer.Children.Add(cancel);
        void Next(string name,bool enabled,Action click)
        {
            var b=Btn(name,()=>Guard(click),"",true).Space(8);
            b.IsEnabled=enabled && !m.Busy;
            footer.Children.Add(b);
        }
        async void CheckImage(bool offline)
        {
            if(m.Busy || !Idle())return;
            var file=new OpenFileDialog{Filter="PNG screenshot|*.png"};
            if(offline && file.ShowDialog(w)!=true)return;
            m.Scan=null;m.Offline=offline;m.Busy=true;m.Confirmed=false;m.Profile=null;m.Image=null;m.Report=null;
            m.Message=offline ? "Reading PNG…" : "Switch to BTD6 within three seconds. No input is sent.";
            Refresh();
            try {
                var selectedWindow=m.Window;
                var generation=stopGeneration;
                if(!offline)await Task.Delay(3000);
                if(w?.IsVisible!=true || generation!=stopGeneration || !Idle())return;
                var path=file.FileName;
                await Task.Run(()=>{
                    var first=m.Image=offline ? FrameChecks.Load(path) : selectedWindow.Capture();
                    m.Scan=Detection.Scan(first);
                    var report=m.Scan.Board.Inspect();
                    if(!offline){
                        Thread.Sleep(90);
                        var second=selectedWindow.Capture();
                        m.Image=second;
                        m.Scan=Detection.Scan(second);
                        report=CompareScreens(first,second);
                    }
                    m.Report=report;
                });
                if(generation!=stopGeneration || !Idle()){m.Report=null;return;}
                if(m.Report.Panel!="Closed")m.Message="Close the upgrade panel, then capture again.";
                else if(Profiles.Validated(m.Report)){
                    m.Profile=AutoProfile.Candidate(cal,m.Report,offline,offline ? 0 : selectedWindow.Dpi);
                    m.Message="Confirm the values and play area against the image.";
                } else m.Message="Preview only. Use the full game client without title bar or desktop margins.";
            }
            catch(Exception e){m.Message="Check screen · "+e.Message;}
            finally {m.Page=1;m.Busy=false;Refresh();}
        }
        var need=Missing(m.Profile??cal,feature);
        if(m.Page==0)
        {
            Add(T("Connect to BTD6",double.NaN,true));
            Add(Hint("Use a fresh game with the shop visible. Close the upgrade panel for the first check."));
            var selector=WindowList(m.Window,x=>{m.Window=x;Refresh();});
            if(selector.SelectedIndex<0)m.Window=null;
            else if(!test)m.Window=AutoProfile.Choose(GameWindow.Find(),m.Window);
            if(m.Window==null)Add(Hint(selector.Items.Count==0?"BTD6 not found · Use a screenshot or refresh.":"Choose the matching game window."));
            Add(Field("Game window",Row(selector,Tool("\uE72C","Refresh game windows",Refresh).Space(8))));
            var offlineButton=Btn("Load offline screenshot",()=>CheckImage(true),"\uEB9F").Space(0,12);
            offlineButton.HorizontalAlignment=HorizontalAlignment.Left;
            Add(offlineButton);
            Add(Hint("Choose a PNG of the full game client. Offline checks cannot verify a live window."));
            if(need!=null && cal.Areas.Count!=0){
                Add(Line().Space(0,12,0,12)); Add(Hint("Next · "+need.Message));
                Add(Btn("Locate on another screenshot",()=>{w.Close();OpenCalibration(false,need.Key);}));
            }
            Next("Check screen",m.Window!=null,()=>CheckImage(false));
        }
        else if(m.Page==1)
        {
            Add(T(m.Offline?"Offline screenshot · No game input":"Window check · Read only",double.NaN,true));
            if(m.Image!=null){
                BitmapSource preview=m.Image.Bitmap();
                if(m.Report!=null){
                    var b=m.Report.Board;
                    preview=new CroppedBitmap(preview,m.Image.Rect(b.Map));
                }
                Add(Box(new Image{Source=preview,Height=174,Stretch=Stretch.Uniform}).Space(0,9,0,6));
            }
            if(m.Report is {} r){
                Add(Row(T("Money    $"+r.Cash.ToString("N0",System.Globalization.CultureInfo.InvariantCulture),200,true),
                    T("Round    "+r.Round,130,true),T("Play area    Detected")));
            }
            if(m.Profile!=null) Add(Check("The numbers and play area match",m.Confirmed,v=>{m.Confirmed=v;Refresh();}).Space(0,9));
            if(m.Scan is {} scan)
            {
                if(m.Report==null) Add(Hint("Money  "+scan.Money.Text+"      Round  "+scan.Round.Text));
                Add(Hint("Shop prices   "+scan.PriceNote+"      Panel   "+scan.Panel));
            }
            var repair=Row(Btn(m.Offline?"Choose another PNG":"Capture again",()=>CheckImage(m.Offline))).Space(0,7);
            if(m.Image!=null){
                string[] choices=["Play area","Money","Round"];
                var field=Pick(choices,m.Scan==null?"Play area":m.Scan.Money.Value==null?"Money":m.Scan.Round.Value==null?"Round":"Play area",124);
                repair.Children.Add(field.Space(10));
                repair.Children.Add(Btn("Correct field…",()=>{
                    w.Close(); Calibrate(m.Image,m.Scan?.Board,(string)field.SelectedItem,m.Profile);
                }).Space(6));
            }
            Add(repair);
            Next("Review readiness",m.CanSave,()=>{m.Page=2;Refresh();});
        }
        else if(m.Page==2)
        {
            Add(T(m.Offline?"Offline evidence only":"Screen check passed",double.NaN,true));
            Add(Field("Layout",T("Play area confirmed")));
            Add(Field("Money and round",T("Read successfully")));
            Add(Field("Shop prices",Hint(m.Scan?.PriceNote??"Verify items separately")));
            Add(Field("Strategy",Hint(Missing(m.Profile)?.Message??"Local references present")));
            if(feature<0 && m.Profile?.Display!=null)Add(ShopLinks(m.Report,m.Profile));
            if(feature>=0)Add(Field(feature==3?"Recorder":"Assist",Hint(need?.Message??"References present")));
            Add(Line().Space(0,12,0,12));
            Add(Hint("Save the layout. Open automatic setup again to locate any missing control on another screenshot."));
            Add(Hint("A screen check does not verify live automation. External automation may violate Ninja Kiwi’s rules."));
            Next("Continue",m.CanSave,()=>{m.Page=3;Refresh();});
        }
        else {
            Add(T("Save local screen profile",double.NaN,true));
            Add(Hint("Only the layout and recognition settings are saved. Your strategy and preferences stay unchanged."));
            Add(Hint("Changing layout clears incompatible visual references. The previous profile is backed up automatically."));
            Add(Hint(need==null?"Live results remain unverified.":"Additional setup needed · "+need.Message));
            Next("Save profile",m.CanSave,()=>{
                Files.Check(Idle() && m.CanSave,"Repeat the screen check.");
                if(!m.Offline){
                    Files.Check(GameWindow.Find().Contains(m.Window) && m.Window.Fits(m.Profile),"Window changed. Repeat setup.");
                }
                var path=FileFor("calibration.json");
                AutoProfile.SaveConfirmed(path,m.Profile);
                cal=Profiles.Read(path); SelectWindow(m.Window);
                RememberPrices(m.Report,m.Offline);
                checkedGame=m.Offline ? null : game;
                lastReading=m.Offline ? "Offline only · Test the window" : "Two captures agreed";
                w.DialogResult=true;
            });
        }
        if(m.Busy)body.IsEnabled=false;
        if(m.Message!="" && (m.Busy || m.Page==1)) Add(Hint(m.Message));
        return g;
    }
}





