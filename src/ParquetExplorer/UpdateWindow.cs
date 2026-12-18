using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace ParquetExplorer;

internal sealed class UpdateWindow:Window {
 readonly Action check, later, skip;
 readonly Func<UpdatePreferences,bool> save;
 readonly CheckBox automatic=new();
 readonly ComboBox language=new();
 readonly TextBlock heading=new(){FontSize=23,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
 readonly TextBlock versions=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)};
 readonly TextBlock state=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)};
 readonly TextBlock asset=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)};
 readonly TextBlock noteLabel=new(){FontWeight=FontWeights.SemiBold};
 readonly TextBlock instructions=new(){TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,Margin=new Thickness(0,5,0,5)};
 readonly TextBox notes=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalContentAlignment=VerticalAlignment.Top,AcceptsReturn=true};
 readonly Button checkButton=new(), laterButton=new(),skipButton=new(),downloadButton=new(),pageButton=new(),closeButton=new();
 UpdatePreferences prefs;UpdateRelease? release;bool checking,rendering;string status="ready",detail="";
 string T(string vi,string en)=>prefs.Vietnamese?vi:en;
 public UpdateWindow(UpdatePreferences prefs,Action check,Action later,Action skip,Func<UpdatePreferences,bool> save){
  this.prefs=prefs;this.check=check;this.later=later;this.skip=skip;this.save=save;
  Width=690;Height=590;MinWidth=490;MinHeight=490;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
  var root=new DockPanel{Margin=new Thickness(18)};Content=root;
  var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  var options=new WrapPanel{Margin=new Thickness(0,0,0,8)};top.Children.Add(options);
  automatic.Margin=new Thickness(3,6,12,3);automatic.VerticalContentAlignment=VerticalAlignment.Center;options.Children.Add(automatic);
  language.ItemsSource=new[]{"Tiếng Việt","English"};language.Width=120;options.Children.Add(language);
  top.Children.Add(heading);top.Children.Add(versions);top.Children.Add(state);top.Children.Add(asset);
  var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
  bottom.Children.Add(instructions);
  var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};bottom.Children.Add(row);
  foreach(var b in new[]{checkButton,pageButton,downloadButton,laterButton,skipButton,closeButton})row.Children.Add(b);
  downloadButton.Style=(Style)FindResource("Primary");
  var notesPanel=new DockPanel{Margin=new Thickness(0,8,0,8)};root.Children.Add(notesPanel);
  DockPanel.SetDock(noteLabel,Dock.Top);notesPanel.Children.Add(noteLabel);notesPanel.Children.Add(notes);
  automatic.Click+=(_,_)=>Change(prefs with{Automatic=automatic.IsChecked==true});
  language.SelectionChanged+=(_,_)=>{if(!rendering&&language.SelectedIndex>=0)Change(prefs with{Vietnamese=language.SelectedIndex==0});};
  checkButton.Click+=(_,_)=>this.check();
  laterButton.Click+=(_,_)=>this.later();skipButton.Click+=(_,_)=>this.skip();
  downloadButton.Click+=(_,_)=>{if(release?.DownloadUrl!=null)Open(release.DownloadUrl);};
  pageButton.Click+=(_,_)=>Open(release?.PageUrl??GitHubUpdates.LatestPage);
  closeButton.Click+=(_,_)=>Close();
  Draw();
 }
 void Change(UpdatePreferences proposed){
  if(rendering)return;if(save(proposed))prefs=proposed;Draw();
 }
 public void SetState(UpdatePreferences preferences,UpdateRelease? value,bool isChecking,string result,string error){
  prefs=preferences;release=value;checking=isChecking;status=result;detail=error;Draw();
 }
 void Draw(){
  rendering=true;
  try{
   Title=T("Parquet Explorer · Cập nhật","Parquet Explorer · Updates");
   automatic.Content=T("Tự động kiểm tra cập nhật","Automatically check for updates");automatic.IsChecked=prefs.Automatic;language.SelectedIndex=prefs.Vietnamese?0:1;
   bool newer=release!=null&&release.Version>GitHubUpdates.Installed;
   heading.Text=newer?T("Có phiên bản mới!","New version available!"):T("Cập nhật ứng dụng","Application updates");
   versions.Text=T("Đang dùng: ","Installed: ")+GitHubUpdates.Installed.ToString(3)+"    |    "+T("Mới nhất: ","Latest: ")+(release?.Version.ToString(3)??"—");
   state.Text=checking?T("Đang kiểm tra GitHub, vui lòng đợi…","Checking GitHub, please wait…"):status switch{
    "error"=>T("Không thể kiểm tra cập nhật. Hãy thử lại hoặc kiểm tra kết nối mạng. ","Unable to check for updates. Retry or check your connection. ")+detail,
    "none"=>T("Chưa tìm thấy bản phát hành ổn định đã công bố.","No published stable release found."),
    "ok"=>newer?T("Bản phát hành ổn định mới đã có trên GitHub.","A newer stable release is published on GitHub."):T("Bạn đang dùng phiên bản mới nhất hoặc mới hơn.","You have the latest version or a newer build."),
    _=>T("Kiểm tra bản phát hành mới trên GitHub.","Check GitHub for a new release.")
   };
   if(newer&&!checking&&status=="ok"){
    if(prefs.SkipTag==release!.Tag)state.Text+=" "+T("Bạn đã bỏ qua phiên bản này.","This version was skipped.");
    else if(prefs.SnoozeTag==release!.Tag&&prefs.SnoozeUntil>DateTimeOffset.UtcNow)state.Text+=" "+T("Đã hẹn nhắc lại sau.","Reminder postponed.");
   }
   asset.Text=newer?(release!.DownloadUrl!=null?release.AssetName+" · "+(release.AssetBytes/1048576.0).ToString("N1")+" MiB":T("Bản phát hành chưa có gói ZIP Windows x64 phù hợp. Hãy xem trang phát hành.","No matching Windows x64 ZIP was found. Open the release page.")):"";
   noteLabel.Text=T("Nội dung phát hành (nguyên văn GitHub)","Release notes (as published on GitHub)");
   notes.Text=string.IsNullOrWhiteSpace(release?.Notes)?T("Không có ghi chú phát hành.","No release notes."):release!.Notes;
   instructions.Text=T("Tải ZIP bằng trình duyệt, giải nén toàn bộ sang thư mục mới, rồi chạy ParquetExplorer.exe. Không tự động cài đặt. Cấu hình và lịch sử chuyển đổi vẫn được giữ. Việc kiểm tra chỉ gửi yêu cầu tới GitHub, không gửi dữ liệu của bạn.",
   "Download the ZIP in your browser, extract all files into a new folder, then run ParquetExplorer.exe. No automatic installation. Settings and conversion history are retained. The check contacts GitHub only; no dataset is sent.");
   checkButton.Content=T("Kiểm tra ngay","Check now");checkButton.IsEnabled=!checking;
   downloadButton.Content=T("Tải bản cập nhật","Download update");downloadButton.Visibility=newer&&release!.DownloadUrl!=null?Visibility.Visible:Visibility.Collapsed;downloadButton.IsEnabled=!checking;
   pageButton.Content=T("Trang phát hành","Release page");
   laterButton.Content=T("Nhắc lại sau 24 giờ","Remind in 24h");laterButton.Visibility=newer?Visibility.Visible:Visibility.Collapsed;laterButton.IsEnabled=!checking;
   skipButton.Content=T("Bỏ qua phiên bản","Skip version");skipButton.Visibility=newer?Visibility.Visible:Visibility.Collapsed;skipButton.IsEnabled=!checking;
   closeButton.Content=T("Đóng","Close");
  }finally{rendering=false;}
 }
 void Open(string url){
  try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
  catch(Exception ex){MessageBox.Show(this,T("Không thể mở trình duyệt. Sao chép đường dẫn sau:\n","Unable to open browser. Copy this URL:\n")+url+"\n\n"+ex.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);}
 }
}
