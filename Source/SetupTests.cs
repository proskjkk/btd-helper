namespace Helper;
static partial class Tests
{
    static void ProfileTests()
    {
        var file=Path.Combine(folder,"profile-test.json");
        File.WriteAllText(file,"{\"Aspect\":1.6,\"Areas\":{\"Play area\":{\"X\":0,\"Y\":0,\"W\":1,\"H\":1}}}");
        var old=File.ReadAllText(file);
        var p=Profiles.Read(file);
        Assert(p.Version==0 && File.ReadAllText(file)==old,"Open legacy profile without changing disk");
        var backup=Profiles.Save(file,p);
        Assert(Profiles.Read(file).Version==2 && File.ReadAllText(backup)==old,"Versioned save backs up exact legacy data");
        p.Areas["Bad"]=new(-1,0,1,1);
        Reject(()=>Profiles.Save(file,p),"Reject invalid bounds before writing");
        Assert(!Profiles.Read(file).Areas.ContainsKey("Bad"),"Failed save leaves prior profile");
        p.Areas.Remove("Bad");
        p.Shortcuts["Button / Test"]="Ctrl+Tab";
        Reject(()=>Profiles.Save(file,p),"Reject shortcut scripts");
        p.Shortcuts.Clear();
        var plan=Plan.Sample();
        Assert(Profiles.Next(p,plan)!=null,"Missing state does not imply readiness");
        p.Areas["Playing"]=new(0,0,.1,.1,new byte[1728]);
        Assert(Profiles.Next(p,new Plan())==null,"Disabled Assist needs no evidence");
        var step=plan.Actions[0];
        p.Bindings[step.Id]=p.Signature(plan,step);
        plan.Map="Logs";
        Reject(()=>p.CheckStep(plan,step),"Map change invalidates target");
        var clean=Profiles.Layout(p,1.6,new(0,0,.7,.8));
        Assert(clean.Bindings.Count==0 && !clean.Areas.ContainsKey("Playing"),"Changed play area clears dependent evidence");
        var w=new Shell(true);
        w.SetupChecks();
        Assert(!Profiles.Validated(null),"Empty screen check cannot confirm setup");
    }
}
partial class Shell
{
    public void SetupChecks()
    {
        category=1;
        Navigate(4);
        Tests.Assert(Blocked()=="" && Idle(),"Simulation independent of game setup");
        var home=Files.Home;
        try {
            Files.Home=Path.Combine(Tests.folder,"data-"+Guid.NewGuid().ToString("N"));
            Files.Write(FileFor("settings.json"),new Prefs{Settings=new Options{Speed=777}});
            Files.Write(FileFor("calibration.json"),new {Version=888});
            Files.Write(FileFor(Saved),new List<Plan>{new Plan{Name="Keep me"}});
            ReadLocalData();
            Tests.Assert(o.Speed==777 && plan.Name=="Keep me" && cal.Areas.Count==0,"Invalid setup cannot reset preferences or hide strategies");
            File.WriteAllText(FileFor(Saved),"{");
            ReadLocalData();
            bool rejected=false;
            try { SavePlans(new()); } catch(InvalidDataException){rejected=true;}
            Tests.Assert(rejected && File.ReadAllText(FileFor(Saved))=="{","Corrupt strategy library cannot be overwritten");
        } finally { Files.Home=home; }
        plan=Plan.Sample();
        ChangeSource(sources[1]);
        Tests.Assert(Blocked()!="" && !((Button)Transport().Children[0]).IsEnabled,"No live start without setup");
        Navigate(2);
        Tests.Render(root,1014,751,"PlayerSetup");
        Navigate(3);
        Tests.Render(root,1014,751,"AssistSetup");
        ChangeSource(sources[0]);
        o.Theme="Light";ApplyTheme();Navigate(4);
        Tests.Render(root,1014,751,"GameLight");
        o.Theme="System";ApplyTheme();Navigate(4);
        Tests.Render(root,1014,751,"GameSystem");
        o.Theme="Graphite";ApplyTheme();
    }
    public void RenderWizard(ScreenReport r)
    {
        var d=new SetupDraft{Offline=true,Image=r.Board.Frame,Report=r,Scan=Detection.Scan(r.Board.Frame),Profile=AutoProfile.Candidate(new(),r,true)};
        Tests.Assert(!d.CanSave,"Confirmation required before saving setup");
        d.Confirmed=true;
        Tests.Assert(d.CanSave,"Confirmed offline layout can be saved without live permission");
        for(int i=0;i<4;i++){
            d.Page=i;
            Tests.Render(new Border{Background=B("Base"),Child=SetupPage(d,null)},634,545,"Setup"+(i+1));
        }
        o.Theme="Light";ApplyTheme();
        d.Page=2;
        Tests.Render(new Border{Background=B("Base"),Child=SetupPage(d,null)},522,410,"SetupLight");
        o.Theme="Graphite";ApplyTheme();
    }
}


