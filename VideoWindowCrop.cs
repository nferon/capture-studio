using System;
using System.Drawing;
using System.Windows.Forms;

sealed class VideoWindowCropDialog:Form {
 readonly OcrSelectionCanvas viewer;
 public Rectangle Selection {get{return viewer.Selection;}}
 public VideoWindowCropDialog(Bitmap image,Icon icon){
  Text="Cadrer la fenêtre à filmer";Icon=icon;Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;BackColor=StudioTheme.Background;ForeColor=StudioTheme.Text;
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;Size=new Size(Math.Min(1100,area.Width-32),Math.Min(800,area.Height-32));MinimumSize=new Size(600,420);
  var layout=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(14)};layout.RowStyles.Add(new RowStyle(SizeType.Absolute,64));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,58));Controls.Add(layout);
  layout.Controls.Add(new Label(){Text="Tracez la partie à garder dans la vidéo.\nPour Chrome, commencez sous les favoris et excluez les barres que vous ne voulez pas montrer.",Dock=DockStyle.Fill},0,0);
  viewer=new OcrSelectionCanvas(image){Dock=DockStyle.Fill};layout.Controls.Add(viewer,0,1);
  var footer=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,10,0,0)};layout.Controls.Add(footer,0,2);
  var cancel=new StudioButton(){Text="Annuler",Width=110,Height=36,DialogResult=DialogResult.Cancel};var apply=new StudioButton(){Text="Utiliser ce cadre",Width=180,Height=36,Enabled=false};foreach(var button in new[]{cancel,apply}){button.FlatStyle=FlatStyle.Flat;button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;button.FlatAppearance.BorderColor=StudioTheme.Track;footer.Controls.Add(button);}apply.BackColor=Color.FromArgb(115,87,255);apply.ForeColor=Color.White;CancelButton=cancel;AcceptButton=apply;
  viewer.SelectionChanged+=delegate{apply.Enabled=viewer.Selection.Width>=8&&viewer.Selection.Height>=8;};apply.Click+=delegate{if(apply.Enabled){DialogResult=DialogResult.OK;Close();}};
 }
}
