using System.Text.RegularExpressions;
namespace ParquetExplorer;
public record Field(string Name,string Type) { public override string ToString()=>Name; }
public record Filter(string Column,string Operator,string Value) { public override string ToString()=> $"{Column} {Operator} {Value}"; }
public static class Sql {
 public static readonly string[] Operators=["=","!=",">",">=","<","<=","Contains","Not contains","Starts with","Ends with","Is NULL","Is not NULL"];
 public static string Id(string x)=>"\""+x.Replace("\"","\"\"")+"\"";
 public static string Lit(string x)=>"'"+x.Replace("'","''")+"'";
 public static string Predicate(Filter f) {
  string col=Id(f.Column), val=Lit(f.Value);
  if(Operators.Take(6).Contains(f.Operator)) return $"{col} {f.Operator} {val}";
  if(f.Operator is "Is NULL" or "Is not NULL") return $"{col} {f.Operator.ToUpperInvariant()}";
  var fn=f.Operator switch {"Contains" or "Not contains"=>"contains","Starts with"=>"starts_with","Ends with"=>"ends_with",_=>throw new ArgumentException("Unknown operator")};
  return (f.Operator=="Not contains"?"NOT ":"")+$"{fn}(lower(CAST({col} AS VARCHAR)),lower({val}))";
 }
 public static string Build(string[] columns,IEnumerable<Filter> filters,string mode,string search,string[] searchColumns,string? sort,bool desc) {
  if(columns.Length==0) throw new ArgumentException("Select at least one output column.");
  if(mode is not ("AND" or "OR")) throw new ArgumentException("Invalid mode");
  var conditions=filters.Select(Predicate).ToArray(); var clauses=new List<string>();
  if(conditions.Length>0) clauses.Add("("+string.Join(" "+mode+" ",conditions)+")");
  if(search.Length>0){if(searchColumns.Length==0)throw new ArgumentException("Choose search columns");clauses.Add("("+string.Join(" OR ",searchColumns.Select(c=>Predicate(new(c,"Contains",search))))+")");}
  return "SELECT "+string.Join(", ",columns.Select(Id))+"\nFROM data"+(clauses.Count>0?"\nWHERE "+string.Join(" AND ",clauses):"")+(sort is null?"":"\nORDER BY "+Id(sort)+(desc?" DESC":" ASC")+" NULLS LAST");
 }
 // SQL lexer: ignore comments and quoted strings when finding terminal separators.
 public static string Trim(string s) {
  int i=0,last=-1;bool separator=false;
  while(i<s.Length){char c=s[i];if(char.IsWhiteSpace(c)){i++;continue;}
   if(i+1<s.Length&&s.Substring(i,2)=="--"){int j=s.IndexOf('\n',i+2);i=j<0?s.Length:j+1;continue;}
   if(i+1<s.Length&&s.Substring(i,2)=="/*"){int d=1;i+=2;while(i<s.Length&&d>0){if(i+1<s.Length&&s.Substring(i,2)=="/*"){d++;i+=2;}else if(i+1<s.Length&&s.Substring(i,2)=="*/"){d--;i+=2;}else i++;}if(d>0)throw new ArgumentException("Unclosed comment");continue;}
   if(separator)throw new ArgumentException("Only one SELECT statement is allowed.");
   if(c is '\'' or '"'){bool esc=c=='\''&&i>0&&(s[i-1]=='e'||s[i-1]=='E')&&(i<2||!(char.IsLetterOrDigit(s[i-2])||s[i-2]=='_'));i++;bool closed=false;while(i<s.Length){if(esc&&s[i]=='\\'){i+=2;continue;}if(s[i++]==c){if(i<s.Length&&s[i]==c){i++;continue;}closed=true;break;}}if(!closed)throw new ArgumentException("Unclosed quote");last=i-1;continue;}
   if(c=='$'){var m=Regex.Match(s.Substring(i),@"^\$(?:[A-Za-z_][A-Za-z_0-9]*)?\$");if(m.Success){int end=s.IndexOf(m.Value,i+m.Length,StringComparison.Ordinal);if(end<0)throw new ArgumentException("Unclosed dollar quote");i=end+m.Length;last=i-1;continue;}}
   if(c==';'){separator=true;i++;continue;}last=i++;
  }
  if(last<0)throw new ArgumentException("Enter a SELECT query.");return s.Substring(0,last+1).Trim();
 }
}
