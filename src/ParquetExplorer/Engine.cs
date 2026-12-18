using System.Runtime.InteropServices;
using System.IO;
using System.Text;
using System.Globalization;
namespace ParquetExplorer;
public record Config(int Memory=2,int Threads=4,int Spill=50,string Temp="") {
 public static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ParquetExplorer");
 public static Config Load(){try{return Newtonsoft.Json.JsonConvert.DeserializeObject<Config>(File.ReadAllText(Path.Combine(Folder,"settings.json")))??new();}catch{return new();}}
 public void Save(){Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"settings.json"),Newtonsoft.Json.JsonConvert.SerializeObject(this));}
}
public record TableResult(string[] Columns,List<string[]> Rows);
public record OpenResult(Field[] Fields,long Total,long Bytes);
public record Page(TableResult Table,bool More,int Size,long Offset);
// Native DuckDB 1.4.x C ABI, pinned by NuGet. No Python runtime.
internal static class Native {
 const string D="duckdb";
 [StructLayout(LayoutKind.Sequential)] internal struct Result { public ulong ColumnCount,RowCount,RowsChanged;public IntPtr Columns,Error,Internal; }
 [StructLayout(LayoutKind.Sequential)] internal struct Progress { public double Percentage;public ulong Processed,Total; }
 [StructLayout(LayoutKind.Sequential)] internal struct DString {public IntPtr Data;public ulong Size;}
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern int duckdb_open(IntPtr path,out IntPtr db);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern int duckdb_connect(IntPtr db,out IntPtr con);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_disconnect(ref IntPtr con);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_close(ref IntPtr db);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_interrupt(IntPtr con);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern Progress duckdb_query_progress(IntPtr con);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_destroy_result(ref Result r);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern ulong duckdb_column_count(ref Result r);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern ulong duckdb_row_count(ref Result r);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern IntPtr duckdb_column_name(ref Result r,ulong col);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern IntPtr duckdb_result_error(ref Result r);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] internal static extern bool duckdb_value_is_null(ref Result r,ulong col,ulong row);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern DString duckdb_value_string(ref Result r,ulong col,ulong row);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_free(IntPtr p);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_destroy_extracted(ref IntPtr extracted);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern IntPtr duckdb_extract_statements_error(IntPtr extracted);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern int duckdb_prepare_extracted_statement(IntPtr con,IntPtr extracted,ulong index,out IntPtr statement);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern IntPtr duckdb_prepare_error(IntPtr statement);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern int duckdb_prepared_statement_type(IntPtr statement);
 [DllImport(D,CallingConvention=CallingConvention.Cdecl)] internal static extern void duckdb_destroy_prepare(ref IntPtr statement);
 internal static string Text(IntPtr p){if(p==IntPtr.Zero)return "";int n=0;while(Marshal.ReadByte(p,n)!=0)n++;var bytes=new byte[n];Marshal.Copy(p,bytes,0,n);return Encoding.UTF8.GetString(bytes);}
 internal static IntPtr Utf8(string s){var bytes=Encoding.UTF8.GetBytes(s+"\0");var p=Marshal.AllocHGlobal(bytes.Length);try{Marshal.Copy(bytes,0,p,bytes.Length);return p;}catch{Marshal.FreeHGlobal(p);throw;}}
 [DllImport(D,EntryPoint="duckdb_query",CallingConvention=CallingConvention.Cdecl)] static extern int QueryRaw(IntPtr con,IntPtr sql,out Result result);
 internal static int duckdb_query(IntPtr con,string sql,out Result result){var p=Utf8(sql);try{return QueryRaw(con,p,out result);}finally{Marshal.FreeHGlobal(p);}}
 [DllImport(D,EntryPoint="duckdb_extract_statements",CallingConvention=CallingConvention.Cdecl)] static extern ulong ExtractRaw(IntPtr con,IntPtr sql,out IntPtr extracted);
 internal static ulong duckdb_extract_statements(IntPtr con,string sql,out IntPtr extracted){var p=Utf8(sql);try{return ExtractRaw(con,p,out extracted);}finally{Marshal.FreeHGlobal(p);}}
}
public sealed class Engine:IDisposable {
 readonly object gate=new();IntPtr db,con;readonly CancellationToken token;readonly string temp;readonly Action<string>? cleanupLog;bool disposed;
 public Engine(Config settings,CancellationToken token,string? path=null,Action<string>? cleanupLog=null){this.token=token;this.cleanupLog=cleanupLog;
  temp=Path.Combine(string.IsNullOrWhiteSpace(settings.Temp)?Path.GetTempPath():settings.Temp,"ParquetExplorer-"+Guid.NewGuid().ToString("N"));
  try {Directory.CreateDirectory(temp);token.ThrowIfCancellationRequested();if(Native.duckdb_open(IntPtr.Zero,out db)!=0||Native.duckdb_connect(db,out con)!=0)throw new Exception("DuckDB initialization failed.");
   Execute($"SET memory_limit = {Sql.Lit(settings.Memory+"GB")}");Execute($"SET threads = {settings.Threads}");Execute($"SET temp_directory = {Sql.Lit(temp)}");Execute($"SET max_temp_directory_size = {Sql.Lit(settings.Spill+"GB")}");Execute("SET enable_progress_bar = true");Execute("SET enable_progress_bar_print = false");Execute("SET autoinstall_known_extensions = false");Execute("SET autoload_known_extensions = false");
   if(path!=null){if(path.IndexOfAny(['*','?','[',']'])>=0)throw new ArgumentException("File path contains DuckDB glob characters; rename it first.");Execute($"CREATE VIEW data AS SELECT * FROM read_parquet({Sql.Lit(path)}, hive_partitioning=false)");}
  }catch{Dispose();throw;}
 }
 public void Interrupt(){lock(gate){if(con!=IntPtr.Zero)Native.duckdb_interrupt(con);}}
 public double Progress(){lock(gate){return con==IntPtr.Zero?-1:Native.duckdb_query_progress(con).Percentage;}}
 public TableResult Execute(string sql,int maxRows=0,int maxChars=400){token.ThrowIfCancellationRequested();Native.Result r=default;
  try{if(Native.duckdb_query(con,sql,out r)!=0){token.ThrowIfCancellationRequested();throw new Exception(Native.Text(Native.duckdb_result_error(ref r)));}token.ThrowIfCancellationRequested();
   if(maxRows==0)return new([],[]);
   int n=checked((int)Native.duckdb_column_count(ref r));var cols=new string[n];for(int c=0;c<n;c++)cols[c]=Native.Text(Native.duckdb_column_name(ref r,(ulong)c));
   var rows=new List<string[]>();ulong count=Math.Min((ulong)maxRows,Native.duckdb_row_count(ref r));
   for(ulong i=0;i<count;i++){token.ThrowIfCancellationRequested();var row=new string[n];for(int c=0;c<n;c++){
    if(Native.duckdb_value_is_null(ref r,(ulong)c,i)){row[c]="NULL";continue;}
    var str=Native.duckdb_value_string(ref r,(ulong)c,i);try{if(str.Data==IntPtr.Zero){row[c]="<unavailable>";continue;}int len=(int)Math.Min(str.Size,(ulong)maxChars*4);var bytes=new byte[len];Marshal.Copy(str.Data,bytes,0,len);string val=Encoding.UTF8.GetString(bytes);row[c]=val.Length>maxChars?val.Substring(0,maxChars)+"…":val+(str.Size>(ulong)len?"…":"");}finally{if(str.Data!=IntPtr.Zero)Native.duckdb_free(str.Data);}
   }rows.Add(row);}
   return new(cols,rows);
  }finally{Native.duckdb_destroy_result(ref r);}
 }
 public string Validate(string query){var sql=Sql.Trim(query);IntPtr extracted=IntPtr.Zero,stmt=IntPtr.Zero;
  try{ulong n=Native.duckdb_extract_statements(con,sql,out extracted);if(n!=1)throw new ArgumentException(n==0?Native.Text(Native.duckdb_extract_statements_error(extracted)):"Only one SELECT is allowed.");
   if(Native.duckdb_prepare_extracted_statement(con,extracted,0,out stmt)!=0)throw new ArgumentException(Native.Text(Native.duckdb_prepare_error(stmt)));
   if(Native.duckdb_prepared_statement_type(stmt)!=1)throw new ArgumentException("Use one SELECT or WITH … SELECT query.");return sql;
  }finally{if(stmt!=IntPtr.Zero)Native.duckdb_destroy_prepare(ref stmt);if(extracted!=IntPtr.Zero)Native.duckdb_destroy_extracted(ref extracted);}
 }
 public OpenResult Open(string path){var schema=Execute("DESCRIBE data",int.MaxValue,10000).Rows.Select(r=>new Field(r[0],r[1])).ToArray();return new(schema,Scalar("SELECT COUNT(*) FROM data"),new FileInfo(path).Length);}
 long Scalar(string query)=>long.Parse(Execute(query,1).Rows[0][0],CultureInfo.InvariantCulture);
 public long Count(string query)=>Scalar($"SELECT COUNT(*) FROM (\n{Validate(query)}\n) AS _result");
 public Page Preview(string query,int size,long offset){var sql=Validate(query);var columns=Execute($"SELECT * FROM (\n{sql}\n) AS _result LIMIT 0",1).Columns;size=Math.Min(size,Math.Max(1,100000/Math.Max(1,columns.Length)));
  // Convert only the bounded preview to strings (handles nested and typed values); exports remain typed.
  var table=Execute($"SELECT COLUMNS(*)::VARCHAR FROM (SELECT * FROM (\n{sql}\n) AS _result LIMIT {size+1} OFFSET {offset}) AS _page",size+1);
  bool more=table.Rows.Count>size;if(more)table.Rows.RemoveAt(size);return new(new(columns,table.Rows),more,size,offset);
 }
 public long Export(string query,string source,string dest,bool parquet){var sql=Validate(query);if(SamePath(source,dest))throw new ArgumentException("Cannot overwrite the source file.");
  var dir=Path.GetDirectoryName(Path.GetFullPath(dest))!;var tmp=Path.Combine(dir,".pe-"+Guid.NewGuid().ToString("N")+(parquet?".parquet":".csv"));
  try{long count=Scalar($"COPY (\n{sql}\n) TO {Sql.Lit(tmp)} ({(parquet?"FORMAT PARQUET, COMPRESSION ZSTD":"FORMAT CSV, HEADER true")})");token.ThrowIfCancellationRequested();if(!File.Exists(tmp)||(parquet&&new FileInfo(tmp).Length<8))throw new IOException("Export verification failed.");if(parquet&&Scalar($"SELECT COUNT(*) FROM read_parquet({Sql.Lit(tmp)})")!=count)throw new IOException("Export row count mismatch.");token.ThrowIfCancellationRequested();if(SamePath(source,dest))throw new ArgumentException("Cannot overwrite the source file.");if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);return count;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 // Resolve both symlinks and hardlinks by comparing Windows file identity.
 [StructLayout(LayoutKind.Sequential)] struct FileIdentity {public uint Attributes,CreationLow,CreationHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;}
 [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,out FileIdentity info);
 static FileIdentity Identity(string path){using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);if(!GetFileInformationByHandle(stream.SafeFileHandle,out var info))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());return info;}
 static bool SamePath(string a,string b){
  if(string.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase))return true;
  if(!File.Exists(b))return false;var x=Identity(a);var y=Identity(b);return x.Volume==y.Volume&&x.IndexHigh==y.IndexHigh&&x.IndexLow==y.IndexLow;
 }
 public void Dispose(){lock(gate){if(disposed)return;disposed=true;if(con!=IntPtr.Zero)Native.duckdb_disconnect(ref con);if(db!=IntPtr.Zero)Native.duckdb_close(ref db);}try{if(Directory.Exists(temp)){cleanupLog?.Invoke("CLEANUP deleting DuckDB spill directory "+temp);Directory.Delete(temp,true);cleanupLog?.Invoke("CLEANUP deleted DuckDB spill directory "+temp);}}catch(IOException ex){cleanupLog?.Invoke("CLEANUP WARNING "+temp+": "+ex.Message);}catch(UnauthorizedAccessException ex){cleanupLog?.Invoke("CLEANUP WARNING "+temp+": "+ex.Message);}}
}
