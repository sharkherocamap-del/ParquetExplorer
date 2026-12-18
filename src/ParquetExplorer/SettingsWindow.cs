using System.Windows;using System.Windows.Controls;using Microsoft.Win32;using System.IO;
namespace ParquetExplorer;
public sealed class SettingsWindow:Window {
 sealed class Win32Owner:System.Windows.Forms.IWin32Window {public IntPtr Handle{get;}public Win32Owner(IntPtr handle){Handle=handle;}}
 public Config Value{get;private set;}
 public SettingsWindow(Config config){Value=config;Title="Parquet Explorer · Settings";Width=570;Height=365;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;
 var p=new StackPanel{Margin=new Thickness(16)};Content=p;
 TextBox Field(string label,string val){p.Children.Add(new TextBlock{Text=label});var t=new TextBox{Text=val};p.Children.Add(t);return t;}
 var ram=Field("DuckDB RAM target (GB; not a hard process cap)",config.Memory.ToString());var threads=Field("Worker threads",config.Threads.ToString());var spill=Field("Maximum temporary storage (GB)",config.Spill.ToString());var temp=Field("Temporary folder (empty = Windows temp)",config.Temp);
 var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};p.Children.Add(row);
 var browse=new Button{Content="Browse…"};row.Children.Add(browse);browse.Click+=(_,_)=>{using var d=new System.Windows.Forms.FolderBrowserDialog{Description="Select temporary storage folder",SelectedPath=Directory.Exists(temp.Text)?temp.Text:Path.GetTempPath(),ShowNewFolderButton=true};if(d.ShowDialog(new Win32Owner(new System.Windows.Interop.WindowInteropHelper(this).Handle))==System.Windows.Forms.DialogResult.OK)temp.Text=d.SelectedPath;};var save=new Button{Content="Save",IsDefault=true};row.Children.Add(save);save.Click+=(_,_)=>{if(!int.TryParse(ram.Text,out int r)||r<1||r>1024||!int.TryParse(threads.Text,out int t)||t<1||t>128||!int.TryParse(spill.Text,out int s)||s<1||s>100000){MessageBox.Show(this,"Enter positive settings (RAM 1–1024 GB, threads 1–128, spill 1–100000 GB).");return;}try{if(!string.IsNullOrWhiteSpace(temp.Text))Directory.CreateDirectory(temp.Text);Value=new(r,t,s,temp.Text.Trim());DialogResult=true;}catch(Exception ex){MessageBox.Show(this,ex.Message);}};
 }
}
