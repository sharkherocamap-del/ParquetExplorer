using System.Net;
using System.Net.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ParquetExplorer;

// No query, data, file paths, credentials or device identifiers are sent.
// Only the fixed public GitHub release endpoint is contacted.
internal sealed record UpdateRelease(Version Version,string Tag,string Notes,string PageUrl,string? DownloadUrl,string? AssetName,long AssetBytes);
internal sealed record UpdatePreferences(bool Automatic=true,bool Vietnamese=true,string SkipTag="",string SnoozeTag="",DateTimeOffset? SnoozeUntil=null) {
 static string SettingsPath=>Path.Combine(Config.Folder,"updates.json");
 public static UpdatePreferences Load(){
  try{return JsonConvert.DeserializeObject<UpdatePreferences>(File.ReadAllText(SettingsPath))??new();}
  catch{return new();}
 }
 public void Save(){
  Directory.CreateDirectory(Config.Folder);
  string temp=SettingsPath+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(temp,JsonConvert.SerializeObject(this,Formatting.Indented));
   if(File.Exists(SettingsPath))File.Replace(temp,SettingsPath,null);
   else File.Move(temp,SettingsPath);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public bool ShouldNotify(UpdateRelease release,Version installed,DateTimeOffset now)=>
  Automatic&&release.Version>installed&&release.Tag!=SkipTag&&
  !(release.Tag==SnoozeTag&&SnoozeUntil.HasValue&&SnoozeUntil.Value>now);
}

internal static class GitHubUpdates {
 public const string Repository="sharkherocamap-del/ParquetExplorer";
 public const string LatestPage="https://github.com/"+Repository+"/releases/latest";
 const string LatestApi="https://api.github.com/repos/"+Repository+"/releases/latest";
 public static Version Installed {
  get{var v=typeof(GitHubUpdates).Assembly.GetName().Version!;return new Version(v.Major,v.Minor,Math.Max(0,v.Build));}
 }
 public static async Task<UpdateRelease?> CheckAsync(CancellationToken token){
  using var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false};
  using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=1024*1024};
  client.DefaultRequestHeaders.UserAgent.ParseAdd("ParquetExplorer/"+Installed.ToString(3));
  client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
  client.DefaultRequestHeaders.Add("X-GitHub-Api-Version","2022-11-28");
  // Buffer response within the configured size and timeout; no large download inside the application.
  using var response=await client.GetAsync(LatestApi,HttpCompletionOption.ResponseContentRead,token).ConfigureAwait(false);
  if(response.StatusCode==HttpStatusCode.NotFound)return null;
  if(response.StatusCode==HttpStatusCode.Forbidden||(int)response.StatusCode==429)
   throw new InvalidOperationException("GitHub HTTP "+(int)response.StatusCode+" (access restricted or rate limited).");
  response.EnsureSuccessStatusCode();
  return Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
 }
 internal static UpdateRelease? Parse(string json){
  var root=JObject.Parse(json);
  // Even if a response unexpectedly contains a preview or draft, ignore it.
  if((bool?)root["draft"]!=false||(bool?)root["prerelease"]!=false)return null;
  string tag=(string?)root["tag_name"]??"";
  if(tag.Length<2||tag[0]!='v'||!Version.TryParse(tag.Substring(1),out var version)||
    version.Build<0||version.Revision!=-1||"v"+version.ToString(3)!=tag)
   throw new FormatException("Unsupported release tag. Expected vMAJOR.MINOR.PATCH.");
  string baseUrl="https://github.com/"+Repository+"/releases/";
  string notes=(string?)root["body"]??"";
  if(notes.Length>24000)notes=notes.Substring(0,24000)+"\n…";
  string fullName="ParquetExplorer-V"+version.ToString(3)+"-net48-win-x64.zip";
  // Support the earlier V2.2-style ZIP name as well as full patch-number names.
  string legacyName="ParquetExplorer-V"+version.ToString(2)+"-net48-win-x64.zip";
  string? assetName=null,download=null;long assetSize=0;
  if(root["assets"] is JArray assets){
   foreach(string expected in new[]{fullName,legacyName}){
    foreach(var asset in assets.OfType<JObject>()){
     if((string?)asset["name"]!=expected||(string?)asset["state"]!="uploaded")continue;
     string expectedUrl=baseUrl+"download/"+tag+"/"+expected;
     if((string?)asset["browser_download_url"]!=expectedUrl)continue;
     long size=(long?)asset["size"]??0;
     if(size<=0)continue;
     assetName=expected;download=expectedUrl;assetSize=size;break;
    }
    if(download!=null)break;
   }
  }
  // Construct URLs from trusted constants and a canonical numeric tag, never open an arbitrary URL from JSON.
  return new UpdateRelease(version,tag,notes,baseUrl+"tag/"+tag,download,assetName,assetSize);
 }
}
