@echo off
rem Builds 9-Kings-Mod-Launcher.exe with the C# compiler that comes with Windows (.NET Framework 4.x).
rem The game icon (src\spiel.ico) is not in the repository. If you put it there, it is included.
cd /d "%~dp0"
set ICON=
if exist src\spiel.ico set ICON=/win32icon:src\spiel.ico
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /optimize+ /out:"9-Kings-Mod-Launcher.exe" %ICON% /win32manifest:src\app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll src\Launcher.cs src\Beschreibungen.cs src\Optik.cs src\Spielstaende.cs src\Plattform.cs src\Installieren.cs src\Spielstandwahl.cs src\Spielstandknoepfe.cs src\ErsterStart.cs src\Fortschritt.cs src\Runs.cs src\Bildlaufleiste.cs
