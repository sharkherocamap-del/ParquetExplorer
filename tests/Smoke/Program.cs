using ParquetExplorer;
void Check(bool b,string m){if(!b)throw new Exception("FAIL: "+m);Console.WriteLine("PASS: "+m);}
void Reject(Action a,string m){bool failed=false;try{a();}catch{failed=true;}Check(failed,m);}
// Deterministic offline updater tests. No GitHub connection is required in CI.
string ReleaseJson(string tag="v2.10.1",string? assetName=null,string? assetUrl=null,bool draft=false,bool prerelease=false,bool includeAsset=true){
 string name=assetName??"ParquetExplorer-V2.10.1-net48-win-x64.zip";
 var assets=new Newtonsoft.Json.Linq.JArray();
 if(includeAsset)assets.Add(new Newtonsoft.Json.Linq.JObject{
  ["name"]=name,["state"]="uploaded",["size"]=12345678L,
  ["browser_download_url"]=assetUrl??("https://github.com/"+GitHubUpdates.Repository+"/releases/download/"+tag+"/"+name)
 });
 return new Newtonsoft.Json.Linq.JObject{["tag_name"]=tag,["draft"]=draft,["prerelease"]=prerelease,["body"]="Release notes",["assets"]=assets}.ToString();
}
var newer=GitHubUpdates.Parse(ReleaseJson())!;
Check(newer.Version==new Version(2,10,1)&&newer.DownloadUrl!=null&&newer.AssetBytes==12345678,"updater parses stable version and matching ZIP");
Check(newer.Version>new Version(2,9,9),"updater numeric version comparison");
Check(GitHubUpdates.Parse(ReleaseJson(draft:true))==null&&GitHubUpdates.Parse(ReleaseJson(prerelease:true))==null,"updater ignores drafts and prereleases");
Reject(()=>GitHubUpdates.Parse(ReleaseJson("v2.10.1-beta")),"updater rejects noncanonical stable tags");
Reject(()=>GitHubUpdates.Parse(ReleaseJson("v2.10.1/../../evil")),"updater rejects path-like tags");
Check(GitHubUpdates.Parse(ReleaseJson(assetUrl:"https://evil.example/installer.zip"))!.DownloadUrl==null,"updater rejects untrusted asset URL");
Check(GitHubUpdates.Parse(ReleaseJson(assetName:"something.exe"))!.DownloadUrl==null,"updater rejects wrong package");
Check(GitHubUpdates.Parse(ReleaseJson(includeAsset:false))!.DownloadUrl==null,"updater handles missing ZIP");
Check(GitHubUpdates.Parse(ReleaseJson("v2.2.0","ParquetExplorer-V2.2-net48-win-x64.zip"))!.DownloadUrl!=null,"updater accepts legacy package name");
var now=DateTimeOffset.UtcNow;var installed=new Version(2,3,0);var prefs=new UpdatePreferences();
var savedPrefs=prefs with{Automatic=false,Vietnamese=false,SkipTag="v2.5.0",SnoozeTag="v2.6.0",SnoozeUntil=now.AddHours(24)};
Check(Newtonsoft.Json.JsonConvert.DeserializeObject<UpdatePreferences>(Newtonsoft.Json.JsonConvert.SerializeObject(savedPrefs))==savedPrefs,"updater preferences round-trip");
Check(GitHubUpdates.Installed.ToString(3)==typeof(GitHubUpdates).Assembly.GetName().Version!.ToString(3),"updater reads version from assembly");
Check(prefs.ShouldNotify(newer,installed,now)&&!prefs.ShouldNotify(newer,newer.Version,now)&&!prefs.ShouldNotify(newer,new Version(3,0,0),now),"updater notifies only for newer versions");
Check(!(prefs with{Automatic=false}).ShouldNotify(newer,installed,now),"updater opt-out");
Check(!(prefs with{SkipTag=newer.Tag}).ShouldNotify(newer,installed,now),"updater skip preference");
Check(!(prefs with{SnoozeTag=newer.Tag,SnoozeUntil=now.AddHours(24)}).ShouldNotify(newer,installed,now),"updater snooze preference");
Check((prefs with{SnoozeTag=newer.Tag,SnoozeUntil=now.AddHours(-1)}).ShouldNotify(newer,installed,now),"updater snooze expired");
Check((prefs with{SkipTag="v2.4.0",SnoozeTag="v2.4.0",SnoozeUntil=now.AddHours(24)}).ShouldNotify(newer,installed,now),"updater new version overrides old skip/snooze");
var guide=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guide.json")));foreach(var variant in ((Newtonsoft.Json.Linq.JObject)guide["Variants"]!).Properties()){var topics=(Newtonsoft.Json.Linq.JArray)variant.Value;Check(topics.Count==58&&topics.Count(t=>t["Code"]?.Type==Newtonsoft.Json.Linq.JTokenType.String)==48,"guide variant "+variant.Name);}
Check(Sql.Trim("SELECT ';'; -- test") == "SELECT ';'","trim SQL");Reject(()=>Sql.Trim("SELECT 1; DROP TABLE data"),"multiple statements rejected");
Check(Sql.Build(["item"],[new("item","Contains","O'Neil")],"AND","",[],null,false).Contains("O''Neil"),"escape filter");
string dir=Path.Combine(Path.GetTempPath(),"PE-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
try{string src=Path.Combine(dir,"mẫu dữ liệu.parquet"),dst=Path.Combine(dir,"result.parquet"),csv=Path.Combine(dir,"result.csv");long rows=args.Length>0?long.Parse(args[0]):10000;var cfg=new Config(2,2,50,dir);
using(var e=new Engine(cfg,CancellationToken.None)){e.Execute($"COPY (SELECT i AS id, i % 10 AS item, CASE WHEN i%3=0 THEN NULL ELSE 'hello' END AS label FROM range({rows}) t(i)) TO {Sql.Lit(src)} (FORMAT PARQUET)");}
using(var e=new Engine(cfg,CancellationToken.None,src)){
 Check(e.Open(src).Total==rows,"open and count");var p=e.Preview("SELECT * FROM data ORDER BY id",200,0);Check(p.Table.Rows.Count==200&&p.More&&p.Table.Rows[0][0]=="0","bounded preview");Check(e.Preview("SELECT * FROM data ORDER BY id",200,200).Table.Rows[0][0]=="200","paging");
 Check(e.Count("SELECT * FROM data WHERE item=0")== (rows+9)/10,"filter count");Check(e.Preview("SELECT item, COUNT(*) AS n FROM data GROUP BY item ORDER BY item",200,0).Table.Rows.Count==10,"aggregate");
 Check(e.Export("SELECT * FROM data WHERE item=0",src,dst,true)==(rows+9)/10&&File.Exists(dst),"parquet export verified");Check(e.Export("SELECT * FROM data LIMIT 3",src,csv,false)==3&&File.ReadLines(csv).Count()==4,"csv export");Check(e.Export("SELECT * FROM data LIMIT 2",src,csv,false)==2&&File.ReadLines(csv).Count()==3,"atomic replacement of existing CSV");Check(e.Preview("SELECT 'Tiếng Việt' AS label",1,0).Table.Rows[0][0]=="Tiếng Việt","Unicode query and result");Reject(()=>e.Export("SELECT * FROM data",src,src,true),"source protection");Reject(()=>e.Count("DROP VIEW data"),"non-select rejected");}
 // Integrated converter: real native COPY, archive selection, leading zero preservation, cleanup and collision safety.
 string csvInput=Path.Combine(dir,"source.csv"),zipInput=Path.Combine(dir,"inputs.zip"),outDir=Path.Combine(dir,"converted"),logPath=Path.Combine(dir,"ConversionHistory.log");
 File.WriteAllText(csvInput,"location,value\r\n001,10\r\n002,20\r\n",new System.Text.UTF8Encoding(false));
 string original=File.ReadAllText(csvInput);var clog=new ConversionLog(logPath);clog.Write("TEST START",true);
 var options=new ConversionOptions(OutputFolder:outDir,Types:"Overrides",Overrides:"location=VARCHAR",Delimiter:"Comma");
 var input=Converter.Discover(csvInput).Single();var progress=new List<ConversionProgress>();
 ConvertedFile ConvertOne(ConversionInput ci,ConversionOptions co,CancellationToken ct,Action<ConversionProgress>? onPhase=null)=>Converter.Convert(ci,co,cfg,ct,clog,p=>{progress.Add(p);onPhase?.Invoke(p);},_=>{},1,1);
 var c1=ConvertOne(input,options,CancellationToken.None);Check(c1.Rows==2&&File.Exists(c1.Path),"CSV conversion verified");
 using(var e=new Engine(cfg,CancellationToken.None,c1.Path)){Check(e.Preview("SELECT location FROM data ORDER BY location",2,0).Table.Rows[0][0]=="001","VARCHAR override preserves leading zeros");}
 var c2=ConvertOne(input,options with{Types="All text"},CancellationToken.None);Check(c2.Path!=c1.Path&&File.Exists(c1.Path),"existing converter output not overwritten");
 using(var z=System.IO.Compression.ZipFile.Open(zipInput,System.IO.Compression.ZipArchiveMode.Create)){foreach(var name in new[]{"nested/a.csv","nested/b.csv","readme.txt"}){var entry=z.CreateEntry(name);using var w=new StreamWriter(entry.Open());w.Write(original);}}
 var entries=Converter.Discover(zipInput);Check(entries.Length==2,"ZIP CSV entry discovery");var z1=ConvertOne(entries[0],options,CancellationToken.None);var z2=ConvertOne(entries[1],options,CancellationToken.None);Check(z1.Rows==2&&z2.Rows==2&&File.Exists(zipInput)&&File.ReadAllText(csvInput)==original,"ZIP batch preserves inputs");
 Check(!Directory.GetDirectories(dir,"PE-convert-*").Any()&&!Directory.GetFiles(outDir,".pe-convert-*").Any(),"converter temp cleanup");
 using(var stop=new CancellationTokenSource()){int before=Directory.GetFiles(outDir,"*.parquet").Length;Reject(()=>ConvertOne(input,options,stop.Token,p=>{if(p.Phase.StartsWith("Verifying"))stop.Cancel();}),"cancel before commit");Check(Directory.GetFiles(outDir,"*.parquet").Length==before&&!Directory.GetFiles(outDir,".pe-convert-*").Any(),"cancel leaves no partial final output");}
 string bad=Path.Combine(dir,"bad.csv");File.WriteAllText(bad,"location,value\r\n001,not-a-number\r\n");Reject(()=>ConvertOne(Converter.Discover(bad).Single(),options with{Overrides="value=INTEGER"},CancellationToken.None),"invalid data type fails rather than silently dropping rows");
 Check(progress.Any(x=>x.EngineProgress)&&progress.Any(x=>x.Phase.StartsWith("Verifying")),"conversion progress stages reported");Check(File.ReadAllText(logPath).Contains("FILE SUCCESS")&&File.ReadAllText(logPath).Contains("CLEANUP deleted")&&clog.Error==null,"persistent conversion log");
 using var cts=new CancellationTokenSource();using var cancelEngine=new Engine(cfg,cts.Token,src);using var reg=cts.Token.Register(cancelEngine.Interrupt);var task=Task.Run(()=>cancelEngine.Count("SELECT * FROM range(1000000000) a(i), range(1000000000) b(j) WHERE hash(i+j)%7=0"));cts.CancelAfter(250);try{if(await Task.WhenAny(task,Task.Delay(TimeSpan.FromSeconds(20)))!=task){Console.Error.WriteLine("FAIL: cancellation timeout");Environment.Exit(2);}await task;throw new Exception("Cancellation did not occur");}catch(OperationCanceledException){Console.WriteLine("PASS: cancellation");}
}finally{Directory.Delete(dir,true);}
Console.WriteLine("All smoke tests passed.");
