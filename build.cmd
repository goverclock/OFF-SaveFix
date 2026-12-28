@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Install .NET Framework 4.x to build OFF-SaveFix.
    exit /b 1
)
if not exist bin mkdir bin
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /resource:LICENSE,LICENSE /win32icon:src\off.ico /out:bin\OFF-SaveFix.exe src\Fix.cs src\Ui.cs
if errorlevel 1 exit /b 1
echo Built bin\OFF-SaveFix.exe
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /resource:LICENSE,LICENSE /win32icon:src\off.ico /define:ENGLISH /out:bin\OFF-SaveFix-EN.exe src\Fix.cs src\Ui.cs
if errorlevel 1 exit /b 1
echo Built bin\OFF-SaveFix-EN.exe
