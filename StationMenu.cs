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
    private const int PageSize=7;
    private int Start => selected/PageSize*PageSize;
    private StationRecipe Current => station.Recipes[selected];
    private static readonly Color Ink=new(85,39,23), Green=new(27,100,66), Brown=new(143,69,34);
    private readonly List<(Rectangle Bounds,Action<bool> Click)> buttons=new();

    internal StationMenu(Placed machine,Station station)
        : base((Game1.uiViewport.Width-672)/2,(Game1.uiViewport.Height-456)/2,672,456,true)
    {
        this.machine=machine;
        this.station=station;
        var pinned=Stations.Fixed(machine);
        selected=pinned!=null && Stations.Unlocked(pinned)?Array.IndexOf(station.Recipes,pinned):0;
    }

    private void Select(int i, bool sound=true)
    {
        if(i==selected || i<0 || i>=station.Recipes.Length || !Stations.Unlocked(station.Recipes[i])) return;
        selected=i;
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
        StopSelection();
        base.cleanupBeforeExit();
    }

    private void Apply(bool once, bool sound=true)
    {
        StopSelection();
        if(!Stations.CanUse(machine)){exitThisMenu();return;}
        var r=Current;
        bool success=once?Stations.CraftOnce(machine,r):Stations.Pin(machine,Stations.Fixed(machine)==r?null:r);
        if(!success){if(sound) Game1.playSound("cancel");return;}
        if(sound) Game1.playSound(once?"hammer":"smallSelect");
        exitThisMenu(false);
    }

    public override void receiveLeftClick(int x,int y,bool playSound=true)
    {
        foreach(var button in buttons)
            if(button.Bounds.Contains(x,y)){button.Click(playSound);return;}
        base.receiveLeftClick(x,y,playSound);
    }

    public override void receiveKeyPress(Keys key)
    {
        switch(key)
        {
            case Keys.Left: Select(selected-1);break;
            case Keys.Right: Select(selected+1);break;
            case Keys.Enter: Apply(true);break;
            case Keys.Space: Apply(false);break;
            default: base.receiveKeyPress(key);break;
        }
    }
    public override void receiveGamePadButton(Buttons button)
    {
        switch(button)
        {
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
        void Icon(string id,int x,int y,int size)
        {
            var item=ItemRegistry.GetDataOrErrorItem(id);
            b.Draw(item.GetTexture(),R(x,y,size,size),item.GetSourceRect(),Color.White);
        }
        void Button(int x,string label,bool enabled,Action<bool> action)
        {
            var box=R(x,357,280,56);
            bool hot=enabled && box.Contains(mx,my);
            if(enabled)buttons.Add((box,action));
            drawTextureBox(b,x+xPositionOnScreen,357+yPositionOnScreen,280,56,enabled?Color.White:Color.Silver);
            Text(label,x+14,384,252,hot?Green:enabled?Ink:Brown,false,true);
        }

        b.Draw(Game1.fadeToBlackRect,Game1.graphics.GraphicsDevice.Viewport.Bounds,Color.Black*.48f);
        Game1.drawDialogueBox(xPositionOnScreen,yPositionOnScreen-64,width,height+64,false,true);
        var active=Stations.Fixed(machine);
        Text(station.Name,48,56,320,Ink,true);
        Text(active==null?"Manual":"Fixed  /  "+active.Name,366,57,247,Green,false,true);
        for(int i=Start;i<Math.Min(Start+PageSize,station.Recipes.Length);i++)
        {
            int index=i;
            var recipe=station.Recipes[i];
            int x=49+(i-Start)*83;
            var bounds=R(x,88,74,72);
            bool known=Stations.Unlocked(recipe);
            Fill(x,88,74,72,i==selected?Green:Brown);
            Fill(x+3,91,68,66,i==selected?new Color(255,237,168):new Color(220,151,78));
            if(known)
            {
                Icon(recipe.Icon,x+9,96,56);
                buttons.Add((bounds,sound=>Select(index,sound)));
                if(recipe==active)Fill(x+10,152,54,4,Green);
            }
            else Text("?",x,124,74,Brown,true,true);
            if(bounds.Contains(mx,my)) tip=known?recipe.Name:"Mining level "+recipe.Level;
        }
        var r=Current;
        Fill(47,177,576,2,Brown*.55f);
        Icon(r.Icon,48,198,80);
        Text(r.Name,143,211,282,Ink,true);
        Text(Stations.Duration(r.Minutes)+" in-game",434,211,184,Brown,false,true);
        Text("Base price  "+r.Price.ToString("N0")+"g",143,249,300,Green);
        Text("Mining "+r.Level,465,249,140,Brown,false,true);
        int column=0;
        bool enough=true;
        foreach(var (id,count) in r.Inputs)
        {
            int x=48+column++*296;
            var data=ItemRegistry.GetDataOrErrorItem(id);
            int have=Game1.player.Items.Where(i=>i?.QualifiedItemId==id).Sum(i=>i.Stack);
            enough &= have>=count;
            Fill(x,284,280,54,Ink*.09f);
            Icon(id,x+6,287,48);
            Text(data.DisplayName,x+58,311,136,Ink);
            Text($"{have} / {count}",x+202,311,69,have>=count?Green:Color.DarkRed,false,true);
            if(R(x,284,280,54).Contains(mx,my)) tip=$"{data.DisplayName}\nNeed {count}     Have {have}";
        }
        bool idle=Stations.CanUse(machine);
        Button(48,enough?"Craft once":"Missing materials",idle&&enough,sound=>Apply(true,sound));
        Button(344,active==r?"Clear recipe":"Set recipe",idle,sound=>Apply(false,sound));
        base.draw(b);
        if(tip!=null)drawHoverText(b,tip,Game1.smallFont);
        drawMouse(b);
    }
}
