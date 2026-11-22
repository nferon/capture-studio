using System;
using System.Drawing;
using System.Windows.Forms;
public partial class Studio {
 Mark duplicatePending;Point duplicateStart;
 bool BeginAltDuplicate(PointF point,Point screenPoint,Keys modifiers){
  if((modifiers&Keys.Alt)==0||(modifiers&Keys.Control)!=0)return false;
  Mark hit=null;for(int i=marks.Count-1;i>=0;i--)if(HitMark(marks[i],point)){hit=marks[i];break;}
  if(hit==null)return false;
  selected=hit;selection.Clear();selection.Add(hit);duplicatePending=hit;duplicateStart=screenPoint;last=point;handle=0;dragging=false;tool.SelectedIndex=0;canvas.Capture=true;RefreshSelection();canvas.Invalidate();return true;
 }
 bool ContinueAltDuplicate(Point location){
  if(duplicatePending==null)return false;
  if(Math.Abs(location.X-duplicateStart.X)<4&&Math.Abs(location.Y-duplicateStart.Y)<4)return true;
  var original=duplicatePending;duplicatePending=null;Checkpoint();var copy=original.Copy();marks.Add(copy);selected=copy;selection.Clear();selection.Add(copy);Renumber();handle=0;dragging=true;RefreshSelection();status.Text="Copie créée • Glissez pour la placer • Ctrl+Z pour annuler";return false;
 }
}
