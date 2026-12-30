using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using Placed = StardewValley.Object;

namespace FaultLines;

internal sealed class PolishingMenu : IClickableMenu
{
    internal const string Face="Mods/NsTut.FaultLines/WheelFace";
    private const int Width=880, Height=592;
    private readonly Placed wheel;
    private readonly Placed[] pieces;
    private readonly PolishPlan[] plans;
    private int index, focus;
    private Point? pointerAtNavigation;
    private bool details;
    private float scale;
    private static readonly Color Ink=new(82,40,25), Green=new(32,101,78),
        Rim=new(192,119,54), Paper=new(255,232,181), Cream=new(255,248,204), Rust=new(151,59,34);
    // Pad i and its clockwise neighbor flank gauge i.
    private static readonly Point[] Pads={new(240,48),new(392,284),new(88,284)};
    private static readonly Point[] Gauges={new(392,152),new(240,356),new(88,152)};

    internal PolishingMenu(Placed machine)
        : base(0,0,Width,Height,true)
    {
        Reflow();
        wheel=machine;
        pieces=Game1.player.Items.OfType<Placed>().Where(p=>PolishingWheel.For(p)!=null)
            .OrderByDescending(p=>ReferenceEquals(p,Game1.player.ActiveObject)).ToArray();
        plans=pieces.Select(p=>new PolishPlan(Utility.CreateDaySaveRandom(
            p.ItemId.Aggregate(17,(v,c)=>unchecked(v*31+c)),p.Quality,machine.TileLocation.X*4096+machine.TileLocation.Y))).ToArray();
    }

    private void Reflow()
    {
        scale=Math.Min(1f,Math.Min((Game1.uiViewport.Width-48f)/Width,(Game1.uiViewport.Height-48f)/Height));
        width=Px(Width);height=Px(Height);
        xPositionOnScreen=(Game1.uiViewport.Width-width)/2;
        yPositionOnScreen=(Game1.uiViewport.Height-height)/2;
        initializeUpperRightCloseButton();
    }
    private int Px(int n)=>(int)Math.Round(n*scale);
    private Rectangle R(int x,int y,int w,int h)=>new(xPositionOnScreen+Px(x),yPositionOnScreen+Px(y),
        Px(x+w)-Px(x),Px(y+h)-Px(y));
    private Rectangle Pad(int i)=>R(48+Pads[i].X-72,100+Pads[i].Y-26,144,52);
    private Rectangle Arrow(int sign)=>R(sign<0?544:790,106,42,46);
    private Rectangle RunBox(bool fast)=>R(552,fast?314:176,272,48);

