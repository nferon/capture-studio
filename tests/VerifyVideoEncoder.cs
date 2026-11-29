using System;using System.Drawing;using System.IO;
class VerifyVideoEncoder {
 [STAThread]static void Main(){string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-video.mp4");using(var w=new Mp4VideoWriter(path,640,360,20))using(var b=new Bitmap(640,360,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){for(int i=0;i<40;i++){using(var g=Graphics.FromImage(b)){g.Clear(Color.Navy);g.FillRectangle(Brushes.Red,0,0,640,60);g.FillEllipse(Brushes.Yellow,50+i*8,150,40,40);g.DrawString("LOCAL SYNTHETIC TEST",SystemFonts.DefaultFont,Brushes.White,180,100);}w.AddFrame(b,500000);}w.Finish();}if(new FileInfo(path).Length<1000)throw new Exception("MP4 vide");Console.WriteLine("PASS: encodeur MP4 Windows, 40 images synthetiques.");}
}
