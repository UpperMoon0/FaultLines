using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using Placed = StardewValley.Object;

namespace FaultLines;

internal sealed class StationMenu : IClickableMenu
{
    private readonly Placed machine;
    private readonly Station station;
    private int selected;
    private ICue? selectionCue;
    private int Columns=>station==Stations.Lapidary?7:6;
    private int Rows=>station==Stations.Foundry?1:2;
    private int PageSize=>Columns*Rows;
    private static int MenuHeight(Station station)=>station==Stations.Foundry?516:596;
    private readonly StationRecipe[] catalog;
    private StationRecipe[] results;
    private readonly TextBox search=new(null,null,Game1.smallFont,Game1.textColor) { textLimit=32, Width=384 };
    private string query="";
    private enum Group { All, Decorative, Equipment, Standard, Careful, Bold, Grind }
    private Group group;
    private readonly Dictionary<string,string> chosenGems=new();
    private string SelectedGem(StationRecipe recipe)=>chosenGems.TryGetValue(recipe.Key,out string? id)?id:GemSettings.Available(recipe);
    private void CycleGem()
    {
        if(results.Length==0 || !Stations.Unlocked(Current) || Current.GemInputs.Length==0) return;
        var options=Current.GemInputs.Where(id=>Game1.player.Items.Any(i=>i?.QualifiedItemId==id)).ToArray();
        if(options.Length>0)
            chosenGems[Current.Key]=options[(Array.IndexOf(options,SelectedGem(Current))+1)%options.Length];
    }
    private int firstRow;
    private bool dragging;
    private int Start => firstRow*Columns;
    private int MaxRow => Math.Max(0,(results.Length+Columns-1)/Columns-Rows);
    private StationRecipe Current => results[selected];

    private static string CutOdds(StationRecipe recipe,int level)
    {
        var (chip,fine,perfect)=Workshops.Odds(recipe.Mode,level);
        return $"Chipped {chip}%   Standard {100-chip-fine-perfect}%   Fine {fine}%   Flawless {perfect}%";
    }

    private string Purpose(StationRecipe recipe)
    {
        if(station==Stations.Foundry) return "Alloy · Ship for profit";
        if(recipe.Mode=="Grind") return "4 powder for careful cuts";
        if(recipe.Gem!=null)
        {
            string odds=CutOdds(recipe,Stations.Mining);
            return Stations.Fixed(machine)==recipe && Workshops.PinnedLevel(machine)!=Stations.Mining
                ? "Craft once   "+odds : odds;
        }
        return recipe.RingId == null
        ? "Fine Jewelry · Ship or gift"
        : recipe.Key == "Wedding Ring" ? "Proposal ring · Can't ship" : "Wearable ring · Can't ship";
    }

    private void Filter(bool force=false)
    {
        if(!force && query==search.Text) return;
        query=search.Text;
        string term=query.Trim();
        var pool=catalog.Where(r=>group switch {
            Group.All=>true, Group.Decorative=>r.RingId==null && r.Mode=="",
            Group.Equipment=>r.RingId!=null, _=>r.Mode==group.ToString()
        });
        results=pool.Where(r=>term.Length==0 || Stations.Unlocked(r) &&
            (r.Name.Contains(term,StringComparison.CurrentCultureIgnoreCase) ||
             r.Inputs.Keys.Concat(r.GemInputs).Any(id=>ItemRegistry.GetDataOrErrorItem(id).DisplayName.Contains(term,StringComparison.CurrentCultureIgnoreCase)))).ToArray();
        selected=Math.Max(0,Array.FindIndex(results,Stations.Unlocked));
        firstRow=Math.Max(0,selected/Columns-Rows+1);
        buttons.Clear();
    }

    public override void update(GameTime time)
    {
        base.update(time);
        Filter();
    }

