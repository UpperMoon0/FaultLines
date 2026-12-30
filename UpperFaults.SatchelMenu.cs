using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private sealed class SatchelMenu : IClickableMenu
    {
        private readonly Item bag;
        private readonly Kit[] slots = Gear.OrderBy(k => k.Level).ToArray();
        private int focus;
        private string message = "";
        private int X => Game1.uiViewport.Width / 2;
        private int Y => Game1.uiViewport.Height / 2;
        private Rectangle Pack => new(X - 235, Y + 188, 220, 56);
        private Rectangle Take => new(X + 15, Y + 188, 220, 56);
        private Rectangle Close => new(X + 228, Y - 260, 44, 44);

        internal SatchelMenu(Item bag)
        {
            this.bag = bag;
            focus = Array.IndexOf(slots, Selected(bag));
            Game1.playSound("bigSelect");
        }

        private Rectangle Slot(int i)
        {
            double angle = Math.Tau * i / slots.Length;
            return new Rectangle(X + (int)Math.Round(Math.Sin(angle) * 158) - 44,
                Y - 42 - (int)Math.Round(Math.Cos(angle) * 116) - 44, 88, 88);
        }

        private void Move(int delta)
        {
            focus = (focus + delta + slots.Length) % slots.Length;
            message = "";
        }

        private void Choose()
        {
            if (!ReferenceEquals(Game1.player.ActiveObject, bag)) { exitThisMenu(); return; }
            var kit = slots[focus];
            if (skills.GetLevel("Mining") < kit.Level) { message = $"Requires Mining {kit.Level}"; return; }
            if (CountInBag(bag, kit) == 0) { message = "Pack supplies first."; return; }
            bag.modData[Selection] = kit.Key;
            exitThisMenu();
        }

        private void Transfer(bool pack)
        {
            if (!ReferenceEquals(Game1.player.ActiveObject, bag)) { exitThisMenu(); return; }
            int n = pack ? PackGear(Game1.player, bag) : UnpackGear(Game1.player, bag, slots[focus]);
            message = pack ? n > 0 ? $"Packed {n} reinforcements." : "Nothing else fits."
                : n > 0 ? $"Moved {n} to your backpack." : CountInBag(bag, slots[focus]) == 0 ? "Pocket empty." : "Backpack full.";
            Game1.playSound(n > 0 ? "coin" : "cancel");
        }

        private Point? mouse;
        public override void performHoverAction(int x, int y)
        {
            if (mouse == new Point(x,y)) return;
            mouse = new Point(x,y);
            for (int i = 0; i < slots.Length; i++)
                if (Slot(i).Contains(x,y) && i != focus) Move(i - focus);
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (Close.Contains(x,y)) exitThisMenu();
            else if (Pack.Contains(x,y)) Transfer(true);
            else if (Take.Contains(x,y)) Transfer(false);
            else for (int i = 0; i < slots.Length; i++)
                if (Slot(i).Contains(x,y)) { focus = i; Choose(); return; }
        }

        public override void receiveRightClick(int x, int y, bool playSound = true) => exitThisMenu();
        public override void receiveScrollWheelAction(int direction) => Move(direction > 0 ? -1 : 1);
        public override void receiveKeyPress(Keys key)
        {
            switch (key)
            {
                case Keys.Left: case Keys.Up: Move(-1); break;
                case Keys.Right: case Keys.Down: Move(1); break;
                case Keys.Enter: Choose(); break;
                case Keys.P: Transfer(true); break;
                case Keys.T: Transfer(false); break;
                default: base.receiveKeyPress(key); break;
            }
        }
        public override void receiveGamePadButton(Buttons button)
        {
            switch (button)
            {
                case Buttons.DPadLeft: case Buttons.DPadUp: Move(-1); break;
                case Buttons.DPadRight: case Buttons.DPadDown: Move(1); break;
                case Buttons.A: Choose(); break;
                case Buttons.B: exitThisMenu(); break;
                case Buttons.X: Transfer(true); break;
                case Buttons.Y: Transfer(false); break;
            }
        }

        public override void draw(SpriteBatch b)
        {
            void Label(string text, int x, int y, int max, bool big = false)
            {
                var font = big ? Game1.dialogueFont : Game1.smallFont;
                var size = font.MeasureString(text);
                float scale = Math.Min(1, max / Math.Max(1, size.X));
                b.DrawString(font, text, new Vector2(x,y) - size * scale / 2, Game1.textColor, 0, Vector2.Zero, scale, SpriteEffects.None, 1);
            }
            void Panel(Rectangle r, bool lit, string text = "")
            {
                drawTextureBox(b, r.X, r.Y, r.Width, r.Height, lit ? Color.Wheat : Color.White);
                if (text != "") Label(text, r.Center.X, r.Center.Y, r.Width - 22);
            }
            void Icon(string id, Point p, int size, float alpha)
            {
                var data = ItemRegistry.GetDataOrErrorItem(id);
                b.Draw(data.GetTexture(), new Rectangle(p.X-size/2,p.Y-size/2,size,size),data.GetSourceRect(),Color.White*alpha);
            }
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0,0,Game1.uiViewport.Width,Game1.uiViewport.Height), Color.Black * .45f);
            drawTextureBox(b, X-286,Y-280,572,552,Color.White);
            Label("Miner's Satchel", X,Y-239,400,true);
            var active = Selected(bag);
            Icon(BagItem, new Point(X,Y-42),96,1);
            for (int i=0;i<slots.Length;i++)
            {
                var kit=slots[i];
                var r=Slot(i);
                int count=CountInBag(bag,kit);
                if (i==focus) b.Draw(Game1.staminaRect,new Rectangle(r.X-3,r.Y-3,94,94),new Color(34,110,81));
                Panel(r, i==focus);
                Icon(kit.Item,r.Center,56,count>0 ? 1 : .38f);
                Utility.drawTinyDigits(count,b,new Vector2(r.Right-17-Utility.getWidthOfTinyDigitString(count,3),r.Bottom-30),3,1,Color.White);
                if (kit==active && count>0)
                {
                    b.Draw(Game1.staminaRect,new Rectangle(r.X-4,r.Y-4,27,27),new Color(34,99,65));
                    for (int j=0;j<6;j++)
                        b.Draw(Game1.staminaRect,new Rectangle(r.X+1+j*3,r.Y+5+(j<2?j:4-j)*3,4,5),Color.White);
                }
            }
            var selected=slots[focus];
            Label(selected.Name + (selected==active && CountInBag(bag,selected)>0 ? "  (selected)" : ""),X,Y+145,480);
            Label(message.Length>0 ? message : $"Choose a pocket  /  {CountInBag(bag,selected)} of {Capacity}",X,Y+172,480);
            bool pad=Game1.options.gamepadControls;
            Panel(Pack,Pack.Contains(Game1.getMouseX(),Game1.getMouseY()),pad ? "X   Pack all" : "Pack all (P)");
            Panel(Take,Take.Contains(Game1.getMouseX(),Game1.getMouseY()),pad ? "Y   Take stack" : "Take stack (T)");
            Panel(Close,false,"X");
            drawMouse(b);
        }
    }
}
