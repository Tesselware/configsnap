# Release artifacts

Release 0.2.0 produces a portable ZIP for win-x64 and can produce an Inno Setup installer when Inno Setup 6 is installed.

## Local build

~~~powershell
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
~~~

Expected outputs:

- release/Tesselware-ConfigSnap-0.2.0-win-x64.zip
- release/installer/Tesselware-ConfigSnap-0.2.0-win-x64-setup.exe when ISCC is available

The portable ZIP contains the published application, LICENSE, PRIVACY.md and README.md. It is framework-dependent and requires Windows 11 with the .NET 8 Desktop Runtime.

