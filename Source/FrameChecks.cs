namespace Helper;

static class FrameChecks
{
    public static Frame Load(string path)
    {
        Files.Check(new FileInfo(path).Length <= 32 * 1024 * 1024, "PNG exceeds 32 MB.");
        return Frame.From(Files.Image(Convert.ToBase64String(File.ReadAllBytes(path))));
    }
    public static int Run(string folder, string log)
    {
        int failures = 0;
        File.WriteAllText(log, "BTD6 Helper 0.9.5 · offline screenshot verification\nSamples 1 and 4 supplied digit examples. Samples 2 and 3 were excluded from the digit library.\n");
        void Line(string s) => File.AppendAllText(log, s + "\n");
        void Check(bool ok, string description)
        {
            if (!ok)
                failures++;
            Line((ok ? "PASS " : "FAIL ") + description);
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var window = new Shell(true);
        Tests.folder = folder;
        Tests.file = log;
        int[] money = [9999999, 9999778, 9999727, 9621488];
        string[] orientation = ["Closed", "Right", "Left", "Closed"];
        int[] shop = [920, 170, 220, 320, 220, 340, 190, 255, 300, 275];
        int[] scrolled = [2125, 340, 470, 340, 255, 175, 945, 850, 1000, 300, 210, 720];
        for (int i = 0; i < 4; i++)
        {
            try
            {
                var f = Load(Path.Combine(folder, $"{i + 1}.png"));
                var board = Board.Find(f);
                var r = board.Inspect();
                Line($"\nScreenshot {i + 1}  ({f.W} × {f.H})\n" + r);
                if (i == 1 || i == 3)
                    Tests.Render(window.ReportView(r, null), 735, 645, "Readout" + (i + 1));
                Check(board.Left == 120 && board.Top == 78 && board.Width == 1680, "Locate board within desktop");
                Check(r.Panel == orientation[i], "Panel side");
                Check(r.Cash == money[i], "Cash including thousands separators");
                Check(r.Round == 1, "Round");
                var amounts = r.Prices.SelectMany(x => new[] { x.Left ?? -1, x.Right ?? -1 }).ToArray();
                Check(amounts.SequenceEqual(i == 3 ? scrolled : shop), "Shop prices in row order");
                if (i is 1 or 2)
                {
                    Check(r.Details.Select(p => p.Amount ?? -1).SequenceEqual(new[] { 120, 85, 75, 119 }), "Three upgrade prices and separate sell value");
                }
                else
                    Check(r.Details.Count == 0, "No upgrade prices when panel closed");
                // Rebase pixels to the visible client area to test the runtime reader.
                byte[] pixels = new byte[1680 * 1040 * 4];
                for (int y = 0; y < 1040; y++)
                    Buffer.BlockCopy(f.Pixels, ((38 + y) * f.W + 120) * 4, pixels, y * 1680 * 4, 1680 * 4);
                var client = new Frame(1680, 1040, pixels);
                var cal = new Calibration { TrackBoard = true, Aspect = 1680d / 1040 };
                var rebased = Board.Find(client);
                if(i==0){
                    var whole=new Frame(1680,1050,new byte[1680*1050*4]);
                    Buffer.BlockCopy(pixels,0,whole.Pixels,0,pixels.Length);
                    var read=Board.Find(whole).Inspect();
                    Check(!Profiles.Validated(r),"Desktop margins prevent profile save");
                    Check(Profiles.Validated(read),"Full client geometry accepted with synthetic bottom padding");
                    window.RenderWizard(read);
                    File.WriteAllBytes(Path.Combine(folder,"Synthetic-client.png"),Convert.FromBase64String(Files.Png(whole.Bitmap())));
                    window.WizardRoundTrip(whole,Check,folder);
                    Variations.CheckFields(whole,Check);
                    var logQA=Path.Combine(folder,"probe.txt");
                    File.WriteAllText(logQA,"");
                    void Probe(string name,Frame sample){
                        var t=System.Diagnostics.Stopwatch.StartNew();
                        string result;
                        try{
                            var u=Board.Find(sample).Inspect();
                            result=$"cash={u.Cash} round={u.Round} price={u.Prices.FirstOrDefault().Left} geometry={Profiles.Validated(u)}";
                        }catch(Exception ex){result="rejected "+ex.Message;}
                        File.AppendAllText(logQA,$"{name} {result} {t.Elapsed.TotalMilliseconds:F2} ms\n");
                    }
                    for(int k=0;k<31;k++) Probe("control",whole);
                    foreach(var (name,x,y,w,h) in new[]{("cash-hidden",310,53,211,57),("cash-last",490,59,28,42),("cash-first",330,59,24,42),("round-hidden",1325,71,30,41),("shop-digit",1518,286,20,31),("shop-hidden",1435,0,245,1050),("blank",0,0,1680,1050)}){
                        var copy=new Frame(1680,1050,whole.Pixels.ToArray());
                        for(int row=y;row<y+h;row++)Array.Clear(copy.Pixels,4*(row*1680+x),4*w);
                        Probe(name,copy);
                        if(name=="shop-digit"){
                            var partial=Detection.Scan(copy);
                            Check(partial.Money.Value==9999999 && partial.Round.Value==1 && !partial.CompleteRows &&
                                partial.Board.Shop()[0].Left==null,"Unreadable price remains unavailable even with a recognized layout");
                        }
                        if(name=="shop-hidden"||name=="blank")
                            Tests.Reject(()=>Board.Find(copy),"Reject "+name);
                        else {
                            var left=new Frame(copy.W,copy.H,copy.Pixels.ToArray());
                            var right=new Frame(copy.W,copy.H,copy.Pixels.ToArray());
                            var conf=new Calibration{TrackBoard=true,Aspect=1.6};
                            conf.Areas["Price / example"]=Board.Find(whole).Region(1603,328,48,20);
                            string field=name.StartsWith("cash")?"Money":name.StartsWith("round")?"Round":"Price / example";
                            var evidence=Evidence.For(left,right).Observe(()=>left.Read(conf,field),()=>right.Read(conf,field),field,true);
                            Check(evidence.Status!=ReadStatus.Valid && evidence.Value==null,name+" persistent obstruction must not validate");
                            bool rejected=false;
                            try { evidence.Require(); } catch(InvalidDataException){rejected=true;}
                            Check(rejected,name+" evidence blocks transaction");
                            File.AppendAllText(logQA,$"{name} two frames {evidence.Status} value={evidence.Value} reason={evidence.Reason}\n");
                        }
                    }
                    foreach(int width in new[]{840,1260,1344,1680,2016}){
                        int height=width*1050/1680;
                        var scaled=new Frame(width,height,new byte[width*height*4]);
                        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                            Buffer.BlockCopy(whole.Pixels,4*((y*1050/height)*1680+x*1680/width),scaled.Pixels,4*(y*width+x),4);
                        Probe($"scale-{width}",scaled);
                        if(width==840)Tests.Reject(()=>Board.Find(scaled),"Unsupported small layout");
                        else {
                            var scan=Detection.Scan(scaled);
                            Check(scan.Money.Value==9999999 && scan.Round.Value==1,"Scaled HUD "+width);
                            var price=scan.Board.Shop().FirstOrDefault().Left;
                            Check(price==null || price==920,"Scaled first price accurate or rejected "+width);
                        }
                    }
                }
                Check(client.Read(cal, "Money") == money[i] && client.Read(cal, "Round") == 1, "Tracked client-area money and round");
                cal.Areas["Price / example"] = rebased.Region(1603, i == 3 ? 623 : 328, 48, 20);
                Check(client.Read(cal, "Price / example") == (i == 3 ? 945 : 920), "Read a shop price from its calibrated region");
                if (i is 1 or 2)
                {
                    var wide = (byte[])pixels.Clone();
                    var box = client.Rect(rebased.Sell(orientation[i]));
                    for (int y = box.Y; y < box.Y + box.Height; y++)
                    {
                        int offset = (y * client.W + box.X) * 4;
                        Buffer.BlockCopy(pixels, offset, wide, offset + 20 * 4, 65 * 4);
                        Array.Clear(wide, offset, 20 * 4);
                    }
                    Check(Board.Find(new Frame(client.W, client.H, wide)).Inspect().Details.Last().Amount == 119, "Read sell digits beyond initial 65 pixels on " + orientation[i]);
                    for (int path = 0; path < 3; path++)
                    {
                        cal.Areas["Price / example"] = rebased.Upgrade(orientation[i], path);
                        Check(client.Read(cal, "Price / example") == new[] { 120, 85, 75 }[path], "Tracked upgrade price " + (path + 1));
                    }
                    cal.Areas["Price / example"] = rebased.Upgrade(i == 1 ? "Left" : "Right", 0);
                    try
                    {
                        client.Read(cal, "Price / example");
                        Check(false, "Reject wrong panel side");
                    }
                    catch (InvalidDataException) { Check(true, "Reject wrong panel side"); }
                }
                if (i == 0)
                {
                    var snowy = (byte[])pixels.Clone();
                    for (int y = 58; y < 79; y++)
                        Array.Fill(snowy, (byte)255, (y * 1680 + 355) * 4, 9 * 4);
                    var snowFrame = new Frame(1680, 1040, snowy);
                    var detected = GlyphReader.Components(snowFrame, rebased.Cash("Closed"), 1, 27);
                    Check(detected.Count == 9 && snowFrame.Read(cal, "Money") == money[0], "Ignore snow entering the cash separator from above");
                    for (int y = 58; y < 63; y++)
                        Array.Clear(snowy, (y * 1680 + 355) * 4, 9 * 4);
                    try
                    {
                        new Frame(1680, 1040, snowy).Read(cal, "Money");
                        Check(false, "Reject isolated unknown mark between digits");
                    }
                    catch (InvalidDataException) { Check(true, "Reject isolated unknown mark between digits"); }
                    var mapData = Files.Png(new CroppedBitmap(f.Bitmap(), f.Rect(board.Map)));
                    var playfield = Files.Image(mapData);
                    Check(playfield.PixelWidth == 1434 && playfield.PixelHeight == 970, "Map extraction excludes desktop and sidebar");
                    var invalid = new Frame(client.W, client.H, new byte[pixels.Length]);
                    try
                    {
                        invalid.Read(cal, "Money");
                        Check(false, "Reject missing game frame");
                    }
                    catch (InvalidDataException) { Check(true, "Reject missing game frame"); }
                    var obstructed = (byte[])pixels.Clone();
                    for (int y = 102; y <= 132; y++)
                        Array.Clear(obstructed, ((y - 38) * 1680 + 433 - 120) * 4, 18 * 4);
                    try
                    {
                        new Frame(1680, 1040, obstructed).Read(cal, "Money");
                        Check(false, "Reject missing currency symbol");
                    }
                    catch (InvalidDataException) { Check(true, "Reject missing currency symbol"); }
                }
            }
            catch (Exception ex) { failures++; Line("FAIL " + (i + 1) + " " + ex); }
        }
        Line(failures == 0 ? "ALL PASSED" : $"{failures} failures");
        return failures == 0 ? 0 : 1;
    }
}








