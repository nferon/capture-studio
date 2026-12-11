using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

sealed class StudioComboBox:ComboBox {
 public StudioComboBox(){DrawMode=DrawMode.OwnerDrawFixed;FlatStyle=FlatStyle.Flat;}
 protected override void OnDrawItem(DrawItemEventArgs e){bool selected=(e.State&DrawItemState.Selected)!=0;using(var brush=new SolidBrush(selected?StudioTheme.Active:StudioTheme.Surface))e.Graphics.FillRectangle(brush,e.Bounds);string text=e.Index>=0?GetItemText(Items[e.Index]):Text;TextRenderer.DrawText(e.Graphics,text,Font,e.Bounds,Enabled?StudioTheme.Text:StudioTheme.Secondary,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();base.OnDrawItem(e);}
 protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0xF&&DropDownStyle==ComboBoxStyle.DropDownList&&IsHandleCreated){using(var g=Graphics.FromHwnd(Handle)){var arrow=new Rectangle(Width-SystemInformation.VerticalScrollBarWidth-1,1,SystemInformation.VerticalScrollBarWidth,Height-2);using(var brush=new SolidBrush(StudioTheme.Surface))g.FillRectangle(brush,arrow);int x=arrow.Left+arrow.Width/2,y=arrow.Top+arrow.Height/2;using(var brush=new SolidBrush(Enabled?StudioTheme.Text:StudioTheme.Secondary))g.FillPolygon(brush,new[]{new Point(x-4,y-2),new Point(x+4,y-2),new Point(x,y+2)});using(var pen=new Pen(StudioTheme.Track))g.DrawRectangle(pen,0,0,Width-1,Height-1);}}}
}
static class StudioTheme {
 public static bool Dark;
 public static Color Surface {get{return Dark?Color.FromArgb(46,46,46):Color.FromArgb(251,251,251);}}
 public static Color Background {get{return Dark?Color.FromArgb(30,30,30):Color.FromArgb(242,242,242);}}
 public static Color Canvas {get{return Dark?Color.FromArgb(24,24,24):Color.FromArgb(228,228,228);}}
 public static Color Text {get{return Dark?Color.FromArgb(235,235,235):Color.FromArgb(40,40,40);}}
 public static Color Secondary {get{return Dark?Color.FromArgb(184,184,184):Color.FromArgb(93,93,93);}}
 public static Color Hover {get{return Dark?Color.FromArgb(60,60,60):Color.FromArgb(234,234,234);}}
 public static Color Active {get{return Dark?Color.FromArgb(69,53,111):Color.FromArgb(238,233,255);}}
 public static Color AccentText {get{return Dark?Color.FromArgb(201,185,255):Color.FromArgb(104,73,219);}}
 public static Color Track {get{return Dark?Color.FromArgb(78,78,78):Color.FromArgb(219,219,219);}}
}
public partial class Studio {
 Dictionary<Control,Color> themeOriginalBack=new Dictionary<Control,Color>(),themeOriginalFore=new Dictionary<Control,Color>();
 [DllImport("dwmapi.dll",EntryPoint="DwmSetWindowAttribute")]static extern int SetDarkTitlebar(IntPtr window,int attribute,ref int value,int size);
 void ApplyWindowsTheme(){
  bool dark=preferences.Theme=="Sombre";if(preferences.Theme!="Clair"&&preferences.Theme!="Sombre")try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))dark=key!=null&&Convert.ToInt32(key.GetValue("AppsUseLightTheme",1))==0;}catch{}
  if(SystemInformation.HighContrast)dark=false;StudioTheme.Dark=dark;ThemeControl(this);canvas.BackColor=StudioTheme.Canvas;BackColor=StudioTheme.Background;try{int value=dark?1:0;SetDarkTitlebar(Handle,20,ref value,4);}catch{}Invalidate(true);
 }
 void ForgetThemeTree(Control control){foreach(Control child in control.Controls)ForgetThemeTree(child);themeOriginalBack.Remove(control);themeOriginalFore.Remove(control);}
 void ThemeControl(Control control){
  if(!themeOriginalBack.ContainsKey(control)){themeOriginalBack[control]=control.BackColor;themeOriginalFore[control]=control.ForeColor;}Color original=themeOriginalBack[control];bool swatch=control is StudioButton&&control.Text.Length==0;
  if(!swatch){if(original.ToArgb()==Color.White.ToArgb()||original.ToArgb()==Color.FromArgb(251,251,251).ToArgb()||original.ToArgb()==Color.FromArgb(46,46,46).ToArgb()||original.ToArgb()==Color.FromArgb(39,42,53).ToArgb())control.BackColor=StudioTheme.Surface;else if(original.ToArgb()==Color.FromArgb(242,242,242).ToArgb()||original.ToArgb()==Color.FromArgb(30,30,30).ToArgb()||original.ToArgb()==Color.FromArgb(244,245,249).ToArgb()||original.ToArgb()==Color.FromArgb(27,30,39).ToArgb())control.BackColor=StudioTheme.Background;else if(original.ToArgb()==Color.FromArgb(228,228,228).ToArgb()||original.ToArgb()==Color.FromArgb(24,24,24).ToArgb()||original.ToArgb()==Color.FromArgb(239,241,246).ToArgb()||original.ToArgb()==Color.FromArgb(21,24,32).ToArgb())control.BackColor=StudioTheme.Canvas;
   control.ForeColor=control.Font.Bold?StudioTheme.Text:StudioTheme.Secondary;
   if(control is ComboBox||control is TextBoxBase){control.BackColor=StudioTheme.Surface;control.ForeColor=StudioTheme.Text;}
  }
  foreach(Control child in control.Controls)ThemeControl(child);control.Invalidate();
 }
}
