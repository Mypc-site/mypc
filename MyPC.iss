; ============================================================
; Script do Inno Setup para o MyPC
; ============================================================
; Este arquivo NAO faz parte do projeto Visual Studio (.csproj).
; Ele e usado por um programa separado, o Inno Setup Compiler,
; que le este script e gera um instalador classico (Setup.exe).
;
; PASSO A PASSO:
; 1) Baixe e instale o Inno Setup (gratuito):
;    https://jrsoftware.org/isinfo.php
;
; 2) Publique o MyPC primeiro (gera o .exe autocontido).
;    No Visual Studio: botao direito no projeto MyPC -> Publicar
;    (Target Runtime: win-x64, Self-contained, Produce single file)
;    Ou pelo terminal, dentro da pasta do projeto:
;
;    dotnet publish -c Release -r win-x64 --self-contained true ^
;      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
;
;    Isso cria o arquivo MyPC.exe dentro de:
;    bin\Release\net8.0-windows\win-x64\publish\
;
; 3) Ajuste a linha "SourceFilesFolder" abaixo (mais para baixo neste
;    arquivo) apontando para essa pasta "publish", caso o caminho no
;    seu computador seja diferente.
;
; 4) Abra este arquivo (MyPC.iss) no Inno Setup Compiler e clique em
;    "Compile" (ou aperte F9). O instalador final (Setup.exe) sera
;    gerado dentro da pasta "installer\Output".
; ============================================================

#define MyAppName "MyPC"
#define MyAppVersion "1.1"
#define MyAppPublisher "MyPC"
#define MyAppExeName "MyPC.exe"

; Caminho onde estao os arquivos publicados do app (o .exe gerado
; pelo "dotnet publish" ou pelo assistente de Publicar do Visual Studio).
; Ajuste aqui se a pasta no seu PC for diferente.
#define SourceFilesFolder "..\bin\Release\net8.0-windows\win-x64\publish"

[Setup]
; Um identificador unico para este instalador (nao mude depois de
; distribuir a primeira versao, senao o Windows nao reconhece
; atualizacoes como "o mesmo programa").
AppId={{B7E2B6E1-9F3D-4F2A-8E27-9C6C6C6D6A11}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}

; Usa a mesma logo do app tambem no proprio instalador (Setup.exe)
SetupIconFile=..\Assets\logo.ico

; Pasta padrao de instalacao, algo como:
; C:\Program Files\MyPC
DefaultDirName={autopf}\{#MyAppName}

; Nome que aparece no menu iniciar
DefaultGroupName={#MyAppName}

; Onde o instalador final (Setup.exe) sera salvo apos compilar
OutputDir=Output
OutputBaseFilename=MyPC-Setup

; Deixa o instalador com aparencia moderna (assistente com barra lateral)
WizardStyle=modern

; Comprime o instalador para ficar menor
Compression=lzma
SolidCompression=yes

; Instalador de 64 bits (combina com o "win-x64" do publish)
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
; Essa opcao aparece como uma caixa de selecao no instalador,
; perguntando se o usuario quer um atalho na Area de Trabalho.
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Copia o .exe (e qualquer outro arquivo da pasta publish) para a
; pasta de instalacao escolhida pelo usuario.
Source: "{#SourceFilesFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Atalho no Menu Iniciar
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
; Atalho de desinstalacao no Menu Iniciar
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
; Atalho na Area de Trabalho (so criado se o usuario marcar a opcao)
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Oferece a opcao de abrir o app logo apos terminar a instalacao
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
