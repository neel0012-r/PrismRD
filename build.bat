@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if not exist "%CSC%" (
    echo [!] .NET Framework 4.x csc.exe not found.
    pause
    exit /b 1
)

echo [*] Compiling PrismRD.exe...
"%CSC%" /nologo /target:winexe /optimize+ /out:PrismRD.exe ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:System.Xaml.dll ^
  /r:System.IO.Compression.dll ^
  /r:System.IO.Compression.FileSystem.dll ^
  PrismRD.cs

if errorlevel 1 (
    echo [!] Build failed.
    pause
    exit /b 1
)

echo [*] Build succeeded: PrismRD.exe
