using System;using System.IO;using System.Linq;using System.Reflection;using System.Drawing;using System.Windows.Forms;using System.Collections.Generic;
class VerifyShareApplications {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string name,params object[] args){return typeof(Studio).GetMethod(name,flags).Invoke(s,args);}
 static object Get(Studio s,string name){return typeof(Studio).GetField(name,flags).GetValue(s);}
 static IEnumerable<Control> Children(Control root){foreach(Control c in root.Controls){yield return c;foreach(var nested in Children(c))yield return nested;}}
 [STAThread]static void Main(){
  string directory=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-share-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"preferences.json"),"{\"ShareFavorites\":[\"Discord\"],\"CheckUpdates\":false}");
  if(!ShareApplications.ValidAppId("Sample.App_123!App")||ShareApplications.ValidAppId("bad\" & command")||ShareApplications.ValidAppId("https://example.com"))throw new Exception("Identifiant non validé");
  var file=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;if(!ShareApplications.ValidFile(file)||ShareApplications.ValidFile(file+" --argument"))throw new Exception("Chemin non validé");
  var launch=ShareApplications.Launch(new ShareDestination(){AppId="Sample.App_123!App"});if(launch.FileName!="explorer.exe"||launch.Arguments!="\"shell:AppsFolder\\Sample.App_123!App\"")throw new Exception("Destination de lancement incorrecte");
  try{ShareApplications.Launch(new ShareDestination(){AppId="bad\" & command"});throw new Exception("Lancement invalide accepté");}catch(InvalidOperationException){}
  using(var studio=new Studio()){
   typeof(Studio).GetField("suppressRecovery",flags).SetValue(studio,true);Call(studio,"InitializePersistence",directory);var preferences=(StudioPreferences)Get(studio,"preferences");if(!preferences.ShareFavorites.SequenceEqual(new[]{"Discord","ChatGPT"}))throw new Exception("Migration des favoris incorrecte");
   preferences.ShareApplications=new[]{new ShareDestination(){Id="custom-test",Name="Application de démonstration",Path=file}};preferences.ShareFavorites=new[]{"Discord","WhatsApp","ChatGPT","custom-test"};
   using(var panel=(Control)Call(studio,"CreateSharePanel",new Action(delegate{}))){if(Children(panel).Count(c=>c.GetType().Name=="ShareAppTile")!=4)throw new Exception("Favoris masqués");using(var image=new Bitmap(panel.Width,panel.Height)){panel.DrawToBitmap(image,new Rectangle(Point.Empty,panel.Size));image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-partage-applications.png"));}}
   using(var dialog=(Form)Call(studio,"CreateShareFavoritesDialog")){dialog.ShowInTaskbar=false;dialog.Show();Application.DoEvents();var list=Children(dialog).OfType<CheckedListBox>().Single();if(list.Items.Count!=4)throw new Exception("Liste incorrecte");list.SetItemChecked(2,false);Children(dialog).OfType<Button>().Single(b=>b.Text=="Enregistrer").PerformClick();}
   if(preferences.ShareFavorites.Contains("ChatGPT")||preferences.ShareApplications.Length!=1)throw new Exception("Choix non conservé");
  }
  using(var studio=new Studio()){typeof(Studio).GetField("suppressRecovery",flags).SetValue(studio,true);Call(studio,"InitializePersistence",directory);var prefs=(StudioPreferences)Get(studio,"preferences");if(prefs.ShareFavorites.Contains("ChatGPT")||prefs.ShareApplications.Length!=1||prefs.ShareApplications[0].Name!="Application de démonstration")throw new Exception("Préférences non restaurées");}
  Console.WriteLine("PASS: favoris ChatGPT, migration sans retrait des choix, applications personnalisées, sauvegarde/relecture, masquage conservé, destinations validées et aucun lancement réel.");
 }
}
