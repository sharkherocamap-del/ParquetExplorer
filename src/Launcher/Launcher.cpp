#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shellapi.h>
#include <string>
#include <vector>

static constexpr DWORD MinFrameworkRelease=528040;
static const wchar_t* FrameworkUrl=L"https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48";
static const wchar_t* VcUrl=L"https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist";
static const wchar_t* Title=L"Parquet Explorer 2.2";
static bool FrameworkReady(){
 DWORD release=0,size=sizeof(release);
 LSTATUS status=RegGetValueW(HKEY_LOCAL_MACHINE,L"SOFTWARE\\Microsoft\\NET Framework Setup\\NDP\\v4\\Full",L"Release",RRF_RT_REG_DWORD|RRF_SUBKEY_WOW6464KEY,nullptr,&release,&size);
 return status==ERROR_SUCCESS && release>=MinFrameworkRelease;
}
static void ShowError(const std::wstring& message){MessageBoxW(nullptr,message.c_str(),Title,MB_OK|MB_ICONERROR);}
static void OfferDownload(const wchar_t* message,const wchar_t* url){
 if(MessageBoxW(nullptr,message,Title,MB_YESNO|MB_ICONINFORMATION)==IDYES){
  if(reinterpret_cast<INT_PTR>(ShellExecuteW(nullptr,L"open",url,nullptr,nullptr,SW_SHOWNORMAL))<=32)ShowError(std::wstring(L"Open this official Microsoft page in your browser:\n")+url);
 }
}
int WINAPI wWinMain(HINSTANCE,HINSTANCE,PWSTR args,int){
 bool checkOnly=std::wstring(args)==L"--check-prerequisites";
 if(!FrameworkReady()){
  if(!checkOnly)OfferDownload(L"Microsoft .NET Framework 4.8 or 4.8.1 is required.\n\nOpen the official Microsoft download page?\nInstall the runtime, then start Parquet Explorer again. On a managed PC, contact IT if installation is restricted.",FrameworkUrl);
  return 10;
 }
 std::vector<wchar_t> path(32768);DWORD n=GetModuleFileNameW(nullptr,path.data(),static_cast<DWORD>(path.size()));
 if(n==0||n>=path.size()){if(!checkOnly)ShowError(L"Cannot determine the application folder.");return 11;}
 std::wstring dir(path.data(),n);dir=dir.substr(0,dir.find_last_of(L"\\/"));
 std::wstring app=dir+L"\\ParquetExplorer.App.exe",dll=dir+L"\\duckdb.dll";
 for(const auto& file:{app,dll,dir+L"\\Guide.json",dir+L"\\Newtonsoft.Json.dll"}){
  if(GetFileAttributesW(file.c_str())==INVALID_FILE_ATTRIBUTES){if(!checkOnly)ShowError(L"Missing application file:\n"+file+L"\n\nExtract the entire release ZIP and keep all files together.");return 11;}
 }
 HMODULE native=LoadLibraryExW(dll.c_str(),nullptr,LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR|LOAD_LIBRARY_SEARCH_DEFAULT_DIRS);
 if(!native){DWORD error=GetLastError();if(!checkOnly){
  if(error==ERROR_MOD_NOT_FOUND)OfferDownload(L"DuckDB could not load a required native dependency.\n\nInstall or repair the Microsoft Visual C++ Redistributable (x64), then reopen the app. Open the official Microsoft download page? If the problem remains, re-extract the ZIP and contact IT.",VcUrl);
  else ShowError(L"DuckDB could not load (Windows error "+std::to_wstring(error)+L"). Check x64 compatibility, security policy and file integrity.");
 }return 12;}
 FreeLibrary(native);
 if(checkOnly)return 0;
 STARTUPINFOW si{};si.cb=sizeof(si);PROCESS_INFORMATION pi{};
 std::wstring command=L"\""+app+L"\"";std::vector<wchar_t> cmd(command.begin(),command.end());cmd.push_back(0);
 if(!CreateProcessW(app.c_str(),cmd.data(),nullptr,nullptr,FALSE,0,nullptr,dir.c_str(),&si,&pi)){ShowError(L"Could not start Parquet Explorer. Windows error: "+std::to_wstring(GetLastError()));return 13;}
 CloseHandle(pi.hThread);CloseHandle(pi.hProcess);return 0;
}
