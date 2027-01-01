; The installer. AgentScripts/pack.py calls it and passes Version, Source (files of the game), Output and Icon.
; For one user only: the game writes its records (Zaznamy) next to itself and may not do that in Program Files.

[Setup]
AppId={{7C0B7E0B-3B7D-4B0C-9E55-52D1F0A6C9A4}
AppName=Tank Destroyer
AppVersion={#Version}
AppVerName=Tank Destroyer {#Version}
AppPublisher=TomasKazda
AppPublisherURL=https://tomaskazda.itch.io/tank-destroyer
AppSupportURL=https://tomaskazda.itch.io/tank-destroyer
AppUpdatesURL=https://tomaskazda.itch.io/tank-destroyer
VersionInfoVersion={#Version}
PrivilegesRequired=lowest
DefaultDirName={autopf}\Tank Destroyer
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#Output}
OutputBaseFilename=TankDestroyer-setup-{#Version}
SetupIconFile={#Icon}
UninstallDisplayIcon={app}\TankDestroyer.exe
UninstallDisplayName=Tank Destroyer
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMANumBlockThreads=4

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "cs"; MessagesFile: "compiler:Languages\Czech.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; files an older version had and this one does not would stay and mix with the new ones
Type: filesandordirs; Name: "{app}\TankDestroyer_Data"
Type: filesandordirs; Name: "{app}\MonoBleedingEdge"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Tank Destroyer"; Filename: "{app}\TankDestroyer.exe"
Name: "{autodesktop}\Tank Destroyer"; Filename: "{app}\TankDestroyer.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TankDestroyer.exe"; Description: "{cm:LaunchProgram,Tank Destroyer}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; records of sessions; the progress of the player is elsewhere and stays
Type: filesandordirs; Name: "{app}\Zaznamy"