    protected override void cleanupBeforeExit()
    {
        BenchAccess.Finish(this);
        base.cleanupBeforeExit();
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds,Rectangle newBounds)=>Reflow();
    private void Change(int delta)
    {
        if(pieces.Length==0) return;
        if(focus==0)
        {
            if(pieces.Length==1) return;
            index=(index+delta+pieces.Length)%pieces.Length;
        }
        else
        {
            int before=plans[index].Pad(focus-1);
            plans[index].Adjust(focus-1,delta);
            if(before==plans[index].Pad(focus-1)) return;
        }
        Game1.playSound("shwip");
    }
    private void Start(bool fast)
    {
        if(pieces.Length==0) return;
        if(PolishingWheel.Run(wheel,pieces[index],plans[index],fast)) exitThisMenu();
        else Game1.playSound("cancel");
    }
    public override void receiveLeftClick(int x,int y,bool playSound=true)
    {
        base.receiveLeftClick(x,y,playSound);
        if(pieces.Length==0) return;
        pointerAtNavigation=null;
        if(R(780,516,52,40).Contains(x,y)){details=!details;return;}
        for(int d=-1;d<=1;d+=2)
            if(Arrow(d).Contains(x,y)){focus=0;Change(d);return;}
        for(int i=0;i<3;i++)
        {
            var pad=Pad(i);
            if(!pad.Contains(x,y)) continue;
            focus=i+1;
            int offset=x-pad.Center.X;
            if(Math.Abs(offset)>=Px(38)) Change(Math.Sign(offset));
            else Change(Math.Clamp(2+(int)Math.Round(offset/(16*scale)),0,4)-plans[index].Pad(i));
            return;
        }
        if(RunBox(false).Contains(x,y)) Start(false);
        if(RunBox(true).Contains(x,y)) Start(true);
    }
    public override void receiveScrollWheelAction(int direction)
    {
        for(int i=0;i<3;i++)
            if(Pad(i).Contains(Game1.getMouseX(),Game1.getMouseY()))
            {pointerAtNavigation=null;focus=i+1;Change(Math.Sign(direction));return;}
    }
    public override void receiveKeyPress(Keys key)
    {
        pointerAtNavigation=new Point(Game1.getMouseX(),Game1.getMouseY());
        switch(key)
        {
            case Keys.Up: focus=(focus+3)%4;break;
            case Keys.Down: focus=(focus+1)%4;break;
            case Keys.Left: Change(-1);break;
            case Keys.Right: Change(1);break;
            case Keys.Enter: Start(false);break;
            case Keys.Space: Start(true);break;
            case Keys.Tab: details=!details;break;
            default: base.receiveKeyPress(key);break;
        }
    }
    public override void receiveGamePadButton(Buttons button)
    {
        pointerAtNavigation=new Point(Game1.getMouseX(),Game1.getMouseY());
        switch(button)
        {
            case Buttons.DPadUp: focus=(focus+3)%4;break;
            case Buttons.DPadDown: focus=(focus+1)%4;break;
            case Buttons.DPadLeft: Change(-1);break;
            case Buttons.DPadRight: Change(1);break;
            case Buttons.X: Start(false);break;
            case Buttons.Y: Start(true);break;
            case Buttons.LeftShoulder: details=!details;break;
            default: base.receiveGamePadButton(button);break;
        }
    }
    public override void draw(SpriteBatch b)
    {
        var atlas=Game1.content.Load<Texture2D>(Face);
        int mx=Game1.getMouseX(),my=Game1.getMouseY();
        // A parked pointer must not highlight a different pad from the one being adjusted.
        if(pointerAtNavigation is Point parked && (parked.X!=mx || parked.Y!=my))
            pointerAtNavigation=null;
        bool navigation=pointerAtNavigation.HasValue;
        bool Hot(Rectangle r)=>!navigation && r.Contains(mx,my);
        void Fill(int x,int y,int w,int h,Color c)=>b.Draw(Game1.staminaRect,R(x,y,w,h),c);
        void Panel(int x,int y,int w,int h,Color edge,Color color)
        {
            Fill(x,y,w,h,edge);Fill(x+3,y+3,w-6,h-6,color);
            Fill(x+3,y+3,w-6,3,Color.White*.35f);
            Fill(x+3,y+h-6,w-6,3,Ink*.18f);
        }
        void Text(string label,int x,int y,int max,Color color,bool title=false)
        {
            var font=title?Game1.dialogueFont:Game1.smallFont;
            var size=font.MeasureString(label);
            float z=Math.Min(1,max/Math.Max(1,size.X))*scale;
            var pos=R(x,y,0,0);
            b.DrawString(font,label,new Vector2(pos.X-(int)(size.X*z/2),pos.Y-(int)(size.Y*z/2)),color,0,Vector2.Zero,z,SpriteEffects.None,1);
        }
        void Icon(int id,int x,int y,int size=33)=>b.Draw(atlas,R(x-size/2,y-size/2,size,size),new Rectangle(id*12,104,11,11),Color.White);
        void ItemSprite(string id,int x,int y,int size)
        {
            var data=ItemRegistry.GetDataOrErrorItem(id);
            b.Draw(data.GetTexture(),R(x,y,size,size),data.GetSourceRect(),Color.White);
        }
        void Triangle(int x,int y,int d,Color color)
        {
            for(int j=0;j<6;j++) Fill(x+d*(5-j*2),y-2*j-1,2,4*j+2,color);
        }
        b.Draw(Game1.fadeToBlackRect,Game1.graphics.GraphicsDevice.Viewport.Bounds,Color.Black*.48f);
        Game1.drawDialogueBox(xPositionOnScreen,yPositionOnScreen-64,width,height+64,false,true);
        b.Draw(Game1.content.Load<Texture2D>(PolishingWheel.Texture),R(52,32,40,56),new Rectangle(0,10,16,22),Color.White);
        Text("Polishing Wheel",248,62,284,Ink,true);
        Fill(48,90,784,3,Rim);
        b.Draw(atlas,R(48,100,480,400),new Rectangle(0,0,120,100),Color.White);
        if(pieces.Length==0)
        {
            ItemSprite("(O)NsTut.FaultLines_DiamondDiadem",240,260,96);
            Text("No pieces to polish",688,260,282,Ink,true);
            Text("Bring Fine Jewelry below",688,312,284,Ink);
            Text("Iridium quality.",688,344,284,Ink);
        }
        else
        {
            var item=pieces[index];
            var step=PolishingWheel.For(item);
            if(step==null){exitThisMenu();return;}
            var plan=plans[index];
            int have=Game1.player.Items.Where(p=>p?.ItemId==step.ItemId).Sum(p=>p.Stack);
            string polish="(O)"+step.ItemId;
            ItemSprite(polish,510,36,52);
            Text(step.Name,673,63,216,Ink);
            Text("x"+have,808,63,54,have>0?Green:Rust);
            var center=R(288,308,0,0);
            item.drawInMenu(b,new Vector2(center.X-32,center.Y-32),1.6f*scale,1,1,StackDrawType.HideButShowQuality,Color.White,false);
            int active=navigation?focus-1:-1;
            for(int i=0;i<3;i++) if(Hot(Pad(i))) active=i;
            int matched=0;
            for(int i=0;i<3;i++)
            {
                int x=48+Gauges[i].X, y=100+Gauges[i].Y;
                int pressure=plan.Pressure(i), target=plan.Target(i);
                bool good=pressure==target, linked=i==active || (i+1)%3==active;
                if(good) matched++;
                Panel(x-76,y-17,152,34,linked?Cream:Ink,good?Green:Rim);
                Fill(x-68,y-10,136,20,new Color(37,26,43));
                for(int j=0;j<8;j++)
                {
                    int l=x-63+j*16;
                    Fill(l,y-7,14,14,j>=pressure?new Color(87,60,63):good?new Color(71,192,112):new Color(43,159,190));
                    Fill(l,y-7,14,4,j>=pressure?new Color(117,87,77):new Color(147,241,210));
                }
                int marker=x-64+target*16;
                Fill(marker-2,y-13,4,26,Color.Gold);
                Icon(good?6:5,marker,y-24,27);
                x=48+Pads[i].X;y=100+Pads[i].Y;
                Panel(x-72,y-26,144,52,active==i?Cream:Ink,Rim);
                Panel(x-68,y-22,136,44,Ink,new Color(47,36,46));
                for(int j=0;j<5;j++)
                {
                    int l=x+(j-2)*16;
                    if(j==plan.Pad(i)) Icon(5,l,y,22);
                    else Fill(l-4,y-4,8,8,new Color(149,104,71));
                }
                for(int d=-1;d<=1;d+=2)
                {
                    int cx=x+53*d;
                    bool enabled=d<0?plan.Pad(i)>0:plan.Pad(i)<4;
                    Panel(cx-16,y-22,32,44,Ink,enabled?Paper:Rim);
                    Triangle(cx,y,d,enabled?Ink:Rust);
                }
            }
            Panel(544,100,288,60,navigation && focus==0?Green:Rim,Paper);
            if(pieces.Length>1)
                foreach(int d in new[]{-1,1}) Triangle(688+d*122,130,d,Hot(Arrow(d))?Green:Ink);
            Text(item.DisplayName,688,130,pieces.Length>1?206:265,Ink);
            int leap=step.To==4?0:plan.Leap;
            int net=PolishingWheel.Net(item,step,step.To);
            int expected=(net*(plan.Success-leap)+PolishingWheel.Net(item,step,Math.Min(4,2*step.To))*leap
                -step.Cost*(100-plan.Success))/100;
            void Odds(int y,int tier,int percent)
            {
                if(tier==0) Icon(8,580,y);
                else Icon(tier==4?2:tier-1,580,y);
                Fill(612,y-8,132,16,Ink);
                Fill(614,y-6,128,12,Rim);
                int w=128*percent/100;
                if(w>0){Fill(614,y-6,w,12,tier==0?Rust:Green);Fill(614,y-6,w,4,Color.White*.32f);}
                Text(percent+"%",788,y,66,tier==0?Rust:Green);
            }
            void ActionCard(bool fast)
            {
                int y=fast?306:168;
                bool hot=Hot(RunBox(fast)) && have>0;
                Panel(544,y,288,fast?194:126,hot?Green:Rim,hot?Cream:Paper);
                int top=y+8;
                Panel(552,top,272,48,have>0?Green:Rim,have==0?Rim:hot?new Color(32,115,74):new Color(49,134,92));
                string prefix=Game1.options.gamepadControls?(fast?"Y  ":"X  "):"";
                Text(prefix+(fast?"Rush":"Steady"),616,top+24,112,Cream);
                Icon(3,702,top+24,30);
                Text(Stations.Duration(plan.Minutes(step.Hours,fast)),770,top+24,94,Cream);
                if(!fast) Odds(y+90,step.To,100);
                else
                {
                    Odds(y+80,step.To,plan.Success-leap);
                    if(leap>0) Odds(y+121,step.To*2,leap);
                    Odds(y+(leap>0?162:138),0,100-plan.Success);
                }
            }
            ActionCard(false);ActionCard(true);
            string hint=details?
                $"Net after polish     Steady {net:+0;-0;0}g     Rush avg. {expected:+0;-0;0}g":
                Hot(R(780,516,52,40))?"Show earnings after polish at base prices.":
                have==0?"Needs 1 "+step.Name:
                Hot(R(544,306,288,194))?"A miss costs one polish. Your jewelry stays safe.":
                Hot(R(544,168,288,126))?"Guaranteed upgrade. Matching all marks saves time.":
                Hot(R(48,100,480,400)) && active<0 && Hot(R(224,244,128,128))?
                    item.DisplayName+"   "+(item.modData.TryGetValue("NsTut.FaultLines/GemGrade",out var grade)?grade+" cut   ":"")+step.Tier:
                matched==3?"Balanced! Steady runs at full speed.":
                "Line up the blue bars with the gold marks.";
            Text(hint,408,536,710,details || Hot(R(780,516,52,40))?Ink:have==0?Rust:matched==3?Green:Ink);
            Panel(780,516,52,40,details?Green:Rim,details?Cream:Paper);
            if(Game1.options.gamepadControls) Text("LB",806,535,44,Ink);
            else Icon(7,806,535,30);
        }
        base.draw(b);
        drawMouse(b);
    }
}
