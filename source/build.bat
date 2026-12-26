@echo off
rem Builds MP4toMKV.exe with the C# compiler that ships with Windows. Nothing to install.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ ^
  /out:..\MP4toMKV.exe /win32icon:app.ico /win32manifest:app.manifest ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll *.cs
if errorlevel 1 (pause) else (echo Built MP4toMKV.exe & timeout /t 3 >nul)
