#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef PublishDir
  #error PublishDir is required
#endif
#ifndef InstallerOutputDir
  #error InstallerOutputDir is required
#endif
#define ProductGuid "6C2E6AF4-2043-4A70-B54B-50D6B8A6826F"
#define FontFile "Cafe24Ssurround-v2.0.ttf"
#define FontFace "Cafe24 Ssurround Bold"

[Setup]
AppId={{{#ProductGuid}}
AppName=Another Surface
AppVersion={#AppVersion}
AppPublisher=JellytoCodes
AppPublisherURL=https://github.com/JellytoCodes/another-surface
DefaultDirName={localappdata}\Programs\Another Surface
DefaultGroupName=Another Surface
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#InstallerOutputDir}
OutputBaseFilename=AnotherSurface-{#AppVersion}-Setup-x64
SetupIconFile=..\src\AnotherSurface.App\Assets\Brand\another-surface-app.ico
UninstallDisplayIcon={app}\AnotherSurface.exe
SetupMutex=Local\AnotherSurface.Setup
CloseApplications=no
RestartApplications=no
Compression=lzma2
SolidCompression=yes
DisableWelcomePage=no
WizardStyle=modern light windows11 hidebevels excludelightbuttons
WizardBackColor=#F3F9F7
WizardImageBackColor=#F3F9F7
WizardSmallImageBackColor=#F3F9F7
WizardImageFile=installer-assets\chomi-welcome.png
WizardSmallImageFile=installer-assets\chomi-header.png

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[LangOptions]
DialogFontName={#FontFace}
WelcomeFontName={#FontFace}

[Messages]
ClickNext=
ClickFinish=
SetupAppTitle=Another Surface
SetupWindowTitle=%1
UninstallAppTitle=Another Surface
UninstallAppFullTitle=%1
WelcomeLabel1=[name]
FinishedHeadingLabel=[name]
korean.WelcomeLabel2=설치할 버전 {#AppVersion}
english.WelcomeLabel2=Version to install: {#AppVersion}

[CustomMessages]
korean.ManageVersion=설치된 버전 %1
korean.ManageUnknown=설치된 버전 확인 불가
korean.TargetVersion=설치할 버전 {#AppVersion}
korean.InstallAgain=다시 설치
korean.InstallVersion=버전 {#AppVersion} 설치
korean.RemoveApp=제거
korean.RepairHint=제거 파일이 없습니다. 먼저 다시 설치해 주세요.
korean.RemoveError=제거 프로그램을 열 수 없습니다.
korean.CloseApp=작업 표시줄의 트레이에서 Another Surface를 종료한 뒤 다시 시도해 주세요.
english.ManageVersion=Installed version %1
english.ManageUnknown=Installed version unknown
english.TargetVersion=Version to install: {#AppVersion}
english.InstallAgain=Reinstall
english.InstallVersion=Install version {#AppVersion}
english.RemoveApp=Uninstall
english.RepairHint=The uninstaller is missing. Reinstall the app first.
english.RemoveError=Could not open the uninstaller.
english.CloseApp=Quit Another Surface from the system tray, then try again.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\src\AnotherSurface.Windows\Assets\Fonts\{#FontFile}"; Flags: dontcopy
Source: "installer-assets\install.ico"; Flags: dontcopy
Source: "installer-assets\remove.ico"; Flags: dontcopy
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Another Surface"; Filename: "{app}\AnotherSurface.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Another Surface"; Filename: "{app}\AnotherSurface.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\AnotherSurface.exe"; Description: "{cm:LaunchProgram,Another Surface}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#ProductGuid}}_is1';
  AppMutexName = 'Local\Vellume.Desktop.SingleInstance';
  BM_SETIMAGE = $F7;
  IMAGE_ICON = 1;
  LR_LOADFROMFILE = $10;
var
  InstallAction, RemoveAction: TNewButton;
  InstallIcon, RemoveIcon: THandle;
  Uninstaller: String;
  LeavingForUninstall: Boolean;

function AddFontResourceEx(FileName: String; Flags: Cardinal; Reserved: NativeInt): Integer;
  external 'AddFontResourceExW@gdi32.dll stdcall';
function RemoveFontResourceEx(FileName: String; Flags: Cardinal; Reserved: NativeInt): Boolean;
  external 'RemoveFontResourceExW@gdi32.dll stdcall';

function InitializeSetup: Boolean;
begin
  ExtractTemporaryFile('{#FontFile}');
  AddFontResourceEx(ExpandConstant('{tmp}\{#FontFile}'), $10, 0);
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  { The maintenance menu can open while the app is running. }
  if CheckForMutexes(AppMutexName) then Result := CustomMessage('CloseApp')
  else Result := '';
end;

function InitializeUninstall: Boolean;
begin
  if CopyFile(ExpandConstant('{app}\Assets\Fonts\{#FontFile}'), ExpandConstant('{tmp}\{#FontFile}'), False) then
    AddFontResourceEx(ExpandConstant('{tmp}\{#FontFile}'), $10, 0);
  Result := False;
  while CheckForMutexes(AppMutexName) do
    if SuppressibleMsgBox(CustomMessage('CloseApp'), mbInformation, MB_RETRYCANCEL, IDCANCEL) <> IDRETRY then Exit;
  Result := True;
end;

function RegisteredUninstaller: String;
var
  Location, Path, Name: String;
begin
  Result := '';
  if not RegQueryStringValue(HKCU, UninstallKey, 'InstallLocation', Location) or
     not RegQueryStringValue(HKCU, UninstallKey, 'UninstallString', Path) then Exit;
  Path := RemoveQuotes(Path);
  Name := Lowercase(ExtractFileName(Path));
  if (CompareText(AddBackslash(ExtractFileDir(Path)), AddBackslash(Location)) = 0) and
     (Length(Name) = 12) and (Copy(Name, 1, 5) = 'unins') and
     (StrToIntDef(Copy(Name, 6, 3), -1) >= 0) and (ExtractFileExt(Name) = '.exe') and
     FileExists(Path) and FileExists(ChangeFileExt(Path, '.dat')) then
    Result := Path;
end;

procedure StartInstall(Sender: TObject);
begin
  WizardForm.NextButton.OnClick(WizardForm.NextButton);
end;

procedure StartUninstall(Sender: TObject);
var
  ErrorCode: Integer;
begin
  if Exec(Uninstaller, '', ExtractFileDir(Uninstaller), SW_SHOWNORMAL, ewNoWait, ErrorCode) then begin
    LeavingForUninstall := True;
    WizardForm.Close;
  end else
    MsgBox(CustomMessage('RemoveError') + #13#10 + SysErrorMessage(ErrorCode), mbError, MB_OK);
end;

function LoadImage(Instance: THandle; Name: String; Kind, Width, Height, Flags: Integer): THandle;
  external 'LoadImageW@user32.dll stdcall';
function DestroyIcon(Icon: THandle): Boolean;
  external 'DestroyIcon@user32.dll stdcall';

function AddAction(const Caption, IconFile: String; var Icon: THandle;
  Top: Integer; Handler: TNotifyEvent): TNewButton;
begin
  Result := TNewButton.Create(WizardForm);
  Result.Parent := WizardForm.WelcomePage;
  Result.Font.Name := '{#FontFace}';
  Result.Font.Size := 11;
  Result.Caption := Caption;
  Result.SetBounds(WizardForm.WelcomeLabel2.Left, Top, WizardForm.WelcomeLabel2.Width, ScaleY(66));
  ExtractTemporaryFile(IconFile);
  Icon := LoadImage(0, ExpandConstant('{tmp}\') + IconFile, IMAGE_ICON, ScaleX(40), ScaleX(40), LR_LOADFROMFILE);
  SendMessage(Result.Handle, BM_SETIMAGE, IMAGE_ICON, Icon);
  Result.Anchors := [akLeft, akTop, akRight];
  Result.OnClick := Handler;
end;

procedure InitializeWizard;
var
  Version, InstallCaption: String;
  RepairHint: TNewStaticText;
begin
  if WizardSilent or not RegKeyExists(HKCU, UninstallKey) then Exit;
  RegQueryStringValue(HKCU, UninstallKey, 'DisplayVersion', Version);
  if Version = '' then
    WizardForm.WelcomeLabel2.Caption := CustomMessage('ManageUnknown')
  else
    WizardForm.WelcomeLabel2.Caption := FmtMessage(CustomMessage('ManageVersion'), [Version]);
  WizardForm.WelcomeLabel2.Caption := WizardForm.WelcomeLabel2.Caption + #13#10 + CustomMessage('TargetVersion');
  WizardForm.WelcomeLabel2.AdjustHeight;
  if Version = '{#AppVersion}' then InstallCaption := CustomMessage('InstallAgain')
  else InstallCaption := CustomMessage('InstallVersion');
  InstallAction := AddAction(InstallCaption, 'install.ico', InstallIcon,
    WizardForm.WelcomeLabel2.Top + WizardForm.WelcomeLabel2.Height + ScaleY(20), @StartInstall);
  Uninstaller := RegisteredUninstaller;
  RemoveAction := AddAction(CustomMessage('RemoveApp'), 'remove.ico', RemoveIcon,
    InstallAction.Top + InstallAction.Height + ScaleY(10), @StartUninstall);
  RemoveAction.Enabled := Uninstaller <> '';
  if not RemoveAction.Enabled then begin
    RepairHint := TNewStaticText.Create(WizardForm);
    RepairHint.Parent := WizardForm.WelcomePage;
    RepairHint.SetBounds(RemoveAction.Left, RemoveAction.Top + RemoveAction.Height + ScaleY(6), RemoveAction.Width, ScaleY(22));
    RepairHint.AutoSize := False;
    RepairHint.WordWrap := True;
    RepairHint.Caption := CustomMessage('RepairHint');
    RepairHint.AdjustHeight;
  end;
end;

procedure DeinitializeSetup;
begin
  RemoveFontResourceEx(ExpandConstant('{tmp}\{#FontFile}'), $10, 0);
  if InstallIcon <> 0 then DestroyIcon(InstallIcon);
  if RemoveIcon <> 0 then DestroyIcon(RemoveIcon);
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if InstallAction = nil then Exit;
  if CurPageID = wpWelcome then begin
    WizardForm.NextButton.Hide;
    WizardForm.ActiveControl := InstallAction;
  end;
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if LeavingForUninstall then begin
    Cancel := True;
    Confirm := False;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  { Keep the media library and settings. Only remove autostart owned by this installation. }
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Another Surface', Command) then
      if CompareText(Command, ExpandConstant('"{app}\AnotherSurface.exe" --windows-startup')) = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Another Surface');
end;

procedure DeinitializeUninstall;
begin
  RemoveFontResourceEx(ExpandConstant('{tmp}\{#FontFile}'), $10, 0);
end;