    private void Scroll(int row)
    {
        firstRow=Math.Clamp(row,0,MaxRow);
        if(results.Length!=0) selected=Math.Clamp(selected,Start,Math.Min(results.Length,Start+PageSize)-1);
        buttons.Clear();
    }
    public override void receiveScrollWheelAction(int direction) => Scroll(firstRow-Math.Sign(direction));
    public override void leftClickHeld(int x,int y)
    {
        if(dragging) Scroll((int)Math.Round((y-yPositionOnScreen-148-Thumb/2.0)*MaxRow/(148-Thumb)));
    }
    private int Thumb=>MaxRow==0?0:Math.Max(24,148*Rows/(MaxRow+Rows));
    public override void releaseLeftClick(int x,int y) => dragging=false;
    private static readonly Color Ink=new(85,39,23), Green=new(27,100,66), Brown=new(143,69,34);
    private readonly List<(Rectangle Bounds,Action<bool> Click)> buttons=new();

    internal StationMenu(Placed machine,Station station)
        : base((Game1.uiViewport.Width-672)/2,(Game1.uiViewport.Height-MenuHeight(station))/2,672,MenuHeight(station),true)
    {
        this.machine=machine;
        this.station=station;
        catalog=station==Stations.Jeweler?station.Recipes.Concat(RingDesigns.Learned()).ToArray():station.Recipes;
        results=catalog;
        var pinned=Stations.Fixed(machine);
        if(station==Stations.Lapidary) group=Enum.Parse<Group>(pinned?.Mode??"Standard");
        Filter(true);
        if(pinned!=null) selected=Array.IndexOf(results,pinned);
        firstRow=Math.Max(0,selected/Columns-Rows+1);
    }

    private void Select(int i, bool sound=true)
    {
        if(i==selected || i<0 || i>=results.Length) return;
        selected=i;
        firstRow=Math.Clamp(firstRow,Math.Max(0,i/Columns-Rows+1),i/Columns);
        buttons.Clear();
        // Keep navigation responsive while a previous click is still audible.
        if(sound && selectionCue?.IsPlaying!=true)
            Game1.playSound("smallSelect",out selectionCue);
    }

    private void StopSelection()
    {
        if(selectionCue?.IsPlaying==true) selectionCue.Stop(AudioStopOptions.Immediate);
        selectionCue=null;
    }

    protected override void cleanupBeforeExit()
    {
        BenchAccess.Finish(this);
        StopSelection();
        search.Selected=false;
        base.cleanupBeforeExit();
    }

    private void Apply(bool once, bool sound=true)
    {
        if(results.Length==0) return;
        // A farmhand can stop an existing pin without learning or crafting its design.
        bool clear=!once && Stations.Fixed(machine)==Current;
        if(!clear && !Stations.Unlocked(Current)) return;
        StopSelection();
        if(!BenchAccess.CanEdit(machine) || !Stations.CanUse(machine)){exitThisMenu();return;}
        var r=Current;
        if(r.RingId!=null && !once) return;
        bool success=r.RingId!=null?RingDesigns.Craft(machine,r):once?Stations.CraftWith(machine,r,SelectedGem(r)):Stations.Pin(machine,clear?null:r);
        if(!success){if(sound) Game1.playSound("cancel");return;}
        if(sound) Game1.playSound(once?"hammer":"smallSelect");
        exitThisMenu(false);
    }

    public override void receiveLeftClick(int x,int y,bool playSound=true)
    {
        int localX=x-xPositionOnScreen, localY=y-yPositionOnScreen;
        search.Selected=localY>=85 && localY<131 && localX>=48 && localX<282;
        if(search.Selected) return;
        if(localY>=85 && localY<131 && localX>=282 && localX<322){ search.Text=""; Filter(); return; }
        if(MaxRow>0 && localX>=594 && localX<=628 && localY>=148 && localY<=296)
        {
            dragging=true;
            leftClickHeld(x,y);
            return;
        }
        foreach(var button in buttons)
            if(button.Bounds.Contains(x,y)){button.Click(playSound);return;}
        base.receiveLeftClick(x,y,playSound);
    }

    private void SwitchTab(int delta)
    {
        if(station==Stations.Foundry) return;
        int first=station==Stations.Jeweler?0:(int)Group.Standard;
        int count=station==Stations.Jeweler?3:4;
        group=(Group)(first+((int)group-first+delta+count)%count);
        Filter(true);
    }

