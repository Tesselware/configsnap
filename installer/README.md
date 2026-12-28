# Installer

## Portable package

Run this command from the repository root:

~~~powershell
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
~~~

The ZIP is created at:

~~~text
release\Tesselware-ConfigSnap-0.2.0-win-x64.zip
~~~

The portable package requires Windows 11 and the .NET 8 Desktop Runtime. Extract the ZIP to a writable folder and run ConfigSnap.exe.

## Inno Setup installer

Run:

~~~powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
~~~

The script always builds the portable ZIP. If Inno Setup 6 is available through iscc or its standard Windows installation paths, it also creates:

~~~text
release\installer\Tesselware-ConfigSnap-0.2.0-win-x64-setup.exe
~~~

The installer uses a per-user path:

~~~text
%LOCALAPPDATA%\Programs\Tesselware\ConfigSnap
~~~

It does not request administrator rights. The Start menu entry includes ConfigSnap and its uninstaller.

## Removal

For an installed build, use Windows Settings or the Start menu uninstaller. For the portable build, close ConfigSnap and remove the extracted folder.

## Known limitations

- The Inno Setup compiler is optional and may be absent from a clean build machine.
- The installer does not create a service, scheduled task or elevated component.
- ConfigSnap 0.2.0 stores snapshots and history locally. It remains framework-dependent in the portable package.
