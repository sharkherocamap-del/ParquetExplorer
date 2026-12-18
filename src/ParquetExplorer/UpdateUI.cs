using System.Windows;
using System.Windows.Threading;
namespace ParquetExplorer;

public partial class MainWindow {
 UpdatePreferences updatePrefs=UpdatePreferences.Load();
 UpdateRelease? latestRelease;
 UpdateWindow? updateWindow;
 readonly CancellationTokenSource updateLifetime=new();
 readonly DispatcherTimer updateTimer=new(){Interval=TimeSpan.FromMinutes(5)};
 DateTimeOffset nextUpdateCheck=DateTimeOffset.MinValue;
 bool updateChecking,updateClosing;
 string updateStatus="ready",updateError="";
 string UT(string vi,string en)=>updatePrefs.Vietnamese?vi:en;
 void InitUpdates(){
  UpdateSubtitle.Text="DUCKDB  /  LOCAL DATA WORKBENCH  /  WPF "+GitHubUpdates.Installed.ToString(3);
  Title="Parquet Explorer "+GitHubUpdates.Installed.ToString(3)+" · WPF";
  RefreshUpdateUI();
  Loaded+=async (_,_)=>{updateTimer.Start();if(updatePrefs.Automatic)await CheckUpdates(false);};
  updateTimer.Tick+=async (_,_)=>{
   if(updatePrefs.Automatic&&!updateChecking&&DateTimeOffset.UtcNow>=nextUpdateCheck)await CheckUpdates(false);
  };
  Closed+=(_,_)=>{updateClosing=true;updateTimer.Stop();updateLifetime.Cancel();updateLifetime.Dispose();};
 }
 void UpdatesClick(object sender,RoutedEventArgs e){
  ShowUpdateWindow();if(!updateChecking)_=CheckUpdates(true);
 }
 void ShowUpdateWindow(){
  if(updateClosing)return;
  if(updateWindow==null){
   var w=new UpdateWindow(updatePrefs,()=>{_=CheckUpdates(true);},SnoozeUpdate,SkipUpdate,SaveUpdatePrefs){Owner=this};
   updateWindow=w;w.Closed+=(_,_)=>{if(ReferenceEquals(updateWindow,w))updateWindow=null;};
   RefreshUpdateUI();w.Show();
  }else updateWindow.Activate();
 }
 bool SaveUpdatePrefs(UpdatePreferences proposed){
  try{
   bool wasAutomatic=updatePrefs.Automatic;
   proposed.Save();updatePrefs=proposed;
   if(!wasAutomatic&&proposed.Automatic)nextUpdateCheck=DateTimeOffset.MinValue;
   RefreshUpdateUI();return true;
  }catch(Exception ex){
   MessageBox.Show((Window?)updateWindow??this,UT("Không lưu được tùy chọn cập nhật.\n","Unable to save update preferences.\n")+ex.Message,"Parquet Explorer",MessageBoxButton.OK,MessageBoxImage.Warning);
   return false;
  }
 }
 void SnoozeUpdate(){
  if(latestRelease==null)return;
  if(SaveUpdatePrefs(updatePrefs with{SnoozeTag=latestRelease.Tag,SnoozeUntil=DateTimeOffset.UtcNow.AddHours(24),SkipTag=updatePrefs.SkipTag==latestRelease.Tag?"":updatePrefs.SkipTag}))updateWindow?.Close();
 }
 void SkipUpdate(){
  if(latestRelease==null)return;
  if(SaveUpdatePrefs(updatePrefs with{SkipTag=latestRelease.Tag}))updateWindow?.Close();
 }
 void RefreshUpdateUI(){
  bool notify=latestRelease!=null&&updatePrefs.ShouldNotify(latestRelease,GitHubUpdates.Installed,DateTimeOffset.UtcNow);
  UpdateButton.Content=notify?UT("Có bản mới!","Update available!"):UT("Cập nhật","Updates");
  UpdateButton.ToolTip=notify?UT("Có phiên bản mới: ","New version: ")+latestRelease!.Tag:
   updateChecking?UT("Đang kiểm tra GitHub…","Checking GitHub…"):UT("Kiểm tra và cấu hình cập nhật","Check and configure updates");
  UpdateButton.FontWeight=notify?FontWeights.Bold:FontWeights.Normal;
  updateWindow?.SetState(updatePrefs,latestRelease,updateChecking,updateStatus,updateError);
 }
 async Task CheckUpdates(bool manual){
  if(updateChecking||updateClosing||(!manual&&!updatePrefs.Automatic))return;
  updateChecking=true;updateError="";
  var now=DateTimeOffset.UtcNow;nextUpdateCheck=now.AddHours(24);
  // If a daily check happens slightly before a snooze expires, check again at expiry
  // rather than postponing the requested reminder for another full day.
  if(updatePrefs.SnoozeUntil is DateTimeOffset due&&due>now&&due<nextUpdateCheck)nextUpdateCheck=due;
  RefreshUpdateUI();
  try{
   // Avoid blocking the UI or the DuckDB worker.
   var token=updateLifetime.Token;
   latestRelease=await Task.Run(()=>GitHubUpdates.CheckAsync(token));
   updateStatus=latestRelease==null?"none":"ok";
  }catch(OperationCanceledException) when(updateClosing){return;}
  catch(Exception ex){
   latestRelease=null;updateStatus="error";
   updateError=ex is OperationCanceledException?UT("Hết thời gian chờ (15 giây).","Request timed out (15 seconds)."):ex.Message;
  }finally{updateChecking=false;if(!updateClosing)RefreshUpdateUI();}
  if(updateClosing||manual||latestRelease==null||updateWindow!=null)return;
  // Use a non-modal window only when the application is active and idle.
  // During heavy work or when minimized, the header button is the notification.
  if(updatePrefs.ShouldNotify(latestRelease,GitHubUpdates.Installed,DateTimeOffset.UtcNow)&&!busy&&IsActive&&WindowState!=WindowState.Minimized)ShowUpdateWindow();
 }
}
