using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using System.Reflection;

namespace FaultLinesChecks;

// Authoring only. Capture the game's own menus and render recipe illustrations
// with the item registry in a disposable, English-language game.
internal static class JournalCapture
{
    public static void Render(string folder, Assembly mod)
    {
        const string prefix = "NsTut.FaultLines_";
        const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Instance;
        var device = Game1.graphics.GraphicsDevice;
        var previous = device.GetRenderTargets();
        var batch = Game1.spriteBatch;
        var sheets = new Dictionary<string,Texture2D>();
        Texture2D Sheet(string name)
        {
            if (!sheets.TryGetValue(name, out var texture))
            {
                using var file = File.OpenRead(Path.Combine(folder,"..","FaultLines","assets",name+".png"));
                sheets[name] = texture = Texture2D.FromStream(device,file);
            }
            return texture;
        }
        void Save(Texture2D target, string name)
        {
            using var stream = File.Create(Path.Combine(folder,name+".png"));
            target.SaveAsPng(stream,target.Width,target.Height);
        }
        void Begin(RenderTarget2D target)
        {
            device.SetRenderTarget(target);
            device.Clear(Color.Transparent);
            batch.Begin(samplerState:SamplerState.PointClamp);
        }
        void Box(int x,int y,int w,int h,Color color) =>
            batch.Draw(Game1.staminaRect,new Rectangle(x,y,w,h),color);
        void Tile(string name, int col, int row, int x, int y, int size, int pixels=16) =>
            batch.Draw(Sheet(name),new Rectangle(x,y,size,size),new Rectangle(col*pixels,row*pixels,pixels,pixels),Color.White);
        using var page = new RenderTarget2D(device,480,216);
        void Paper()
        {
            Begin(page);
            Box(0,0,480,216,new Color(59,33,43));
            for (int j=0;j<6;j++)
            {
                int y=j*36;
                Box(0,y,480,33,new Color(113+6*(j%3),63+4*(j%3),51));
                Box(0,y,480,3,new Color(164,96,60));
                for (int i=0;i<11;i++)
                    Box((j*31+i*57)%480,y+6+3*((i*3+j)%8),9+3*((j+i)%8),3,Color.Black*.09f);
            }
            foreach(int x in new[]{8,464})
                foreach(int y in new[]{9,199})
                {
                    Box(x,y,8,8,new Color(68,37,37));
                    Box(x,y,6,5,new Color(243,175,85));
                }
        }
        void Card(int x)
        {
            var shadow = new Color(72,35,38);
            Box(x-64,44,128,140,shadow);
            Box(x-68,48,136,128,shadow);
            Box(x-60,48,120,128,new Color(255,192,92));
            Box(x-64,52,128,120,new Color(229,147,71));
            Box(x-58,56,116,110,new Color(163,86,46));
            Box(x-55,59,110,104,new Color(255,216,148));
            Box(x-55,59,110,6,new Color(255,236,179));
            Box(x-55,153,110,10,new Color(244,187,114));
        }
        bool showCut=false;
        void Draw(string key,int x)
        {
            if(key is "+" or ">")
            {
                Box(x-14,92,28,36,new Color(89,46,39));
                for(int d=4;d>=0;d-=4)
                {
                    var ink=d>0?new Color(58,27,36):new Color(255,219,125);
                    if(key=="+"){ Box(x-12,105+d,24,8,ink);Box(x-4,97+d,8,24,ink); }
                    else for(int i=-3;i<=3;i++) Box(x+2-4*Math.Abs(i),106+4*i+d,9,4,ink);
                }
                return;
            }
            Card(x);
            if (key.StartsWith("@"))
            {
                var npc=Game1.getCharacterFromName(key[1..]);
                batch.Draw(npc.Portrait,new Rectangle(x-52,59,104,104),new Rectangle(0,0,64,64),Color.White);
                return;
            }
            if (key.StartsWith("#"))
            {
                var args=key[1..].Split(',');
                Tile(args[0],int.Parse(args[1]),int.Parse(args[2]),x-48,61,96,int.Parse(args[3]));
                return;
            }
            var parts=key.Split(':');
            string id=parts[0];
            if(id.StartsWith("!")) id="(BC)"+prefix+id[1..];
            else if(char.IsLetter(id[0])) id="(O)"+prefix+id;
            else if(char.IsDigit(id[0])) id="(O)"+id;
            var data=ItemRegistry.GetDataOrErrorItem(id);
            if(data.IsErrorItem) throw new Exception("Bad journal item "+id);
            var src=data.GetSourceRect();
            int h=src.Height>16?128:96;
            int w=h*src.Width/src.Height;
            batch.Draw(data.GetTexture(), new Rectangle(x-w/2,109-h/2,w,h),src,Color.White);
            if(key=="TopazCuff" && showCut) Tile("workshop",2,10,x-52,121,40,8);
            if(parts.Length>1)
            {
                int num=int.Parse(parts[1]);
                if(num<0) batch.Draw(Sheet("wheel-face"),new Rectangle(x-56,124,44,44),
                    new Rectangle((-num==4?2:-num-1)*12,104,11,11),Color.White);
                else Utility.drawTinyDigits(num,batch,new Vector2(x+42-Utility.getWidthOfTinyDigitString(num,4),136),4,1,Color.White);
            }
        }
        void Frame(string name,string items)
        {
            Paper();
            showCut=name=="feed-2";
            var tokens=items.Split(' ');
            foreach(bool signs in new[]{false,true})
            {
                int at=0;
                foreach(var token in tokens)
                {
                    bool sign=token is "+" or ">";
                    if(sign==signs) Draw(token,sign?at*152+12:88+at*152);
                    if(!sign) at++;
                }
            }
            batch.End();device.SetRenderTarget(null);Save(page,name);
        }
        void Strip(string key,string a,string b,string c)
        {
            Frame(key+"-0",a);Frame(key+"-1",b);Frame(key+"-2",c);
        }
        try
        {
            using(var icons = new RenderTarget2D(device,24*16,16))
            {
                Begin(icons);
                int pos=0;
                void Icon(string sheet,int col=0,int row=0,int pixels=16) => Tile(sheet,col,row,pos++*16,0,16,pixels);
                void Badge(params string[] rows)
                {
                    var colors = new[]{new Color(50,25,49), new Color(127,58,56), new Color(227,133,54),
                        new Color(255,219,99),new Color(255,255,212),new Color(82,73,124),new Color(145,161,196),
                        new Color(212,241,247),new Color(229,54,62)};
                    for(int y=0;y<rows.Length;y++)
                        for(int x=0;x<rows[y].Length;x++)
                            if(rows[y][x]!='.') Box(pos*16+x,y,1,1,colors[rows[y][x]-'0']);
                    pos++;
                }
                Icon("bench",0,1);
                Badge("................",".....00000......","...007777600....","..07476655560...",
                    ".0745000000560..",".0760......050..","0760.......060..","0750......0660..",
                    "0650.....06650..","06550...06650...",".06550006650....",".0566666650.....",
                    "..05555550......","...000000.......");
                Badge("..........000...",".........04880..","........0488880.","......008888810.",
                    ".....048888810..","....048881110...","....08888110....",".....0888810....",
                    ".....0701810....","....0760000.....","...0760.........","..0760..........",
                    ".070............",".00.............");
                Icon("items",1);
                Icon("grinder",0,1);Icon("items",8);Icon("miners-satchel");
                Badge("............3...","..........3.4.3.",".........00343..","........07.838..",
                    "......0000..8...",".....066650.....","...0076555500...","..076666655550..",
                    ".0767766555550..",".0677665555550..",".0666555555050..",".0655555550000..",
                    "..05555550000...","...005500000....",".....00000......");Icon("ladders",1,0,24);Icon("rockfall");
                for(int j=0;j<4;j++) Icon("veins",0,j);
                Icon("foundry",0,1);Icon("lapidary",0,1);Icon("workshop",1,4);
                Icon("polishing",0,1);Icon("polishing",0,3);Icon("polishing",1,2);Icon("workshop",6);
                Icon("workshop",2,3);Icon("polishing",0,2);Icon("items",6);
                batch.End();device.SetRenderTarget(null);Save(icons,"workshop-notes");
            }
            Strip("rings","525 521 888","(O)768:5 + (O)335:5 > (O)888","525 888 839");
            Strip("pin","334 + 68 > TopazCuff","334 + 68 (BC)275","(BC)275 > !JewelersBench > TopazCuff");
            Strip("fine","68 > TopazCuff > @Clint","80 > QuartzStuds > @Emily","86 > EarthCrystalSignet > @Dwarf");
            Strip("grinder","378:4 380:4 384:4","378:4 + 390 > !OreGrinder","378:4 > !OreGrinder > CopperDust:4");
            Strip("dust","CopperDust:4 + 382 > 334","IronDust:20 + 382:3 > (BC)HeavyFurnace","(BC)HeavyFurnace > 335:5 335:6");
            Strip("satchel","TimberProp + IronBrace > MinersSatchel","MinersSatchel > TimberProp IronBrace","MinersSatchel > TimberProp > 390");
            Strip("blast","287 > 390 378","288 > #deposit-cores,0,0,32 > 390:4","(T)Pickaxe > #deposit-cores,0,0,32 > 384");
            // The descent sequence comes from two live cave viewpoints.
            Strip("foundry","334 + 335 > Bronze","336 + 338 > Electrum","Bronze > !JewelersBench > RootSpiral");
            Strip("lapidary","80 > !Lapidary > StandardQuartz","ChippedQuartz > StandardQuartz FineQuartz","FineQuartz FineTopaz FlawlessTopaz");
            Strip("settings","68 + 334 > TopazCuff","ChippedTopaz StandardTopaz > TopazCuff","FineTopaz FlawlessTopaz > TopazCuff");
            Strip("autopolish","DiamondDiadem + PolishingCompound > DiamondDiadem:-1","DiamondDiadem:-1 + DiamondAbrasive > DiamondDiadem:-2","DiamondDiadem:-2 + PrismaticPolish > DiamondDiadem:-4");
            Strip("feed","68 FineTopaz FlawlessTopaz","FineTopaz + 334 > (BC)275","FineTopaz > !JewelersBench > TopazCuff");
            Strip("charges","338 + 766:5 > PolishingCompound:5","72 + Abrasive:4 > DiamondAbrasive:10","74 + 910 > PrismaticPolish:20");
            Strip("earnings","QuartzStuds + PolishingCompound > QuartzStuds:-1","QuartzStuds:-1 + DiamondAbrasive > QuartzStuds:-2","QuartzStuds:-2 + PrismaticPolish > QuartzStuds:-4");
            Strip("cuts","68 > !Lapidary > ChippedTopaz","ChippedTopaz > !Lapidary > Abrasive:4","68 + Abrasive > !Lapidary");
            int mineral=0;
            foreach(string name in new[]{"Metallic","Crystalline","Volcanic","Ancient"})
                for(int i=0;i<3;i++)
                {
                    int drop=new[]{559,573,562,564,545,561,575,570,565,557,577,578}[mineral++];
                    Frame("vein."+name+"-"+i,"Vein_"+drop+" (T)Pickaxe > "+drop);
                }
            for(int i=0;i<3;i++)
            {
                Paper();
                for(int a=-1;a<=1;a++)
                    for(int b=-1;b<=1;b++)
                    {
                        int x=211+a*60,y=79+b*60;
                        Box(x,y,58,58,new Color(35,39,62));
                        bool hit=Math.Abs(a)+Math.Abs(b)<=1;
                        Box(x+2,y+2,54,54,hit?new Color(133,74,60):new Color(58,88,94));
                        if(hit) Tile("rockfall",i==2?0:3,0,x+5,y+5,48);
                    }
                Tile("field-notes",1,0,44,80,56);
                int px=i==0?240:300,py=i==0?107:167;
                Box(px-16,py-16,32,32,new Color(26,61,72));
                Box(px-12,py-12,24,24,new Color(125,240,183));
                Box(px-8,py-8,16,16,new Color(245,255,216));
                Tile("rockfall",i==0?4:i==1?2:0,0,370,75,66);
                batch.End();device.SetRenderTarget(null);Save(page,"rockfall-"+i);
            }
            var f=Game1.player;
            for(int i=0;i<f.Items.Count;i++) f.Items[i]=null;
            int slot=0;
            foreach(var key in new[]{"DiamondDiadem","PolishingCompound","FineTopaz"})
                f.Items[slot++]=ItemRegistry.Create("(O)"+prefix+key);
            f.Items[slot++]=ItemRegistry.Create("(O)334",3);
            f.Items[slot++]=ItemRegistry.Create("(O)68",2);
            using var screen=new RenderTarget2D(device,Game1.uiViewport.Width,Game1.uiViewport.Height);
            IClickableMenu Menu(string type,params object[] args) =>
                (IClickableMenu)Activator.CreateInstance(mod.GetType("FaultLines."+type)!,fields,null,args,null)!;
            StardewValley.Object Station(string id)=>(StardewValley.Object)ItemRegistry.Create("(BC)"+prefix+id);
            void Shot(IClickableMenu menu,string name,Rectangle crop)
            {
                Begin(screen);
                try { menu.draw(batch); }
                finally { batch.End(); }
                crop.Offset(menu.xPositionOnScreen,menu.yPositionOnScreen);
                Begin(page);
                if (name.StartsWith("wheel") || name.StartsWith("rush"))
                {
                    Box(0,0,480,216,new Color(92,47,39));
                    var face = new Rectangle(menu.xPositionOnScreen+48,menu.yPositionOnScreen+100,480,400);
                    bool fast = name.StartsWith("rush");
                    int width = fast ? 180 : 240;
                    batch.Draw(screen,new Rectangle(0,108-width*5/12,width,width*5/6),face,Color.White);
                    int w=fast?288:228,h=fast?crop.Height:162;
                    batch.Draw(screen,new Rectangle((480+width-w)/2,108-h/2,w,h),crop,Color.White);
                }
                else batch.Draw(screen,new Rectangle(0,0,480,216),crop,Color.White);
                batch.End();device.SetRenderTarget(null);Save(page,name);
            }
            var placed=Station("JewelersBench");
            placed.TileLocation=f.Tile+Vector2.UnitX;
            Game1.currentLocation.objects[placed.TileLocation]=placed;
            placed.Location=Game1.currentLocation;
            f.miningLevel.Value=4;
            f.experiencePoints[3]=1300;
            var bench=Menu("StationMenu",placed,mod.GetType("FaultLines.Stations")!.GetProperty("Jeweler")!.GetValue(null)!);
            Shot(bench,"bench-0",new(36,32,600,270));
            Shot(bench,"bench-1",new(36,306,600,270));
            var selected=bench.GetType().GetProperty("Current",fields)!.GetValue(bench);
            var stations=mod.GetType("FaultLines.Stations")!;
            if (!(bool)stations.GetMethod("CraftOnce")!.Invoke(null,new[]{placed,selected})!)
                throw new InvalidOperationException("Unable to demonstrate Craft once");
            Frame("bench-2","68 > !JewelersBench > "+placed.heldObject.Value.QualifiedItemId);
            f.miningLevel.Value=10;
            f.experiencePoints[3]=100000;
            var wheel=Menu("PolishingMenu",Station("PolishingWheel"));
            var plan=((Array)wheel.GetType().GetField("plans",fields)!.GetValue(wheel)!).GetValue(0)!;
            int[] Values(string name)=>(int[])plan.GetType().GetField(name,fields)!.GetValue(plan)!;
            new[]{4,5,3}.CopyTo(Values("targets"),0);
            int k=0;
            foreach(var pads in new[]{new[]{2,2,2},new[]{1,2,2},new[]{1,3,2},new[]{0,0,0},new[]{1,3,2},new[]{2,3,2}})
            {
                pads.CopyTo(Values("pads"),0);
                Shot(wheel,k<3?"wheel-"+k:"rush-"+(k-3),k switch{
                    0=>new(212,100,152,108),1=>new(60,192,152,108),2=>new(364,192,152,108),
                    3=>new(544,168,288,126),_=>new(544,306,288,194)});
                k++;
            }
        }
        finally
        {
            device.SetRenderTargets(previous);
            foreach(var texture in sheets.Values) texture.Dispose();
        }
    }
}