    public override void receiveKeyPress(Keys key)
    {
        if(search.Selected)
        {
            if(key==Keys.Escape || key==Keys.Enter) search.Selected=false;
            return;
        }
        switch(key)
        {
            case Keys.G: CycleGem();break;
            case Keys.PageUp: SwitchTab(-1);break;
            case Keys.PageDown: SwitchTab(1);break;
            case Keys.Up: Select(selected-Columns);break;
            case Keys.Down: Select(Math.Min(results.Length-1,selected+Columns));break;
            case Keys.Left: Select(selected-1);break;
            case Keys.Right: Select(selected+1);break;
            case Keys.Enter: Apply(true);break;
            case Keys.Space: Apply(false);break;
            default: base.receiveKeyPress(key);break;
        }
    }
    public override void receiveGamePadButton(Buttons button)
    {
        if(search.Selected){search.Selected=false;return;}
        switch(button)
        {
            case Buttons.RightStick: CycleGem();break;
            case Buttons.LeftShoulder: SwitchTab(-1);break;
            case Buttons.RightShoulder: SwitchTab(1);break;
            case Buttons.DPadUp: Select(selected-Columns);break;
            case Buttons.DPadDown: Select(Math.Min(results.Length-1,selected+Columns));break;
            case Buttons.DPadLeft: Select(selected-1);break;
            case Buttons.DPadRight: Select(selected+1);break;
            case Buttons.X: Apply(true);break;
            case Buttons.Y: Apply(false);break;
            default: base.receiveGamePadButton(button);break;
        }
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds,Rectangle newBounds)
    {
        xPositionOnScreen=(Game1.uiViewport.Width-width)/2;
        yPositionOnScreen=(Game1.uiViewport.Height-height)/2;
        initializeUpperRightCloseButton();
    }

