using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

static class VideoCropMemory {
 static readonly Dictionary<IntPtr,Rectangle> frames=new Dictionary<IntPtr,Rectangle>();
 public static Rectangle Fit(Rectangle frame,Size size){if(frame.Width<8||frame.Height<8||size.Width<8||size.Height<8)return Rectangle.Empty;int w=Math.Min(frame.Width,size.Width),h=Math.Min(frame.Height,size.Height);return new Rectangle(Math.Max(0,Math.Min(size.Width-w,frame.X)),Math.Max(0,Math.Min(size.Height-h,frame.Y)),w,h);}
 public static Rectangle Recall(IntPtr window,Size size){Rectangle frame;return frames.TryGetValue(window,out frame)?Fit(frame,size):Rectangle.Empty;}
 public static void Remember(IntPtr window,Rectangle frame){if(frames.Count>=32&&!frames.ContainsKey(window))frames.Clear();frames[window]=frame;}
}
sealed class VideoCropCanvas:Control {
 readonly Bitmap image;Rectangle selection,original;PointF anchor;int handle=-2;bool dragging,moved;
 public Rectangle Selection {get{return selection;}}
 public event EventHandler SelectionChanged;
 public VideoCropCanvas(Bitmap source,Rectangle initial){image=source;selection=VideoCropMemory.Fit(initial,image.Size);DoubleBuffered=true;TabStop=true;BackColor=StudioTheme.Canvas;Resize+=delegate{Invalidate();};}
 public void ClearSelection(){selection=Rectangle.Empty;Notify();}
 void Notify(){Invalidate();if(SelectionChanged!=null)SelectionChanged(this,EventArgs.Empty);}
 RectangleF Display(){return OcrSelectionCanvas.ImageDisplayBounds(image.Size,ClientSize);}
 PointF ImagePoint(Point point){return OcrSelectionCanvas.ImagePosition(point,image.Size,Display());}
 PointF[] Handles(){return new[]{new PointF(selection.Left,selection.Top),new PointF(selection.Left+selection.Width/2f,selection.Top),new PointF(selection.Right,selection.Top),new PointF(selection.Right,selection.Top+selection.Height/2f),new PointF(selection.Right,selection.Bottom),new PointF(selection.Left+selection.Width/2f,selection.Bottom),new PointF(selection.Left,selection.Bottom),new PointF(selection.Left,selection.Top+selection.Height/2f)};}
 int Hit(PointF point){if(selection.IsEmpty)return -2;float tolerance=9*image.Width/Display().Width;var handles=Handles();for(int i=0;i<handles.Length;i++)if(Math.Abs(point.X-handles[i].X)<=tolerance&&Math.Abs(point.Y-handles[i].Y)<=tolerance)return i;return selection.Contains(Point.Round(point))?-1:-2;}
 static Cursor HandleCursor(int hit){return hit==0||hit==4?Cursors.SizeNWSE:hit==2||hit==6?Cursors.SizeNESW:hit==1||hit==5?Cursors.SizeNS:hit==3||hit==7?Cursors.SizeWE:hit==-1?Cursors.SizeAll:Cursors.Cross;}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||!Display().Contains(e.Location))return;Focus();anchor=ImagePoint(e.Location);original=selection;handle=Hit(anchor);dragging=true;moved=false;Capture=true;}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);var point=ImagePoint(e.Location);if(!dragging){Cursor=HandleCursor(Hit(point));return;}float scale=Display().Width/image.Width;int dx=(int)Math.Round(point.X-anchor.X),dy=(int)Math.Round(point.Y-anchor.Y);if(!moved&&Math.Abs(dx)*scale<3&&Math.Abs(dy)*scale<3)return;moved=true;
  if(handle==-2){selection=OcrSelectionCanvas.SelectionBounds(anchor,point,image.Size);}
  else if(handle==-1){selection=new Rectangle(Math.Max(0,Math.Min(image.Width-original.Width,original.X+dx)),Math.Max(0,Math.Min(image.Height-original.Height,original.Y+dy)),original.Width,original.Height);}
  else{int l=original.Left,t=original.Top,r=original.Right,b=original.Bottom;if(handle==0||handle==6||handle==7)l=Math.Max(0,Math.Min(r-8,original.Left+dx));if(handle==0||handle==1||handle==2)t=Math.Max(0,Math.Min(b-8,original.Top+dy));if(handle==2||handle==3||handle==4)r=Math.Max(l+8,Math.Min(image.Width,original.Right+dx));if(handle==4||handle==5||handle==6)b=Math.Max(t+8,Math.Min(image.Height,original.Bottom+dy));selection=Rectangle.FromLTRB(l,t,r,b);}Notify();
 }
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left){dragging=false;Capture=false;Notify();}}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)dragging=false;}
 protected override bool IsInputKey(Keys keys){var key=keys&Keys.KeyCode;return key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down||base.IsInputKey(keys);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(selection.IsEmpty)return;int step=e.Shift?10:1;int dx=e.KeyCode==Keys.Left?-step:e.KeyCode==Keys.Right?step:0,dy=e.KeyCode==Keys.Up?-step:e.KeyCode==Keys.Down?step:0;if(dx==0&&dy==0)return;selection.X=Math.Max(0,Math.Min(image.Width-selection.Width,selection.X+dx));selection.Y=Math.Max(0,Math.Min(image.Height-selection.Height,selection.Y+dy));Notify();e.SuppressKeyPress=true;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;var display=Display();g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(image,display);if(selection.IsEmpty)return;float scale=display.Width/image.Width;var rect=new RectangleF(display.X+selection.X*scale,display.Y+selection.Y*scale,selection.Width*scale,selection.Height*scale);using(var shade=new Region(display)){shade.Exclude(rect);using(var brush=new SolidBrush(Color.FromArgb(120,0,0,0)))g.FillRegion(brush,shade);}using(var pen=new Pen(Color.FromArgb(115,87,255),2))g.DrawRectangle(pen,rect.X,rect.Y,rect.Width,rect.Height);foreach(var h in Handles()){float x=display.X+h.X*scale,y=display.Y+h.Y*scale;g.FillRectangle(Brushes.White,x-5,y-5,10,10);using(var pen=new Pen(Color.FromArgb(115,87,255),1.5f))g.DrawRectangle(pen,x-5,y-5,10,10);}}
}
sealed class VideoWindowCropDialog:Form {
 readonly VideoCropCanvas viewer;
 public Rectangle Selection {get{return viewer.Selection;}}
 public VideoWindowCropDialog(Bitmap image,Icon icon):this(image,icon,Rectangle.Empty){}
 public VideoWindowCropDialog(Bitmap image,Icon icon,Rectangle initial){
  Text="Cadrer la fenêtre à filmer";Icon=icon;Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;BackColor=StudioTheme.Background;ForeColor=StudioTheme.Text;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;Size=new Size(Math.Min(1100,area.Width-32),Math.Min(800,area.Height-32));MinimumSize=new Size(600,420);
  var layout=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(14)};layout.RowStyles.Add(new RowStyle(SizeType.Absolute,64));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,58));Controls.Add(layout);
  layout.Controls.Add(new Label(){Text="Déplacez le cadre par l’intérieur, ajustez ses coins ou ses bords.\nFlèches : déplacer de 1 pixel · Maj+flèches : 10 pixels · Glisser à l’extérieur : nouveau cadre.",Dock=DockStyle.Fill},0,0);
  viewer=new VideoCropCanvas(image,initial){Dock=DockStyle.Fill};layout.Controls.Add(viewer,0,1);
  var footer=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,10,0,0)};layout.Controls.Add(footer,0,2);
  var cancel=new StudioButton(){Text="Annuler",Width=110,Height=36,DialogResult=DialogResult.Cancel};var apply=new StudioButton(){Text="Utiliser ce cadre",Width=180,Height=36,Enabled=!viewer.Selection.IsEmpty};var reset=new StudioButton(){Text="Retracer",Width=115,Height=36};foreach(var button in new[]{cancel,apply,reset}){button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;footer.Controls.Add(button);}apply.BackColor=Color.FromArgb(115,87,255);apply.ForeColor=Color.White;CancelButton=cancel;AcceptButton=apply;
  reset.Click+=delegate{viewer.ClearSelection();};viewer.SelectionChanged+=delegate{apply.Enabled=viewer.Selection.Width>=8&&viewer.Selection.Height>=8;};apply.Click+=delegate{if(apply.Enabled){DialogResult=DialogResult.OK;Close();}};
 }
}
