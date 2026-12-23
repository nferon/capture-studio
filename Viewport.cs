using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// Original open/closed hand drawings; no external cursor asset or DLL.
static class PanHandCursors {
 public static Bitmap Draw(bool closed,int dpi){
  int side=Math.Max(32,Math.Min(96,(int)Math.Round(32*dpi/96.0)));var image=new Bitmap(side,side,PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(image))using(var path=new GraphicsPath())using(var outline=new Pen(Color.FromArgb(35,35,35),1.4f)){
   g.ScaleTransform(side/32f,side/32f);g.SmoothingMode=SmoothingMode.AntiAlias;outline.LineJoin=LineJoin.Round;
   if(closed){path.AddLines(new[]{new PointF(12,29),new PointF(11,26),new PointF(6,22),new PointF(4,18),new PointF(5,15),new PointF(8,14),new PointF(10,16),new PointF(9,11),new PointF(11,8),new PointF(14,8),new PointF(16,7),new PointF(19,8),new PointF(22,9),new PointF(25,11),new PointF(26,18),new PointF(24,24),new PointF(22,27),new PointF(22,29)});}
   else{path.AddLines(new[]{new PointF(12,29),new PointF(10,25),new PointF(4,18),new PointF(3,15),new PointF(5,13),new PointF(7,14),new PointF(10,18),new PointF(9,7),new PointF(10,4),new PointF(12,4),new PointF(14,7),new PointF(14,14),new PointF(14,4),new PointF(15,2),new PointF(17,2),new PointF(18,4),new PointF(18,14),new PointF(18,6),new PointF(20,4),new PointF(22,6),new PointF(22,16),new PointF(22,10),new PointF(24,8),new PointF(26,10),new PointF(26,20),new PointF(24,25),new PointF(23,29)});}
   path.CloseFigure();g.FillPath(Brushes.White,path);g.DrawPath(outline,path);
   if(closed){g.DrawLine(outline,14,9,14,14);g.DrawLine(outline,18,9,18,14);g.DrawLine(outline,22,10,22,15);g.DrawArc(outline,10,15,12,8,190,115);}else g.DrawArc(outline,11,18,11,7,190,130);
  }return image;
 }
 public static Cursor Create(bool closed,int dpi){using(var image=Draw(closed,dpi))using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
  int n=image.Width,maskStride=((n+31)/32)*4;writer.Write((ushort)0);writer.Write((ushort)2);writer.Write((ushort)1);writer.Write((byte)n);writer.Write((byte)n);writer.Write((byte)0);writer.Write((byte)0);writer.Write((ushort)(n/2));writer.Write((ushort)(n*18/32));writer.Write(40+n*n*4+maskStride*n);writer.Write(22);
  writer.Write(40);writer.Write(n);writer.Write(n*2);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(0);writer.Write(n*n*4+maskStride*n);writer.Write(0);writer.Write(0);writer.Write(0);writer.Write(0);
  for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++)writer.Write(image.GetPixel(x,y).ToArgb());
  for(int y=n-1;y>=0;y--){var mask=new byte[maskStride];for(int x=0;x<n;x++)if(image.GetPixel(x,y).A==0)mask[x/8]|=(byte)(0x80>>(x%8));writer.Write(mask);}writer.Flush();stream.Position=0;return new Cursor(stream);
 }}
}

