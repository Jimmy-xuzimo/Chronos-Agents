using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class GlassButton : Button {
 bool hover;
 public bool Primary;
 public AgentSkin Skin;
 public GlassButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;MinimumSize=new Size(0,Convert.ToInt32(DesktopDesign.Value("buttonHeight")));Cursor=Cursors.Hand;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  var rect=new Rectangle(1,1,Width-3,Height-3);if(rect.Width<5||rect.Height<5)return;
  if(Skin==null)return;
  Color fill=Primary?Skin.Accent:Skin.Surface;
  if(hover)fill=AgentSkin.Blend(fill,Primary?Skin.Ink:Skin.Accent,.12f);
  if(!Enabled)fill=AgentSkin.Blend(Skin.Surface,Skin.Background,.45f);
  var foreground=!Enabled?Skin.Muted:Primary?(Skin.Dark?Skin.Background:Color.White):Skin.Ink;
  using(var path=AgentSkin.Round(rect,Skin.ControlRadius))using(var brush=new SolidBrush(fill))using(var border=new Pen(Skin.Line)){
   e.Graphics.FillPath(brush,path);e.Graphics.DrawPath(border,path);
  }
  TextRenderer.DrawText(e.Graphics,Text,Font,rect,foreground,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,new Rectangle(5,5,Math.Max(0,Width-10),Math.Max(0,Height-10)));
 }
}
