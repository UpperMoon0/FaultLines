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
    private const int Columns=6, Rows=2, PageSize=Columns*Rows;
    private readonly StationRecipe[] catalog;
    private StationRecipe[] results;
    private readonly TextBox search=new(null,null,Game1.smallFont,Game1.textColor) { textLimit=32, Width=384 };
    private string query="";
    private enum Group { All, Decorative, Equipment }
    private Group group;
    private int firstRow;
    private bool dragging;
    private int Start => firstRow*Columns;
    private int MaxRow => Math.Max(0,(results.Length+Columns-1)/Columns-Rows);
    private StationRecipe Current => results[selected];

    private static string Purpose(StationRecipe recipe) => recipe.RingId == null
        ? "Fine Jewelry · Ship or gift"
        : recipe.Key == "Wedding Ring" ? "Proposal ring · Can't ship" : "Wearable ring · Can't ship";

    private void Filter(bool force=false)
    {
        if(!force && query==search.Text) return;
        query=search.Text;
        string term=query.Trim();
        var pool=catalog.Where(r=>group==Group.All || (r.RingId!=null)==(group==Group.Equipment));
        results=pool.Where(r=>term.Length==0 || Stations.Unlocked(r) &&
            (r.Name.Contains(term,StringComparison.CurrentCultureIgnoreCase) ||
             r.Inputs.Keys.Any(id=>ItemRegistry.GetDataOrErrorItem(id).DisplayName.Contains(term,StringComparison.CurrentCultureIgnoreCase)))).ToArray();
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
        : base((Game1.uiViewport.Width-672)/2,(Game1.uiViewport.Height-596)/2,672,596,true)
    {
        this.machine=machine;
        this.station=station;
        results=catalog=station.Recipes.Concat(RingDesigns.Learned()).ToArray();
        var pinned=Stations.Fixed(machine);
        selected=pinned!=null?Array.IndexOf(station.Recipes,pinned):Math.Max(0,Array.FindIndex(results,Stations.Unlocked));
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
        bool success=r.RingId!=null?RingDesigns.Craft(machine,r):once?Stations.CraftOnce(machine,r):Stations.Pin(machine,clear?null:r);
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

    public override void receiveKeyPress(Keys key)
    {
        if(search.Selected)
        {
            if(key==Keys.Escape || key==Keys.Enter) search.Selected=false;
            return;
        }
        switch(key)
        {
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
        void Button(int x,string label,bool enabled,Action<bool> action)
        {
            var box=R(x,497,280,56);
            bool hot=enabled && box.Contains(mx,my);
            if(enabled)buttons.Add((box,action));
            drawTextureBox(b,x+xPositionOnScreen,497+yPositionOnScreen,280,56,enabled?Color.White:Color.Silver);
            Text(label,x+14,524,252,hot?Green:enabled?Ink:Brown,false,true);
        }

        b.Draw(Game1.fadeToBlackRect,Game1.graphics.GraphicsDevice.Viewport.Bounds,Color.Black*.48f);
        Game1.drawDialogueBox(xPositionOnScreen,yPositionOnScreen-64,width,height+64,false,true);
        var active=Stations.Fixed(machine);
        Text(station.Name,48,56,320,Ink,true);
        Text(active==null?"Manual":"Fixed  /  "+(Stations.Unlocked(active)?active.Name:"???"),366,57,247,Green,false,true);
        Fill(48,85,274,46,search.Selected?Green:Brown);
        Fill(51,88,268,40,new Color(255,234,181));
        Text(query.Length==0 && !search.Selected?"Search recipes":query+(search.Selected?"|":""),62,108,217,Ink);
        if(query.Length>0) Text("x",282,106,38,Brown,true,true);
        void Tab(Group category,int x,int w)
        {
            bool chosen=group==category;
            Fill(x,85,w,46,chosen?Green:Brown);
            Fill(x+3,88,w-6,40,chosen?new Color(255,239,173):new Color(236,171,96));
            Text(category switch { Group.Decorative => "Fine Jewelry", Group.Equipment => "Rings", _ => "All" },x+7,108,w-14,chosen?Green:Ink,false,true);
            buttons.Add((R(x,85,w,46),_=>{group=category;Filter(true);}));
        }
        Tab(Group.All,332,50);
        Tab(Group.Decorative,386,151);
        Tab(Group.Equipment,541,83);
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
            int x=48+(i%Columns)*93;
            int y=146+(i-Start)/Columns*80;
            var bounds=R(x,y,74,72);
            bool known=Stations.Unlocked(recipe);
            bool focus=i==selected;
            Fill(x,y,74,72,focus?Green:Brown);
            Fill(x+3,y+3,68,66,focus?new Color(255,239,173):new Color(236,171,96));
            Fill(x+3,y+3,68,4,focus?Color.White*.6f:Ink*.2f);
            Fill(x+3,y+65,68,4,focus?Green*.25f:Color.White*.35f);
            Icon(recipe.Icon,x+5,y+4,64,!known);
            buttons.Add((bounds,sound=>Select(index,sound)));
            if(recipe==active)Fill(x+10,y+64,54,4,Green);
            if(bounds.Contains(mx,my))
                tip = !known ? "???\nUnlocks at Mining level "+recipe.Level
                    : recipe.Name+"\n"+Purpose(recipe)+(recipe.RingId==null ? "\nUnlocked at Mining level "+recipe.Level : "");
        }
        Fill(47,317,576,2,Brown*.55f);
        if(results.Length==0)
        {
            Text("No matching recipes",48,227,576,Brown,true,true);
            Button(196,"Show all recipes",true,_=>{group=Group.All; search.Text=""; Filter(true);});
            base.draw(b);
            drawMouse(b);
            return;
        }
        var r=Current;
        if(!Stations.Unlocked(r))
        {
            bool pinned=r==active;
            int size=pinned?80:128;
            Icon(r.Icon,(width-size)/2,333,size,true);
            Text("???",48,pinned?430:482,576,Ink,true,true);
            Text("Unlocks at Mining level "+r.Level,48,pinned?469:528,576,Brown,false,true);
            if(pinned) Button(196,"Clear recipe",Stations.CanUse(machine),sound=>Apply(false,sound));
        }
        else
        {
            Icon(r.Icon,48,338,80);
            Text(r.Name,143,351,282,Ink,true);
            Text(Stations.Duration(r.Minutes)+" in-game",434,351,184,Brown,false,true);
            Text(Purpose(r),143,389,277,Green);
            if(r.RingId==null)
                Text("Base price  "+r.Price.ToString("N0")+"g",428,389,190,Brown,false,true);
            int column=0;
            bool enough=true;
            foreach(var (id,count) in r.Inputs)
            {
                int slot=592/r.Inputs.Count;
                int x=48+column++*slot;
                var data=ItemRegistry.GetDataOrErrorItem(id);
                int have=Game1.player.Items.Where(i=>i?.QualifiedItemId==id).Sum(i=>i.Stack);
                enough &= have>=count;
                Fill(x,424,slot-16,54,Ink*.09f);
                Icon(id,x+6,427,48);
                bool compact=r.Inputs.Count>2;
                Text(data.DisplayName,x+58,compact?440:451,compact?slot-80:slot-158,Ink);
                Text($"{have} / {count}",compact?x+58:x+slot-92,compact?465:451,compact?slot-80:69,have>=count?Green:Color.DarkRed,false,true);
                if(R(x,424,slot-16,54).Contains(mx,my)) tip=$"{data.DisplayName}\nNeed {count}     Have {have}";
            }
            bool idle=Stations.CanUse(machine);
            bool ring=r.RingId!=null;
            Button(ring?196:48,enough?"Craft once":"Missing materials",idle&&enough,sound=>Apply(true,sound));
            if(!ring) Button(344,active==r?"Clear recipe":"Set recipe",idle,sound=>Apply(false,sound));
        }
        base.draw(b);
        if(tip!=null)drawHoverText(b,tip,Game1.smallFont);
        drawMouse(b);
    }
}