public partial class Studio {
 bool fitViewport=true,panning,inertiaActive,suppressPanClick;float displayScale=1;PointF viewCenter;Button zoomReadout;Bitmap panPreview,cachedPanPreview;Bitmap panSource;string panState;
 Point panPointer;PointF panVelocity;double panSampleTime,inertiaTime;readonly Stopwatch panClock=Stopwatch.StartNew();Timer previewTimer,inertiaTimer;Cursor openPanHand,closedPanHand;int handDpi;
 double PanTime{get{return panClock.Elapsed.TotalSeconds;}}
 void UpdatePanCursor(){
  if(photo==null||!spaceHeld&&!panning){canvas.Cursor=Cursors.Default;return;}
  if(openPanHand==null||handDpi!=canvas.DeviceDpi){canvas.Cursor=Cursors.Default;if(openPanHand!=null)openPanHand.Dispose();if(closedPanHand!=null)closedPanHand.Dispose();handDpi=canvas.DeviceDpi;openPanHand=PanHandCursors.Create(false,handDpi);closedPanHand=PanHandCursors.Create(true,handDpi);}
  canvas.Cursor=panning?closedPanHand:openPanHand;
 }
 bool PanPreviewCurrent(){return photo!=null&&panSource==photo&&cachedPanPreview!=null&&panState==FeatureState();}
 void ClearPanPreview(){panPreview=null;if(cachedPanPreview!=null)cachedPanPreview.Dispose();cachedPanPreview=null;panSource=null;panState=null;}
 void PreparePanPreview(){
  if(photo==null||PanPreviewCurrent())return;
  var rect=ViewRect;float ratio=Math.Min(1,2048f/Math.Max(rect.Width,rect.Height));var next=new Bitmap(Math.Max(1,(int)(rect.Width*ratio)),Math.Max(1,(int)(rect.Height*ratio)),PixelFormat.Format32bppArgb);
  try{using(var g=Graphics.FromImage(next)){g.ScaleTransform(next.Width/(float)rect.Width,next.Height/(float)rect.Height);g.TranslateTransform(-rect.X,-rect.Y);g.SetClip(rect);DrawBackground(g);DrawMarks(g,false);}}catch{next.Dispose();throw;}
  ClearPanPreview();cachedPanPreview=next;panSource=photo;panState=FeatureState();
 }
 void SchedulePanPreview(){if(previewTimer!=null&&!previewTimer.Enabled&&!panning&&!inertiaActive&&photo!=null)previewTimer.Start();}
 float FitScale(){var r=ViewRect;return Math.Max(.01f,Math.Min((canvas.Width-48f)/Math.Max(1,r.Width),(canvas.Height-48f)/Math.Max(1,r.Height)));}
 void ResetViewport(){EndPan();ClearPanPreview();fitViewport=true;UpdateViewport();}
 void UpdateViewport(){if(photo==null){scale=1;ox=oy=0;if(zoomReadout!=null)zoomReadout.Text="—";return;}var r=ViewRect;if(fitViewport){displayScale=FitScale();viewCenter=new PointF(r.Left+r.Width/2f,r.Top+r.Height/2f);}scale=displayScale;
  float halfX=Math.Max(1,(canvas.Width-48f)/2)/scale,halfY=Math.Max(1,(canvas.Height-48f)/2)/scale;
  viewCenter.X=r.Width*scale<=canvas.Width-48?r.Left+r.Width/2f:Math.Max(r.Left+halfX,Math.Min(r.Right-halfX,viewCenter.X));
  viewCenter.Y=r.Height*scale<=canvas.Height-48?r.Top+r.Height/2f:Math.Max(r.Top+halfY,Math.Min(r.Bottom-halfY,viewCenter.Y));
  ox=canvas.Width/2f-viewCenter.X*scale;oy=canvas.Height/2f-viewCenter.Y*scale;
  if(zoomReadout!=null)zoomReadout.Text=Math.Round(scale*100)+" %";
 }
 void ZoomAt(float next,Point anchor){if(photo==null||panning||dragging||cropDragging||textTarget!=null)return;EndPan();UpdateViewport();PointF imagePoint=ImagePoint(anchor);next=Math.Max(.01f,Math.Min(16,next));fitViewport=false;displayScale=next;viewCenter=new PointF(imagePoint.X-(anchor.X-canvas.Width/2f)/next,imagePoint.Y-(anchor.Y-canvas.Height/2f)/next);UpdateViewport();canvas.Invalidate();}
 void FitImage(){EndPan();fitViewport=true;UpdateViewport();canvas.Invalidate();}
 void ZoomStep(float factor){UpdateViewport();ZoomAt(scale*factor,new Point(canvas.Width/2,canvas.Height/2));}
 void PanDown(object sender,MouseEventArgs e){
  suppressPanClick=inertiaActive&&e.Button==MouseButtons.Left&&!spaceHeld;EndPan();
  if(photo==null||(e.Button!=MouseButtons.Middle&&!(spaceHeld&&e.Button==MouseButtons.Left))||dragging||cropDragging||textTarget!=null)return;
  UpdateViewport();fitViewport=false;PreparePanPreview();panPreview=cachedPanPreview;panning=true;panButton=e.Button;panPointer=e.Location;panSampleTime=PanTime;panVelocity=PointF.Empty;UpdatePanCursor();canvas.Capture=true;
 }
 void PanTo(Point pointer,double now){
  if(!panning)return;int dx=pointer.X-panPointer.X,dy=pointer.Y-panPointer.Y;if(dx==0&&dy==0)return;double dt=Math.Max(.001,now-panSampleTime);
  float vx=(float)(-dx/dt),vy=(float)(-dy/dt);panVelocity=new PointF(panVelocity.X*.35f+vx*.65f,panVelocity.Y*.35f+vy*.65f);panPointer=pointer;panSampleTime=now;
  viewCenter=new PointF(viewCenter.X-dx/scale,viewCenter.Y-dy/scale);UpdateViewport();canvas.Invalidate();
 }
 void PanMove(object sender,MouseEventArgs e){if(panning)UpdatePanCursor();PanTo(e.Location,PanTime);}
 void EndPan(){panning=false;inertiaActive=false;if(inertiaTimer!=null)inertiaTimer.Stop();canvas.Capture=false;panPreview=null;panVelocity=PointF.Empty;UpdatePanCursor();if(!canvas.IsDisposed)canvas.Invalidate();}
 void ReleasePan(double now){
  if(!panning)return;var velocity=panVelocity;bool fling=CaptureHost.preferences.PanInertia&&now-panSampleTime<.08&&Math.Sqrt(velocity.X*velocity.X+velocity.Y*velocity.Y)>150;
  panning=false;canvas.Capture=false;UpdatePanCursor();
  if(!fling){EndPan();return;}
  float speed=(float)Math.Sqrt(velocity.X*velocity.X+velocity.Y*velocity.Y),limit=Math.Min(1,1800/speed);panVelocity=new PointF(velocity.X*limit,velocity.Y*limit);inertiaActive=true;inertiaTime=now;inertiaTimer.Start();
 }
 void AdvanceInertia(double dt){
  if(!inertiaActive)return;if(!CaptureHost.preferences.PanInertia||!PanPreviewCurrent()){EndPan();return;}
  dt=Math.Max(0,Math.Min(.05,dt));double decay=Math.Exp(-dt/.16);var before=viewCenter;viewCenter=new PointF(viewCenter.X+(float)(panVelocity.X*.16*(1-decay)/scale),viewCenter.Y+(float)(panVelocity.Y*.16*(1-decay)/scale));UpdateViewport();
  panVelocity=new PointF(Math.Abs(viewCenter.X-before.X)<.001f?0:(float)(panVelocity.X*decay),Math.Abs(viewCenter.Y-before.Y)<.001f?0:(float)(panVelocity.Y*decay));
  if(Math.Sqrt(panVelocity.X*panVelocity.X+panVelocity.Y*panVelocity.Y)<15)EndPan();else canvas.Invalidate();
 }
 void InitializeViewport(TableLayoutPanel root){
  previewTimer=new Timer(){Interval=100};previewTimer.Tick+=delegate{previewTimer.Stop();if(!panning&&!inertiaActive&&!dragging&&!cropDragging&&textTarget==null)PreparePanPreview();};
  inertiaTimer=new Timer(){Interval=16};inertiaTimer.Tick+=delegate{if(!canvas.Visible){EndPan();return;}double now=PanTime;AdvanceInertia(now-inertiaTime);inertiaTime=now;};
  Disposed+=delegate{previewTimer.Dispose();inertiaTimer.Dispose();canvas.Cursor=Cursors.Default;ClearPanPreview();if(openPanHand!=null)openPanHand.Dispose();if(closedPanHand!=null)closedPanHand.Dispose();};
  var footer=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty,Padding=Padding.Empty};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,310));root.Controls.Remove(status);root.Controls.Add(footer,0,2);footer.Controls.Add(status,0,0);
  var controls=new FlowLayoutPanel(){Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty,Padding=Padding.Empty,BackColor=BackColor};footer.Controls.Add(controls,1,0);
  controls.Controls.Add(new Label(){Text="Zoom",AutoSize=true,ForeColor=Color.SlateGray,Margin=new Padding(0,8,5,0)});
  var minus=ModernButton(controls,"−","",delegate{ZoomStep(.8f);},32,false);minus.Height=26;minus.BackColor=BackColor;tips.SetToolTip(minus,"Réduire l’affichage");
  zoomReadout=ModernButton(controls,"—","",delegate{},70,false);zoomReadout.Height=26;zoomReadout.BackColor=BackColor;var menu=new ContextMenuStrip();foreach(int percentage in new int[]{25,50,100,150,200,400,800,1600}){int value=percentage;menu.Items.Add(value+" %",null,delegate{ZoomAt(value/100f,new Point(canvas.Width/2,canvas.Height/2));});}zoomReadout.Click+=delegate{menu.Show(zoomReadout,new Point(0,zoomReadout.Height));};tips.SetToolTip(zoomReadout,"Zoom de la vue : 100 % = un pixel de l’image par pixel de l’écran. Ne change ni le grossissement de la loupe ni le PNG exporté.");
  var plus=ModernButton(controls,"+","",delegate{ZoomStep(1.25f);},32,false);plus.Height=26;plus.BackColor=BackColor;
  var fit=ModernButton(controls,"Ajuster","",FitImage,78,false);fit.Height=26;fit.BackColor=BackColor;tips.SetToolTip(fit,"Afficher la capture entière");
  canvas.MouseWheel+=delegate(object sender,MouseEventArgs e){if(e.Delta!=0){UpdateViewport();ZoomAt(scale*(float)Math.Pow(1.25,e.Delta/120.0),e.Location);}};
  canvas.MouseDown+=PanDown;canvas.MouseMove+=PanMove;canvas.MouseUp+=delegate(object sender,MouseEventArgs e){if(panning&&e.Button==panButton)ReleasePan(PanTime);suppressPanClick=false;SchedulePanPreview();};canvas.MouseCaptureChanged+=delegate{if(panning&&!canvas.Capture)EndPan();if(!canvas.Capture)duplicatePending=null;};
  canvas.MouseEnter+=delegate{if(photo!=null&&!capturing&&textTarget==null)canvas.Focus();};canvas.MouseDown+=delegate{canvas.Focus();};canvas.Resize+=delegate{UpdateViewport();};tips.SetToolTip(canvas,"Molette : zoom sous le pointeur • Espace + glisser ou clic molette maintenu : déplacer la vue • Ajuster : voir toute la capture");UpdateViewport();
 }
}
