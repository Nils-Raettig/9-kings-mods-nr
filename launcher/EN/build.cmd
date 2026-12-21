@echo off
rem Baut GameStar-Mod-Launcher.exe mit dem C#-Compiler, der bei Windows (.NET Framework 4.x) dabei ist.
rem Das Spiel-Symbol (src\spiel.ico) ist nicht im Repository. Liegt es dort, wird es eingebunden.
cd /d "%~dp0"
set ICON=
if exist src\spiel.ico set ICON=/win32icon:src\spiel.ico
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /optimize+ /out:"GameStar-Mod-Launcher.exe" %ICON% /win32manifest:src\app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll src\Launcher.cs src\Beschreibungen.cs src\Optik.cs src\Spielstaende.cs src\GameStarLogo.cs src\Plattform.cs src\Installieren.cs src\Spielstandwahl.cs src\Spielstandknoepfe.cs src\ErsterStart.cs
