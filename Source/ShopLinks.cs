namespace Helper;

partial class Shell
{
    FrameworkElement ShopLinks(ScreenReport report, Calibration profile)
    {
        var steps=plan.Actions.Where(x=>x.Place).DistinctBy(AutoProfile.Key).ToList();
        if(steps.Count==0)return Hint("No shop items needed.");
        var items=Stack(Hint("L = left, R = right. Link only items you recognize. Verify each placement separately."));
        var choices=new Dictionary<string,ShopReference>();
        var strip=Row();
        var source=report.Board.Frame.Bitmap();
        var b=report.Board;
        for(int row=0;row<report.Prices.Count;row++)
            foreach(bool right in new[]{false,true}){
                ShopReference slot;
                try {slot=AutoProfile.Slot(report,row,right);}
                catch(InvalidDataException){continue;}
                string key=(row+1)+(right?"R":"L");
                choices[key]=slot;
                var thumb=new CroppedBitmap(source,b.Frame.Rect(slot.Artwork));
                strip.Children.Add(Stack(new Image{Source=thumb,Width=38,Height=37},T(key)).Space(0,6,6));
            }
        if(choices.Count==0)return Hint("No complete shop tiles. Capture again with prices visible.");
        items.Children.Add(new ScrollViewer{Content=strip,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});
        foreach(var a in steps)
        {
            var key=AutoProfile.Key(a);
            var prior=profile.Shop.GetValueOrDefault(key);
            var labels=choices.Keys.Prepend("Unlinked").ToList();
            if(prior!=null)labels.Insert(0,"Keep saved tile");
            var picker=Pick(labels,labels[0],155);
            var note=Hint("");
            picker.SelectionChanged+=(_,_)=>{
                var label=picker.SelectedItem as string;
                var value=label=="Keep saved tile"?prior:choices.GetValueOrDefault(label??"");
                if(value!=null && profile.Shop.Any(pair=>pair.Key!=key && pair.Value.Artwork.Center==value.Artwork.Center)){
                    profile.Shop.Remove(key);
                    picker.SelectedItem="Unlinked";
                    note.Text="Tile already linked";
                    return;
                }
                if(value==null)profile.Shop.Remove(key);else profile.Shop[key]=value;
                note.Text=value==null?"": "Check target separately";
            };
            items.Children.Add(Field(a.Item,Row(picker,note.Space(8))));
        }
        return Disclosure("Link visible shop items · optional",items);
    }
}




