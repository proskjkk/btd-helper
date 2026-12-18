namespace Helper;

record Need(string Key,string Message);
static class Profiles
{
    public static Calibration Read(string path)
    {
        var c=Files.Read<Calibration>(path);
        Validate(c);
        return c;
    }
    public static void Validate(Calibration c)
    {
        Files.Check(c.Version is 0 or 2 or 3 && c.Aspect>0 && double.IsFinite(c.Aspect) &&
            c.Areas!=null && c.Digits!=null && c.Shortcuts!=null && c.Bindings!=null,"Unsupported setup profile.");
        Files.Check(c.Corrections!=null && c.Corrections.All(k=>(k is "Money" or "Round") && c.Areas!=null && c.Areas.ContainsKey(k)) && c.Shop!=null && (c.Display==null)==(c.Interface==null),"Incomplete interface profile.");
        if(c.Display is {} d){
            Files.Check(d.Width>=900 && d.Height>=500 && Math.Abs(c.Aspect-(double)d.Width/d.Height)<.00001 &&
                c.Areas.ContainsKey("Play area") && c.Interface.PriceCount>=0,"Invalid display profile.");
            foreach(var z in new[]{c.Interface.Money,c.Interface.Round,c.Interface.Shop})
                Files.Check(Inside(z),"Invalid interface bounds.");
        }
        static bool Inside(Zone z)=>z!=null && z.X>=0 && z.Y>=0 && z.W>0 && z.H>0 &&
            z.X+z.W<=1.000001 && z.Y+z.H<=1.000001;
        foreach(var slot in c.Shop.Values)
            Files.Check(c.Display!=null && slot!=null && Inside(slot.Artwork) && Inside(slot.Price) &&
                slot.Artwork.Pattern?.Length==1728 && slot.Artwork.X>=.85 &&
                Math.Abs(slot.Artwork.Center.X-slot.Price.Center.X)<.003 &&
                slot.Price.Y>slot.Artwork.Y+slot.Artwork.H,"Invalid shop reference.");
        foreach(var (name,z) in c.Areas)
        {
            Files.Check(z!=null && z.X>=0 && z.Y>=0 && z.W>0 && z.H>0 &&
                z.X+z.W<=1.000001 && z.Y+z.H<=1.000001,"Game setup has a region outside the window.");
            Files.Check(z.Pattern==null || z.Pattern.Length==1728,"Invalid visual reference.");
        }
        foreach(var (key,shortcut) in c.Shortcuts)
            Files.Check(key.StartsWith("Button / ") && c.Areas.ContainsKey(key) && shortcut?.Length==1 &&
                char.IsAsciiLetterOrDigit(shortcut[0]),"Only single game keys are supported.");
        foreach(var (digit,list) in c.Digits)
            Files.Check(digit.Length==1 && char.IsAsciiDigit(digit[0]) && list is {Count:>0} &&
                list.All(x=>x?.Length==217),"Invalid digit examples.");
    }
    public static string Reset(string path)
    {
        if(!File.Exists(path))return null;
        string backup=path+"."+Guid.NewGuid().ToString("N")+".bak";
        File.Move(path,backup);
        return backup;
    }
    public static string Save(string file,Calibration profile)
    {
        Validate(profile);
        var saved=Copy(profile);
        saved.Version=profile.Display==null ? 2 : 3;
        string backup=null;
        if(File.Exists(file))
        {
            backup=file+"."+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".bak";
            File.Copy(file,backup);
        }
        Files.Write(file,saved);
        profile.Version=saved.Version;
        return backup;
    }
    public static Calibration Layout(Calibration old,double aspect,Zone play)
    {
        var c=old.Aspect==aspect && old.Areas.TryGetValue("Play area",out var previous) &&
            (previous with {Pattern=null})==(play with {Pattern=null}) ? Copy(old) : new Calibration();
        c.Aspect=aspect; c.TrackBoard=true; c.Areas["Play area"]=play;
        return c;
    }
    public static bool Validated(ScreenReport r) => r!=null && r.Round>0 && r.Cash>=0 &&
        r.Board.Left<=1 && Math.Abs(r.Board.Width-r.Board.Frame.W)<=2 &&
        r.Board.Top>=0 && Math.Abs(r.Board.Frame.H-2*r.Board.Top-970*r.Board.Scale)<=4;
    public static Need Next(Calibration c, Plan plan, bool rounds=false,bool continueAfter=false)
    {
        if(!c.Areas.ContainsKey("Play area")) return new("Play area","Confirm the play area.");
        if(!c.Areas.ContainsKey("Playing") && !c.Areas.ContainsKey("Between rounds"))
            return new("Playing","Identify a control visible during play.");
        if(rounds)
            foreach(var k in new[]{"Playing","Between rounds","Round button"})
                if(!c.Areas.ContainsKey(k)) return new(k,"Identify the "+k.ToLowerInvariant()+" control.");
        if(continueAfter)
            foreach(var k in new[]{"Victory","Defeat"})
                if(!c.Areas.ContainsKey(k)) return new(k,"Identify the "+k.ToLowerInvariant()+" screen.");
        foreach(var a in plan.Actions)
        {
            string item=a.Target+" · "+a.Label;
            bool bound=c.Bindings.GetValueOrDefault(a.Id)==c.Signature(plan,a);
            foreach(var part in new[]{"Button","Selected","Price","Result"})
            {
                if(part=="Price" && !a.Buy || part=="Selected" && !a.Place && !Live.NeedsSelection(a)) continue;
                string key=part+" / "+a.Id;
                if((part=="Button" || part=="Price") && AutoProfile.Shared(c,a,out _))continue;
                if(!bound || !c.Areas.ContainsKey(key))
                    return new(key,item+" — "+(part switch {
                        "Button"=>"locate the control.", "Selected"=>"confirm the selected target.",
                        "Price"=>"locate the displayed price.", _=>"mark the expected result."}));
            }
        }
        return null;
    }
}