    public override void draw(SpriteBatch b)
    {
        Filter();
        buttons.Clear();
        string? tip=null;
        int mx=Game1.getMouseX(),my=Game1.getMouseY();
        Rectangle R(int x,int y,int w,int h)=>new(x+xPositionOnScreen,y+yPositionOnScreen,w,h);
        void Fill(int x,int y,int w,int h,Color color)=>b.Draw(Game1.staminaRect,R(x,y,w,h),color);
        void Text(string label,int x,int y,int w,Color color,bool title=false,bool center=false)
        {
            var font=title?Game1.dialogueFont:Game1.smallFont;
            var size=font.MeasureString(label);
            float z=Math.Min(1,w/Math.Max(1,size.X));
            var pos=R(x+(center?(int)((w-size.X*z)/2):0),y-(int)(size.Y*z/2),0,0);
            b.DrawString(font,label,new Vector2(pos.X,pos.Y),color,0,Vector2.Zero,z,SpriteEffects.None,1);
        }
        void Icon(string id,int x,int y,int size,bool hidden=false)
        {
            var item=ItemRegistry.GetDataOrErrorItem(id);
            b.Draw(item.GetTexture(),R(x,y,size,size),item.GetSourceRect(),hidden?Color.Black:Color.White);
        }
        int details=height-596;
        void Button(int x,string label,bool enabled,Action<bool> action)
        {
            var box=R(x,details+497,280,56);
            bool hot=enabled && box.Contains(mx,my);
            if(enabled)buttons.Add((box,action));
            drawTextureBox(b,x+xPositionOnScreen,box.Y,280,56,enabled?Color.White:Color.Silver);
            Text(label,x+14,details+524,252,hot?Green:enabled?Ink:Brown,false,true);
        }

        b.Draw(Game1.fadeToBlackRect,Game1.graphics.GraphicsDevice.Viewport.Bounds,Color.Black*.48f);
        Game1.drawDialogueBox(xPositionOnScreen,yPositionOnScreen-64,width,height+64,false,true);
        var active=Stations.Fixed(machine);
        Text(station.Name,48,56,320,Ink,true);
        if(active?.Gem!=null && Stations.Unlocked(active))
        {
            int level=Workshops.PinnedLevel(machine);
            Text("Auto  /  "+active.Name+"  /  Mining "+level,308,47,309,Green,false,true);
            var (chip,fine,perfect)=Workshops.Odds(active.Mode,level);
            Text($"Chipped {chip}%   Fine {fine}%   Flawless {perfect}%",308,71,309,Brown,false,true);
            if(R(308,30,309,54).Contains(mx,my))
                tip=CutOdds(active,level)+"\nClear and set again to use your Mining level.";
        }
        else if(active!=null) Text("Fixed  /  "+(Stations.Unlocked(active)?active.Name:"???"),366,57,247,Green,false,true);
        Fill(48,85,274,46,search.Selected?Green:Brown);
        Fill(51,88,268,40,new Color(255,234,181));
        Text(query.Length==0 && !search.Selected?"Search recipes":query+(search.Selected?"|":""),62,108,217,Ink);
        if(query.Length>0) Text("x",282,106,38,Brown,true,true);
        void Tab(Group category,int x,int w)
        {
            bool chosen=group==category;
            Fill(x,85,w,46,chosen?Green:Brown);
            Fill(x+3,88,w-6,40,chosen?new Color(255,239,173):new Color(236,171,96));
            Text(category switch { Group.Decorative => "Jewelry", Group.Equipment => "Rings", _ => category.ToString() },x+7,108,w-14,chosen?Green:Ink,false,true);
            buttons.Add((R(x,85,w,46),_=>{group=category;Filter(true);}));
        }
        if(station==Stations.Jeweler)
        {
            Tab(Group.All,332,60);
            Tab(Group.Decorative,396,130);
            Tab(Group.Equipment,530,94);
        }
        else if(station==Stations.Lapidary)
        {
            Tab(Group.Standard,332,89);
            Tab(Group.Careful,424,78);
            Tab(Group.Bold,505,55);
            Tab(Group.Grind,563,61);
        }
        else Text("Alloy recipes",332,108,292,Brown,false,true);
        if(MaxRow>0)
        {
            Fill(601,148,18,148,Brown);
            Fill(604,151,12,142,new Color(236,169,87));
            int y=148+firstRow*(148-Thumb)/MaxRow;
            Fill(598,y,24,Thumb,Ink);
            Fill(601,y+3,18,Thumb-6,new Color(255,196,98));
            for(int line=-1;line<=1;line++) Fill(604,y+Thumb/2+line*5,12,2,Brown);
        }
        for(int i=Start;i<Math.Min(Start+PageSize,results.Length);i++)
        {
            int index=i;
            var recipe=results[i];
            int x=48+(i%Columns)*(station==Stations.Lapidary?83:station==Stations.Foundry?100:93);
            int y=146+(i-Start)/Columns*80;
            var bounds=R(x,y,74,72);
            bool known=Stations.Unlocked(recipe);
            bool focus=i==selected;
            Fill(x,y,74,72,focus?Green:Brown);
            Fill(x+3,y+3,68,66,focus?new Color(255,239,173):new Color(236,171,96));
            Fill(x+3,y+3,68,4,focus?Color.White*.6f:Ink*.2f);
            Fill(x+3,y+65,68,4,focus?Green*.25f:Color.White*.35f);
            Icon(recipe.Mode=="Grind"?recipe.Inputs.First().Key:recipe.Icon,x+5,y+4,64,!known);
            buttons.Add((bounds,sound=>Select(index,sound)));
            if(recipe==active)Fill(x+10,y+64,54,4,Green);
            if(bounds.Contains(mx,my))
                tip = !known ? "???\nUnlocks at Mining level "+recipe.Level
                    : recipe.Name+"\n"+Purpose(recipe)+(recipe.RingId==null ? "\nUnlocked at Mining level "+recipe.Level : "");
        }
        Fill(47,details+317,576,2,Brown*.55f);
        if(results.Length==0)
        {
            Text("No matching recipes",48,227+details/2,576,Brown,true,true);
            Button(196,"Show all recipes",true,_=>{group=station==Stations.Lapidary?Group.Standard:Group.All; search.Text=""; Filter(true);});
            base.draw(b);
            drawMouse(b);
            return;
        }
        var r=Current;
        if(!Stations.Unlocked(r))
        {
            bool pinned=r==active;
            int size=pinned?80:128;
            Icon(r.Icon,(width-size)/2,details+333,size,true);
            Text("???",48,pinned?details+430:details+482,576,Ink,true,true);
            Text("Unlocks at Mining level "+r.Level,48,pinned?details+469:details+528,576,Brown,false,true);
            if(pinned) Button(196,"Clear recipe",Stations.CanUse(machine),sound=>Apply(false,sound));
        }
        else
        {
            Icon(r.Icon,48,details+338,80);
            if(r.GemInputs.Length>0)
                GemSettings.DrawMark(b,Array.IndexOf(r.GemInputs,SelectedGem(r)),
                    new Vector2(xPositionOnScreen+62,yPositionOnScreen+details+401),1.25f);
            Text(r.Name,143,details+351,282,Ink,true);
            Text(Stations.Duration(r.Minutes)+" in-game",434,details+351,184,Brown,false,true);
            Text(r.GemInputs.Length>0?"Ship or gift":Purpose(r),143,details+389,r.Gem!=null?475:260,Green);
            if(r.Gem!=null && R(48,details+337,570,80).Contains(mx,my)) tip=Workshops.Values(r.Gem);
            if(r.RingId==null && r.Gem==null)
                Text("Base sale  "+r.PriceFor(SelectedGem(r)).ToString("N0")+"g",428,details+389,190,Brown,false,true);
            int column=0;
            bool enough=true;
            foreach(var (required,count) in r.Inputs)
            {
                bool socket=r.GemInputs.Length>0 && required==r.Primary;
                string id=socket?SelectedGem(r):required;
                int slot=592/r.Inputs.Count;
                int x=48+column++*slot;
                var data=ItemRegistry.GetDataOrErrorItem(id);
                int have=Game1.player.Items.Where(i=>i?.QualifiedItemId==id).Sum(i=>i.Stack);
                enough &= have>=count;
                Fill(x,details+424,slot-16,54,Ink*.09f);
                Icon(id,x+6,details+427,48);
                bool compact=r.Inputs.Count>2;
                bool cycle=socket && r.GemInputs.Count(g=>Game1.player.Items.Any(i=>i?.QualifiedItemId==g))>1;
                int inset=cycle?24:0;
                Text(data.DisplayName,x+58,compact?details+440:details+451,compact?slot-80-inset:slot-158-inset,Ink);
                Text($"{have} / {count}",compact?x+58:x+slot-92-inset,compact?details+465:details+451,compact?slot-80-inset:69,have>=count?Green:Color.DarkRed,false,true);
                var ingredient=R(x,details+424,slot-16,54);
                if(cycle)
                {
                    Text(">",x+slot-36,details+451,18,Green);
                    buttons.Add((ingredient,_=>CycleGem()));
                }
                if(ingredient.Contains(mx,my)) tip=socket
                    ? data.DisplayName+" · Any grade"+(cycle?"\nClick to switch or press G":"")+"\nAutomatic loading uses the first match."
                    : $"{data.DisplayName}\nNeed {count}     Have {have}";
            }
            bool idle=Stations.CanUse(machine);
            bool ring=r.RingId!=null;
            Button(ring?196:48,enough?"Craft once":"Missing materials",idle&&enough,sound=>Apply(true,sound));
            if(!ring) Button(344,active==r?"Clear recipe":"Set recipe",idle,sound=>Apply(false,sound));
        }
        base.draw(b);
        if(tip!=null)
        {
            int right=xPositionOnScreen+width+12;
            int needed=(int)Game1.smallFont.MeasureString(tip).X+96;
            if(right+needed<Game1.uiViewport.Width)
                drawHoverText(b,tip,Game1.smallFont,overrideX:right,overrideY:my);
            else if(xPositionOnScreen>needed)
                drawHoverText(b,tip,Game1.smallFont,overrideX:xPositionOnScreen-needed,overrideY:my);
            else drawHoverText(b,tip,Game1.smallFont);
        }
        drawMouse(b);
    }
}
