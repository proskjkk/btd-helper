using System.Diagnostics;
using System.Windows.Automation;
namespace Helper;

partial class Shell
{
    public void WizardRoundTrip(Frame client,Action<bool,string> check,string folder)
    {
        var home=Files.Home;
        Files.Home=Path.Combine(folder,"isolated-"+Guid.NewGuid().ToString("N"));
        var timer=Stopwatch.StartNew();
        try
        {
            var scan=Detection.Scan(client);
            var r=scan.Board.Inspect();
            var profile=AutoProfile.Candidate(new(),r,true);
            var draft=new SetupDraft{Page=1,Offline=true,Image=client,Scan=scan,Profile=profile,Report=r};
            var path=FileFor("calibration.json");
            var old=new Calibration{Aspect=1.6};
            Profiles.Save(path,old);
            var baseline=File.ReadAllBytes(path);
            static IEnumerable<DependencyObject> Children(DependencyObject parent)
            {
                yield return parent;
                foreach(var item in LogicalTreeHelper.GetChildren(parent))
                    if(item is DependencyObject d)
                        foreach(var child in Children(d))yield return child;
            }
            void Drive(bool save)
            {
                var dialog=new Window{Width=700,Height=625,ShowActivated=false,ShowInTaskbar=false,Opacity=0,Left=-7000,Top=-7000};
                dialog.Content=SetupPage(draft,dialog);
                Exception error=null;
                bool sent=false;
                dialog.ContentRendered+=(_,_)=>{
                    if(sent)return;
                    sent=true;
                    try{
                        void Push(string label){
                            var controls=Children(dialog).OfType<Button>().ToArray();
                            var b=controls.SingleOrDefault(x=>AutomationProperties.GetName(x)==label) ??
                                throw new Exception("Missing "+label+" among "+string.Join(",",controls.Select(x=>AutomationProperties.GetName(x))));
                            Files.Check(b.IsEnabled,"Disabled "+label);
                            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }
                        if(!save){Push("Cancel");return;}
                        var confirm=Children(dialog).OfType<CheckBox>().Single();
                        confirm.IsChecked=true;
                        confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Push("Review readiness");
                        Push("Link visible shop items · optional");
                        var selectors=Children(dialog).OfType<ComboBox>().ToList();
                        Files.Check(selectors.Count>0,"Missing item picker");
                        selectors[0].SelectedItem="1R";
                        Files.Check(draft.Profile.Shop.Count==1,"Tile not linked");
                        Tests.Render((FrameworkElement)dialog.Content,662,572,"ShopLinks");
                        Push("Continue");
                        Push("Save profile");
                    }catch(Exception e){error=e;}
                    finally{if(dialog.IsVisible)dialog.Close();}
                };
                dialog.ShowDialog();
                if(error!=null)throw error;
            }
            Drive(false);
            check(File.ReadAllBytes(path).SequenceEqual(baseline),"Cancel WPF wizard preserves original profile");
            timer.Restart();
            draft.Scan=Detection.Scan(client);
            draft.Report=draft.Scan.Board.Inspect();
            draft.Profile=AutoProfile.Candidate(old,draft.Report,true);
            Drive(true);
            timer.Stop();
            File.WriteAllText(Path.Combine(folder,"setup-ms.txt"),timer.Elapsed.TotalMilliseconds.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            var reopened=new Shell(true);
            reopened.ReadLocalData();
            var loaded=reopened.cal;
            check(loaded.Version==3 && loaded.Display?.Width==1680 && loaded.Interface?.MoneyStatus==FieldState.Confirmed &&
                loaded.Display.Source=="Offline PNG" && reopened.checkedGame==null,"WPF save and reopen isolated profile without input clearance");
            check(Directory.GetFiles(Files.Home,"*.bak").Any(p=>File.ReadAllBytes(p).SequenceEqual(baseline)),"Migrate v2 to v3 with original backup");
            check(Profiles.Next(loaded,plan)!=null && !AutoProfile.VisiblePrices(r,loaded,plan),"Layout alone cannot authorize purchase");
            var reused=AutoProfile.Candidate(loaded,r,true);
            check(reused.Shop.Count==1 && reused.Display.Source=="Offline PNG","Compatible wizard refresh retains linked artwork");
            var prior=Copy(loaded);
            prior.Display=prior.Display with {Library="changed"};
            var resized=AutoProfile.Candidate(prior,r,true);
            check(resized.Shop.Count==0,"Incompatible library removes inherited artwork from candidate");
            var back=Profiles.Reset(path);
            check(!File.Exists(path) && Profiles.Read(back).Version==3,"Reset preserves readable v3 backup");
            check(AutoProfile.Compatible(loaded.Display,1680,1050,96),"Same geometry permits offline reuse");
            Tests.Reject(()=>loaded.Size(1344,840),"Same aspect resize invalidates coordinates");
            check(!AutoProfile.Compatible(loaded.Display with {Dpi=96},1680,1050,120),"Changed DPI invalidates live display profile");
            check(!AutoProfile.Compatible(loaded.Display with {Library="other"},1680,1050,96),"Changed digit library requires revalidation");
            var a=new Step{Item="Dart"};
            var other=new Plan{Map="Other",Actions=[a]};
            check(loaded.Shop.ContainsKey(AutoProfile.Key(a)),"Save and reload user-selected Dart tile");
            var resolved=AutoProfile.Resolve(loaded,other);
            check(resolved.Get("Button / "+a.Id).Pattern!=null && client.Read(resolved,"Price / "+a.Id)==170 &&
                AutoProfile.VisiblePrices(r,loaded,other) && !loaded.Areas.ContainsKey("Price / "+a.Id),"Share a confirmed shop tile across maps without copying references to disk");
            Tests.Reject(()=>resolved.CheckStep(other,a),"Shop tile cannot satisfy placement verification");
            a.Item="Other";
            check(!AutoProfile.Resolve(loaded,other).Areas.ContainsKey("Button / "+a.Id),"Different item cannot inherit the tile");
            var first=new GameWindow((IntPtr)1,"game",1);
            var second=new GameWindow((IntPtr)2,"game",2);
            check(AutoProfile.Choose([first],null)==first && AutoProfile.Choose([first,second],null)==null &&
                AutoProfile.Choose([],first)==null,"Only unique game windows auto-select");
            var invalid=Copy(loaded);
            invalid.Display=loaded.Display with { Width=0 };
            var previous=File.ReadAllBytes(back);
            Tests.Reject(()=>Profiles.Save(back,invalid),"Malformed display update rejected");
            check(previous.SequenceEqual(File.ReadAllBytes(back)),"Failed migration leaves existing bytes intact");
            reopened.category=1;
            reopened.Content=null;
            reopened.Navigate(4);
            Tests.Render(reopened.root,1014,751,"SavedSettings");
        }
        finally{Files.Home=home;}
    }
}
static class Variations
{
    public static void CheckFields(Frame f, Action<bool,string> check)
    {
        var b=Board.Find(f);
        Frame Blank(Zone z){
            var frame=new Frame(f.W,f.H,f.Pixels.ToArray());
            var rect=f.Rect(z);
            for(int y=rect.Y;y<rect.Y+rect.Height;y++)
                Array.Fill(frame.Pixels,(byte)80,4*(y*f.W+rect.X),4*rect.Width);
            return frame;
        }
        void Paste(Frame frame,InkBox glyph,int x){
            for(int y=glyph.Y;y<glyph.Y+glyph.H;y++)
                Buffer.BlockCopy(f.Pixels,4*(y*f.W+glyph.X),frame.Pixels,4*(y*f.W+x),4*glyph.W);
        }
        var cash=b.Cash("Closed");
        var digits=GlyphReader.Components(f,cash,1,27);
        foreach(int count in new[]{1,2,3}){
            var test=Blank(cash);
            Paste(test,digits[0],digits[0].X);
            for(int n=0;n<count;n++)Paste(test,digits[1],digits[1].X+n*23);
            check(Board.Find(test).Money()==int.Parse(new string('9',count)),"Synthetic short balance "+count+" digits");
        }
        var price=b.Region(1578,324,90,32);
        var shop=GlyphReader.Components(f,price,1,20);
        var shortPrice=Blank(price);
        for(int i=0;i<3;i++)Paste(shortPrice,shop[i],shop[i].X+9);
        check(Board.Find(shortPrice).PriceAt(price)==92,"Synthetic centered price 92 remains readable");
        var round=b.Round("Closed");
        var one=GlyphReader.Components(f,round,1,27).Single();
        foreach(int count in new[]{2,3}){
            var test=Blank(round);
            for(int i=0;i<count;i++)Paste(test,one,one.X-i*(one.W+4));
            check(Board.Find(test).CurrentRound()==int.Parse(new string('1',count)),"Synthetic round "+count+" digits");
        }
        var missingPrice=Blank(price);
        var missingScan=Detection.Scan(missingPrice);
        check(!missingScan.CompleteRows && missingScan.Board.Shop()[0].Left==null,"Missing price is not zero");
        Tests.Reject(()=>missingScan.Board.PriceAt(price),"Missing price cannot reach runtime");
        var gone=Detection.Scan(Blank(cash));
        check(gone.Money.Value==null && gone.Round.Value==1,"Missing money does not hide round capability");
        var truncated=Blank(b.Region(608,101,32,35));
        Tests.Reject(()=>Board.Find(truncated).Money(),"Missing suffix on colored background breaks thousands grouping");
        var merged=Blank(cash);
        Paste(merged,digits[0],digits[0].X);
        Paste(merged,digits[1],digits[1].X);
        Paste(merged,digits[1],digits[1].X+12);
        Tests.Reject(()=>Board.Find(merged).Money(),"Reject overlapping digits");
    }
}





