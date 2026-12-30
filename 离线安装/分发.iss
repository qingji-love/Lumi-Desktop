[Setup]
AppId={{EA4D5A10-4162-4E57-B63C-F5BC9014F3C2}
AppName=小龙娘管家
AppVersion={#AppVer}
AppVerName=小龙娘管家 · 银河余音 {#AppVer} · 清姬专属适配
VersionInfoVersion={#AppVer}.0
DefaultDirName={localappdata}\Programs\Lumi
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
DisableProgramGroupPage=yes
DisableDirPage=no
DisableWelcomePage=no
WizardStyle=modern
LicenseFile=分发协议.txt
SetupIconFile=..\Lumi.ico
UninstallDisplayIcon={app}\Lumi.exe
OutputBaseFilename=Lumi-{#AppVer}-Kiyohime-Setup-x64
Compression=zip/1
SolidCompression=no
SetupLogging=no
AllowNoIcons=yes
CloseApplications=no
RestartApplications=no
[Languages]
Name: "zhcn"; MessagesFile: "compiler:Default.isl,ChineseSimplified.isl"
[Messages]
WelcomeLabel1=欢迎安装小龙娘管家 · 清姬专属适配
WelcomeLabel2=银河余音  {#AppVer}  ·  Windows x64 分发版%n%n已含运行环境，无需联网安装。可选离线查杀和接收守护。请保留系统安全软件。%n%n升级或修复前，请先退出桌宠和接收守护。
WizardLicense=使用协议与防护范围
WizardSelectTasks=扫描组件与启动选项
SelectTasksDesc=选择需要的功能
SelectTasksLabel2=扫描组件可离线安装，跳过后可在接收守护设置从 GitHub 补装并检查更新。建议及时使用新版安装包更新。接收目录需手动开启。开机自启动只启动桌宠和托盘。
[Tasks]
Name: login; Description: "开机自启动（登录 Windows 后）"; Flags: unchecked
Name: desktopicon; Description: "创建桌面快捷方式"; Flags: unchecked
Name: scanner; Description: "离线查杀与接收守护（YARA-X + ReversingLabs 规则）"
[Files]
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\NOTICE.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSES\MIT.txt"; DestDir: "{app}\LICENSES"; Flags: ignoreversion
Source: "..\LICENSES\CC-BY-NC-SA-4.0.txt"; DestDir: "{app}\LICENSES"; Flags: ignoreversion
Source: "Themes\主题导入规则.html"; DestDir: "{app}\Themes"; Flags: ignoreversion
Source: "Themes\桌宠导入规则.html"; DestDir: "{app}\Themes"; Flags: ignoreversion
Source: "Themes\主题配置表.html"; DestDir: "{app}\Themes"; Flags: ignoreversion
Source: "Themes\示例.lumiskin"; DestDir: "{app}\Themes"; Flags: ignoreversion
Source: "engine\yr.exe"; DestDir: "{app}\engine"; Tasks: scanner; Flags: ignoreversion
Source: "engine\rl.yar"; DestDir: "{app}\engine"; Tasks: scanner; Flags: ignoreversion
Source: "engine\ReversingLabs-LICENSE.txt"; DestDir: "{app}\engine"; Flags: ignoreversion
Source: "engine\YARA-X-LICENSE.txt"; DestDir: "{app}\engine"; Flags: ignoreversion
Source: "分发协议.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[UninstallDelete]
Type: files; Name: "{app}\engine\rl.yar"
Type: files; Name: "{app}\engine\yr.exe"
Type: dirifempty; Name: "{app}\engine"
[Icons]
Name: "{userprograms}\小龙娘管家"; Filename: "{app}\Lumi.exe"; WorkingDir: "{app}"; Check: not WizardNoIcons
Name: "{userdesktop}\小龙娘管家"; Filename: "{app}\Lumi.exe"; WorkingDir: "{app}"; Tasks: desktopicon; Check: not WizardNoIcons
[Run]
Filename: "{app}\Lumi.exe"; WorkingDir: "{app}"; Description: "打开小龙娘管家"; Flags: nowait postinstall skipifsilent



[Code]
const
  LoginKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
function LoginCommand: String;
begin
  Result := '"' + ExpandConstant('{app}\Lumi.exe') + '" --login';
end;
function HasLogin: Boolean;
var Value: String;
begin
  Result := RegQueryStringValue(HKCU, LoginKey, 'LumiPet', Value) and (CompareText(Value, LoginCommand) = 0);
end;
var TaskInitialized: Boolean;
procedure CurPageChanged(Page: Integer);
begin
  if (Page = wpSelectTasks) and not TaskInitialized then begin
    WizardForm.TasksList.Checked[0] := HasLogin;
    TaskInitialized := True;
  end;
end;
procedure RemoveLogin;
begin
  if HasLogin then
    if not RegDeleteValue(HKCU, LoginKey, 'LumiPet') then
      MsgBox('未能移除开机自启动，请在 Windows 启动应用中检查。', mbError, MB_OK);
end;
procedure CurStepChanged(Step: TSetupStep);
begin
  if Step = ssPostInstall then begin
    if not TaskInitialized then exit;
    if WizardIsTaskSelected('login') then begin
      if not RegWriteStringValue(HKCU, LoginKey, 'LumiPet', LoginCommand) then
        MsgBox('开机自启动未启用。请在管家设置中重试。', mbError, MB_OK);
    end else RemoveLogin;
  end;
end;
procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then RemoveLogin;
end;