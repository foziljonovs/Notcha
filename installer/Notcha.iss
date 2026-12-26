; Notcha o'rnatuvchisi (Inno Setup 6.3 yoki yangiroq)
; Avval "dotnet publish" qilingan bo'lishi kerak: ..\publish\Notcha.exe
; Natija: ..\publish\Notcha-Setup-<versiya>.exe

#ifndef AppName
  #define AppName "Notcha"
#endif
#ifndef AppGuid
  #define AppGuid "7C0B6E52-3A41-4F0E-9D57-2B1E8A64C9F3"
#endif
#ifndef Compress
  #define Compress "lzma2/max"
#endif
#define AppVersion "1.1.0"
#define AppExe AppName + ".exe"

[Setup]
; AppId ni hech qachon o'zgartirmang: yangi versiya eskisini shu orqali topadi
AppId={{{#AppGuid}}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppName}
VersionInfoVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\{#AppName}
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
DisableDirPage=auto
DisableReadyPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\publish
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
SetupIconFile=..\src\Notcha\Assets\notcha.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression={#Compress}
SolidCompression=yes
CloseApplications=force
RestartApplications=no
ShowLanguageDialog=no

[Languages]
Name: "uz"; MessagesFile: "compiler:Default.isl"

[LangOptions]
LanguageName=O‘zbekcha
LanguageID=$0443

[Messages]
SetupAppTitle=O‘rnatish
SetupWindowTitle=%1 ni o‘rnatish
UninstallAppTitle=O‘chirish
UninstallAppFullTitle=%1 ni o‘chirish
ExitSetupTitle=O‘rnatishdan chiqish
ExitSetupMessage=O‘rnatish tugamadi. Hozir chiqsangiz, dastur o‘rnatilmaydi.%n%nChiqasizmi?
ButtonBack=< &Orqaga
ButtonNext=&Keyingi >
ButtonInstall=&O‘rnatish
ButtonOK=OK
ButtonCancel=Bekor qilish
ButtonYes=&Ha
ButtonNo=&Yo‘q
ButtonFinish=&Tayyor
ButtonBrowse=&Tanlash...
ButtonWizardBrowse=T&anlash...
ClickNext=Davom etish uchun "Keyingi", chiqish uchun "Bekor qilish" tugmasini bosing.
WizardSelectDir=O‘rnatish joyi
SelectDirDesc=[name] qayerga o‘rnatilsin?
SelectDirLabel3=[name] quyidagi papkaga o‘rnatiladi.
SelectDirBrowseLabel=Davom etish uchun "Keyingi" tugmasini bosing. Boshqa papka kerak bo‘lsa, "Tanlash" ni bosing.
DiskSpaceGBLabel=Kamida [gb] GB bo‘sh joy kerak.
DiskSpaceMBLabel=Kamida [mb] MB bo‘sh joy kerak.
WizardSelectTasks=Qo‘shimcha
SelectTasksDesc=Yana nima qilinsin?
SelectTasksLabel2=Kerakligini belgilang va davom eting.
WizardPreparing=Tayyorlanmoqda
PreparingDesc=[name] o‘rnatishga tayyorlanmoqda.
WizardInstalling=O‘rnatilmoqda
InstallingLabel=[name] o‘rnatilmoqda, biroz kuting.
FinishedHeadingLabel=[name] o‘rnatildi
FinishedLabelNoIcons=[name] kompyuteringizga o‘rnatildi.
FinishedLabel=[name] kompyuteringizga o‘rnatildi. Uni ekran tepasidan topasiz.
ClickFinish=Yopish uchun "Tayyor" tugmasini bosing.
StatusClosingApplications=Ochiq dastur yopilmoqda...
StatusCreateDirs=Papkalar yaratilmoqda...
StatusExtractFiles=Fayllar ko‘chirilmoqda...
StatusCreateIcons=Yorliqlar yaratilmoqda...
StatusSavingUninstall=O‘chirish ma’lumotlari saqlanmoqda...
StatusRunProgram=Yakunlanmoqda...
ConfirmUninstall=%1 dasturini o‘chirmoqchimisiz?
UninstallStatusLabel=%1 o‘chirilmoqda, biroz kuting.
UninstalledAll=%1 o‘chirildi.
WizardUninstalling=O‘chirilmoqda
StatusUninstalling=%1 o‘chirilmoqda...

[CustomMessages]
DesktopIcon=Ish stoliga yorliq qo‘yish
RunNow={#AppName} ni ishga tushirish
DeleteData=Vazifalar, eslatmalar va sozlamalar ham o‘chirilsinmi?%n%nQayta o‘rnatmoqchi bo‘lsangiz, "Yo‘q" ni bosing.

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"

[Files]
Source: "..\publish\Notcha.exe"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; "Windows bilan yoqish"ni dasturning o'zi yozadi, o'chirishda shu yozuv tozalanadi
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:RunNow}"; Flags: nowait postinstall skipifsilent
; Dastur o'zini yangilaganda (/SILENT) oyna chiqmaydi, shuning uchun qayta ochib qo'yamiz
Filename: "{app}\{#AppExe}"; Flags: nowait; Check: WizardSilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im ""{#AppExe}"""; Flags: runhidden waituntilterminated; RunOnceId: "StopApp"

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if (CurUninstallStep <> usPostUninstall) or UninstallSilent then
    Exit;
  DataDir := ExpandConstant('{userappdata}\{#AppName}');
  if DirExists(DataDir) and
     (MsgBox(CustomMessage('DeleteData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES) then
    DelTree(DataDir, True, True, True);
end;
