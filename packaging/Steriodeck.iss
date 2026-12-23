#define Version "0.10.0"
[Setup]
AppId={{0642B8D3-B409-40C2-A1EA-1F3266ABBC8F}
AppName=Steriodeck
AppVersion={#Version}
AppVerName=Steriodeck {#Version} ({#Arch})
AppPublisher=bhav1sxhya
AppComments=Desktop stereo receiver and audio visualizer
VersionInfoVersion={#Version}.0
VersionInfoProductName=Steriodeck
VersionInfoCompany=bhav1sxhya
VersionInfoDescription=Steriodeck Setup ({#Arch})
DefaultDirName={localappdata}\Programs\Steriodeck\Player
DefaultGroupName=Steriodeck
DisableProgramGroupPage=yes
DisableWelcomePage=no
WizardStyle=modern
PrivilegesRequired=lowest
MinVersion=6.1sp1
#if Arch == "x64"
ArchitecturesAllowed=x64compatible
#endif
SetupIconFile=..\native\assets\Steriodeck.ico
UninstallDisplayIcon={app}\Steriodeck.exe
OutputDir=..\dist\release
OutputBaseFilename=Steriodeck-{#Version}-Setup-{#Arch}
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
[Tasks]
Name: "codecs"; Description: "Download FFmpeg for extended audio formats (129 MB, Internet required)"
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts"; Flags: unchecked
[Files]
Source: "..\dist\build\{#Arch}\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion; MinVersion: 10.0.17763
Source: "..\dist\build\{#Arch}\CodecSetup.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\build\{#Arch}\Steriodeck.exe"; DestDir: "{app}"; Flags: ignoreversion; MinVersion: 10.0.17763
Source: "..\dist\build\{#Arch}\legacy\Steriodeck.exe"; DestDir: "{app}"; Flags: ignoreversion; OnlyBelowVersion: 10.0.17763
Source: "..\dist\build\{#Arch}\TagLibSharp.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "notices\*.txt"; DestDir: "{app}\Notices"; Flags: ignoreversion
[Icons]
Name: "{group}\Steriodeck"; Filename: "{app}\Steriodeck.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Steriodeck"; Filename: "{app}\Steriodeck.exe"; Tasks: desktopicon
[UninstallDelete]
Type: files; Name: "{app}\ffmpeg.exe"
[Run]
Filename: "{app}\CodecSetup.exe"; Tasks: codecs; StatusMsg: "Downloading and verifying FFmpeg..."; Flags: waituntilterminated skipifsilent
Filename: "{app}\CodecSetup.exe"; Tasks: codecs; Parameters: "--quiet"; Flags: waituntilterminated; Check: WizardSilent
Filename: "{app}\Steriodeck.exe"; Description: "Launch Steriodeck"; Flags: nowait postinstall skipifsilent
[Code]
function InitializeSetup: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
  if not Result then
    SuppressibleMsgBox('Install Microsoft .NET Framework 4.8 or later, then run Steriodeck Setup again.' + #13#10 + 'https://dotnet.microsoft.com/download/dotnet-framework/net48', mbError, MB_OK, IDOK);
end;


procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var Command: String;
begin
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Steriodeck', Command) then
      if Command = '"' + ExpandConstant('{app}\Steriodeck.exe') + '"' then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Steriodeck');
end;
