namespace Helper;

enum FieldState { Unavailable, Detected, Uncertain, Readable, Confirmed, Unsupported }
record FieldResult(FieldState State, int? Value, string Detail)
{
    public static FieldResult Inspect(Func<int> read)
    {
        try { return new(FieldState.Readable,read(),"Check against the game"); }
        catch(InvalidDataException e){return new(FieldState.Uncertain,null,e.Message);}
        catch(InvalidOperationException e){return new(FieldState.Unavailable,null,e.Message);}
    }
    public string Text => Value?.ToString("N0",System.Globalization.CultureInfo.InvariantCulture) ?? "Needs check";
}
record Detection(Board Board,string Panel,FieldResult Money,FieldResult Round,int Prices,bool CompleteRows)
{
    public string PriceNote => Prices==0 ? "Unavailable" :
        Prices+" visible · "+(CompleteRows ? "Confirm items" : "Incomplete rows");
    public static Detection Scan(Frame frame)
    {
        var board=Board.Find(frame);
        var panel=board.Panel();
        var money=FieldResult.Inspect(board.Money);
        var round=FieldResult.Inspect(()=>{
            int n=board.CurrentRound();
            Files.Check(n>0,"Round missing.");
            return n;
        });
        var rows=board.Shop();
        int n=rows.Sum(r=>(r.Left>0?1:0)+(r.Right>0?1:0));
        return new(board,panel,money,round,n,n>=10 && n==rows.Count*2);
    }
}
record DisplayProfile(int Width,int Height,uint Dpi,string Layout,string Library,string Source,DateTimeOffset Checked);
record InterfaceProfile(Zone Money,Zone Round,Zone Shop,string Panel,int PriceCount,bool CompleteRows,
    FieldState MoneyStatus,FieldState RoundStatus,FieldState ItemIdentity);
record ShopReference(Zone Artwork,Zone Price,string Source);
static class AutoProfile
{
    public const string Family="ShopRight-970-v1", Library="BTD6-095 / digits 1+4";
    public static GameWindow Choose(List<GameWindow> windows,GameWindow selected)
        => windows.Contains(selected) ? selected : windows.Count==1 ? windows[0] : null;
    public static Calibration Candidate(Calibration prior,ScreenReport report,bool offline,uint dpi=0)
    {
        Files.Check(Profiles.Validated(report) && report.Panel=="Closed","Use a full game window with the upgrade panel closed.");
        var b=report.Board;
        var f=b.Frame;
        var label=offline?"Offline PNG":"Window check";
        if(offline && prior.Display!=null && Compatible(prior.Display,f.W,f.H,0))dpi=prior.Display.Dpi;
        var display=new DisplayProfile(f.W,f.H,dpi,Family,Library,label,DateTimeOffset.UtcNow);
        var c=Profiles.Layout(prior.Display!=null && !Compatible(prior.Display,f.W,f.H,dpi) ? new() : prior,(double)f.W/f.H,b.Map);
        c.Corrections.Clear(); c.Origin=label; c.Display=display;
        int n=report.Prices.Sum(x=>(x.Left>0?1:0)+(x.Right>0?1:0));
        c.Interface=new(b.Cash(report.Panel),b.Round(report.Panel),b.Region(1556,223,235,698),
            report.Panel,n,n>=10 && n==2*report.Prices.Count,FieldState.Readable,FieldState.Readable,FieldState.Unavailable);
        return c;
    }
    public static bool Compatible(DisplayProfile d,int w,int h,uint dpi) => d!=null &&
        d.Width==w && d.Height==h && d.Layout==Family && d.Library==Library &&
        (dpi==0 || d.Dpi==0 || d.Dpi==dpi);
    public static string Key(Step step)=>step.Kind+" / "+step.Item;
    // A user links the visible tile to one item. Keep the artwork, never the observed price.
    public static ShopReference Slot(ScreenReport report,int row,bool right)
    {
        var b=report.Board;
        var r=report.Prices[row];
        int x=right?1734:1623;
        Files.Check((right?r.Right:r.Left)>0 && r.Y>=318 && r.Y<=900,"Use a fully visible shop row.");
        var art=b.Region(x-38,r.Y-93,76,73);
        var price=b.Region(x-40,r.Y-11,80,22);
        var patch=b.Frame.Patch(art);
        Files.Check(patch.Distinct().Count()>40 && b.PriceAt(price)>0,"Unclear shop item.");
        return new(art with { Pattern=patch },price,"User confirmed shop tile");
    }
    public static bool Shared(Calibration c,Step a,out ShopReference slot)
    {
        slot=null;
        return a.Place && c.TrackBoard && c.Display is {} d && Compatible(d,d.Width,d.Height,d.Dpi) &&
            !c.Areas.ContainsKey("Button / "+a.Id) && !c.Areas.ContainsKey("Price / "+a.Id) &&
            c.Shop.TryGetValue(Key(a),out slot);
    }
    public static Calibration Resolve(Calibration stored,Plan p)
    {
        var c=Copy(stored);
        foreach(var a in p.Actions)
            if(Shared(c,a,out var slot)){
                c.Areas["Button / "+a.Id]=slot.Artwork;
                c.Areas["Price / "+a.Id]=slot.Price;
            }
        return c;
    }
    public static void CheckWindow(Calibration c,GameWindow g)
    {
        if(c.Display is {} d)
            Files.Check(Compatible(d,d.Width,d.Height,g.Dpi),"Display changed. Repeat automatic setup.");
    }
    public static string PlacementKey(Calibration c,Plan plan)=>string.Join("|",plan.Actions.Where(a=>a.Place).Select(a=>c.Signature(plan,a)));
    public static void ManualLayout(Calibration c,Board b)
    {
        var f=b.Frame;
        Files.Check(b.Map==(c.Get("Play area") with { Pattern=null }),"Play area differs from the detected layout. Repeat setup.");
        if(c.Display!=null)return;
        c.Origin="Assisted";
        c.Display=new(f.W,f.H,0,Family,Library,c.Origin,DateTimeOffset.UtcNow);
        var panel=b.Panel();
        c.Interface=new(b.Cash(panel),b.Round(panel),b.Region(1556,223,235,698),panel,0,false,
            FieldState.Detected,FieldState.Detected,FieldState.Unavailable);
    }
    public static bool VisiblePrices(ScreenReport report,Calibration profile,Plan plan)
    {
        if(report==null || !report.Prices.Any(x=>x.Left>0 || x.Right>0))return false;
        var c=Resolve(profile,plan);
        foreach(var a in plan.Actions.Where(x=>x.Place)){
            if(!c.Areas.TryGetValue("Price / "+a.Id,out var price) ||
               !report.Board.Frame.Match(c,"Button / "+a.Id))return false;
            try { if(report.Board.PriceAt(price)<=0)return false; }
            catch(InvalidDataException){return false;}
        }
        return true;
    }
    public static void SaveConfirmed(string file,Calibration draft)
    {
        var confirmed=Copy(draft);
        if(confirmed.Interface is {} ui)
            confirmed.Interface=ui with {MoneyStatus=FieldState.Confirmed,RoundStatus=FieldState.Confirmed,
                ItemIdentity=confirmed.Shop.Count==0?FieldState.Unavailable:FieldState.Confirmed};
        Profiles.Save(file,confirmed);
    }
}





