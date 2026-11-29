using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Automation;

public class VideoTarget {
 public IntPtr Window;public Rectangle Region;public bool ChromePage,FixedRegion;
 public static Rectangle FindChromePage(IntPtr window){
  if(!IsChrome(window))throw new InvalidOperationException("La fenêtre Chrome choisie n’est plus disponible.");
  var root=AutomationElement.FromHandle(window);var elements=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));Rectangle best=Rectangle.Empty;var bounds=WindowCapture.BoundsFor(window);
  foreach(AutomationElement element in elements){var current=element.Current;if(current.IsOffscreen)continue;var r=current.BoundingRectangle;if(r.IsEmpty)continue;var candidate=Rectangle.FromLTRB((int)Math.Ceiling(r.Left),(int)Math.Ceiling(r.Top),(int)Math.Floor(r.Right),(int)Math.Floor(r.Bottom));if(candidate.Width<100||candidate.Height<80||!bounds.Contains(candidate))continue;if((long)candidate.Width*candidate.Height>(long)best.Width*best.Height)best=candidate;}
  if(best.IsEmpty)throw new InvalidOperationException("Chrome ne fournit pas les limites de la page. Utilisez Zone manuelle, sans inclure les barres.");return best;
 }
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr window,uint flag);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point point);
 public static bool IsChrome(IntPtr window){try{uint id;GetWindowThreadProcessId(window,out id);return Process.GetProcessById((int)id).ProcessName.Equals("chrome",StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 public virtual Rectangle Resolve(){
  Rectangle r=FixedRegion?Region:ChromePage?FindChromePage(Window):WindowCapture.BoundsFor(Window);
  if(Window!=IntPtr.Zero&&GetForegroundWindow()!=Window)throw new InvalidOperationException("En attente : remettez la fenêtre choisie au premier plan.");
  if(!System.Windows.Forms.SystemInformation.VirtualScreen.Contains(r))throw new InvalidOperationException("En attente : la zone doit rester entièrement sur les écrans.");
  if(Window!=IntPtr.Zero){for(int y=0;y<3;y++)for(int x=0;x<3;x++){var point=new Point(r.Left+2+(r.Width-5)*x/2,r.Top+2+(r.Height-5)*y/2);if(GetAncestor(WindowFromPoint(point),2)!=Window)throw new InvalidOperationException("En attente : une autre fenêtre masque la zone.");}}
  if((long)r.Width*r.Height>64000000)throw new InvalidOperationException("Zone trop grande : choisissez une fenêtre ou une zone plus petite.");
  if(r.Width<8||r.Height<8)throw new InvalidOperationException("Zone trop petite.");return r;
 }
 public override string ToString(){return ChromePage?"Contenu de Chrome":FixedRegion?"Zone manuelle":"Fenêtre";}
}

public sealed class TutorialPointer:IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct CursorInfo {public int Size,Flags;public IntPtr Cursor;public Point Position;}
 [StructLayout(LayoutKind.Sequential)]struct IconInfo {public bool Icon;public int X,Y;public IntPtr Mask,Color;}
 [StructLayout(LayoutKind.Sequential)]struct MouseData {public Point Point;public uint MouseDataValue,Flags,Time;public UIntPtr Extra;}
 delegate IntPtr HookProc(int code,IntPtr message,IntPtr data);
 [DllImport("user32.dll")]static extern bool GetCursorInfo(ref CursorInfo info);
 [DllImport("user32.dll")]static extern bool GetIconInfo(IntPtr icon,out IconInfo info);
 [DllImport("user32.dll")]static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int width,int height,int step,IntPtr brush,int flags);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("user32.dll")]static extern IntPtr SetWindowsHookEx(int type,HookProc callback,IntPtr module,uint thread);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
 IntPtr hook;readonly HookProc callback;readonly object gate=new object();Point click;long clickAt;bool right;
 public TutorialPointer(){callback=Observe;hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);if(hook==IntPtr.Zero)throw new InvalidOperationException("Les effets de clic ne sont pas disponibles dans cette session Windows.");}
 IntPtr Observe(int code,IntPtr message,IntPtr data){if(code>=0&&(message.ToInt32()==0x201||message.ToInt32()==0x204)){var mouse=(MouseData)Marshal.PtrToStructure(data,typeof(MouseData));lock(gate){click=mouse.Point;clickAt=Stopwatch.GetTimestamp();right=message.ToInt32()==0x204;}}return CallNextHookEx(hook,code,message,data);}
 public void Paint(Graphics g,Rectangle region,float scale,PointF origin,bool cursor,bool halo,bool effects,int size,Color color,bool nativeCursor){
  var info=new CursorInfo(){Size=Marshal.SizeOf(typeof(CursorInfo))};if(!GetCursorInfo(ref info)||info.Flags!=1||!region.Contains(info.Position))return;
  float x=origin.X+(info.Position.X-region.X)*scale,y=origin.Y+(info.Position.Y-region.Y)*scale;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  if(halo)using(var brush=new SolidBrush(Color.FromArgb(65,color)))g.FillEllipse(brush,x-size/2f,y-size/2f,size,size);
  Point last;long timestamp;bool rightButton;lock(gate){last=click;timestamp=clickAt;rightButton=right;}
  double age=(Stopwatch.GetTimestamp()-timestamp)/(double)Stopwatch.Frequency;
  if(effects&&timestamp!=0&&age>=0&&age<.65&&region.Contains(last))DrawClick(g,new PointF(origin.X+(last.X-region.X)*scale,origin.Y+(last.Y-region.Y)*scale),(float)age,size,rightButton?Color.Orange:color);
  if(cursor&&!nativeCursor)DrawTutorialCursor(g,new PointF(x,y),Math.Max(20,size*.6f),color);
  if(cursor&&nativeCursor){IconInfo icon;if(GetIconInfo(info.Cursor,out icon)){try{IntPtr dc=g.GetHdc();try{DrawIconEx(dc,(int)(x-icon.X*scale),(int)(y-icon.Y*scale),info.Cursor,Math.Max(16,(int)(32*scale)),Math.Max(16,(int)(32*scale)),0,IntPtr.Zero,3);}finally{g.ReleaseHdc(dc);}}finally{if(icon.Mask!=IntPtr.Zero)DeleteObject(icon.Mask);if(icon.Color!=IntPtr.Zero)DeleteObject(icon.Color);}}}
 }
 public static void DrawTutorialCursor(Graphics g,PointF point,float size,Color color){using(var path=new GraphicsPath()){float x=point.X,y=point.Y;path.AddPolygon(new PointF[]{new PointF(x,y),new PointF(x+size*.12f,y+size),new PointF(x+size*.38f,y+size*.68f),new PointF(x+size*.7f,y+size*.66f)});using(var fill=new SolidBrush(color))using(var line=new Pen(Color.White,2.5f)){line.LineJoin=LineJoin.Round;g.FillPath(fill,path);g.DrawPath(line,path);}}}
 public static void DrawClick(Graphics g,PointF point,float age,int size,Color color){float diameter=size*(.65f+age*1.5f);using(var pen=new Pen(Color.FromArgb(Math.Max(0,(int)(240*(1-age/.65f))),color),3))g.DrawEllipse(pen,point.X-diameter/2,point.Y-diameter/2,diameter,diameter);}
 public void Dispose(){if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}GC.KeepAlive(callback);}
}
