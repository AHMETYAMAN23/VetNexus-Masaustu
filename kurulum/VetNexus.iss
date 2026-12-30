; VetNexus kurulum betiği (Inno Setup 6)
; Derlemek için: kurulum\derle.ps1  (önce uygulamayı yayınlar, sonra bu betiği derler)

#define AppName "VetNexus"
#define AppVersion "1.0.0"
#define AppPublisher "Ahmet YAMAN"
#define AppExe "VetNexus.exe"

[Setup]
AppId={{6F1C2B9E-4D7A-4E5B-9C3F-2A8D1E0B7C64}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
InfoBeforeFile=bilgi.txt
OutputDir=cikti
OutputBaseFilename=VetNexus-Kurulum-{#AppVersion}
SetupIconFile=..\desktop\VetNexus.UI\Assets\vetnexus.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Ekran görüntüsü derlemesi (/DEKRAN) yönetici onayı istemeden kullanıcıya kurar; teslim edilen kurulum yöneticiyle kurar.
#ifdef EKRAN
PrivilegesRequired=lowest
#else
PrivilegesRequired=admin
#endif
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Uygulama: .NET 8 içinde gelir (self-contained), ayrıca .NET kurmak gerekmez.
Source: "yayin\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
; Kuruluma özel ayar dosyası: LocalDB bağlantısı, demo parolaları, yapay zeka kapalı.
Source: "appsettings.kurulum.json"; DestDir: "{app}"; DestName: "appsettings.json"; Flags: onlyifdoesntexist
; SQL Server LocalDB: yalnız bilgisayarda hiç yoksa kurulur.
Source: "SqlLocalDB.msi"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: LocalDbMissing

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "msiexec.exe"; Parameters: "/i ""{tmp}\SqlLocalDB.msi"" /qn /norestart IACCEPTSQLLOCALDBLICENSETERMS=YES"; StatusMsg: "SQL Server LocalDB kuruluyor (birkaç dakika sürebilir)..."; Flags: waituntilterminated; Check: LocalDbMissing
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
{ LocalDB kuruluysa kayıt defterinde sürüm alt anahtarı bulunur (örneğin 15.0, 16.0, 17.0). }
function LocalDbMissing: Boolean;
var
  Versions: TArrayOfString;
begin
  Result := not (RegGetSubkeyNames(HKLM64, 'SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions', Versions)
    and (GetArrayLength(Versions) > 0));
end;
