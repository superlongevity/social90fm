@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "T=%TEMP%\social90fm-stampi"
set "OPZ=/nologo /noconfig /codepage:65001 /utf8output /target:library /unsafe /optimize+ /nowarn:0169,0414,0649,1701,1702"
if not exist "%CSC%" goto manca
if exist Social90FM.dll del Social90FM.dll
if exist Social90FM.dll goto aperto
if exist "%T%" rmdir /s /q "%T%"
mkdir "%T%"
type nul > compilazione.log
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\BepInEx.Core.dll" stampi\BepInEx.Core.cs >> compilazione.log 2>&1
if not exist "%T%\BepInEx.Core.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\Il2CppInterop.Runtime.dll" stampi\Il2CppInterop.Runtime.cs >> compilazione.log 2>&1
if not exist "%T%\Il2CppInterop.Runtime.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\Il2Cppmscorlib.dll" /r:Il2CppInterop.Runtime.dll stampi\Il2Cppmscorlib.cs >> compilazione.log 2>&1
if not exist "%T%\Il2Cppmscorlib.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\BepInEx.Unity.IL2CPP.dll" /r:BepInEx.Core.dll /r:Il2CppInterop.Runtime.dll stampi\BepInEx.Unity.IL2CPP.cs >> compilazione.log 2>&1
if not exist "%T%\BepInEx.Unity.IL2CPP.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\UnityEngine.CoreModule.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll stampi\UnityEngine.CoreModule.cs >> compilazione.log 2>&1
if not exist "%T%\UnityEngine.CoreModule.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\UnityEngine.TextRenderingModule.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll stampi\UnityEngine.TextRenderingModule.cs >> compilazione.log 2>&1
if not exist "%T%\UnityEngine.TextRenderingModule.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\UnityEngine.TextCoreTextEngineModule.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll /r:UnityEngine.TextRenderingModule.dll stampi\UnityEngine.TextCoreTextEngineModule.cs >> compilazione.log 2>&1
if not exist "%T%\UnityEngine.TextCoreTextEngineModule.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\UnityEngine.UIElementsModule.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll /r:UnityEngine.TextRenderingModule.dll /r:UnityEngine.TextCoreTextEngineModule.dll stampi\UnityEngine.UIElementsModule.cs >> compilazione.log 2>&1
if not exist "%T%\UnityEngine.UIElementsModule.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\UnityEngine.AssetBundleModule.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll stampi\UnityEngine.AssetBundleModule.cs >> compilazione.log 2>&1
if not exist "%T%\UnityEngine.AssetBundleModule.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\UnityEngine.ImageConversionModule.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll stampi\UnityEngine.ImageConversionModule.cs >> compilazione.log 2>&1
if not exist "%T%\UnityEngine.ImageConversionModule.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\SI.Core.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll stampi\SI.Core.cs >> compilazione.log 2>&1
if not exist "%T%\SI.Core.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\SI.Bindable.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:SI.Core.dll stampi\SI.Bindable.cs >> compilazione.log 2>&1
if not exist "%T%\SI.Bindable.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\FM.UI.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll /r:SI.Core.dll /r:SI.Bindable.dll stampi\FM.UI.cs >> compilazione.log 2>&1
if not exist "%T%\FM.UI.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\SI.Marshalling.dll" stampi\SI.Marshalling.cs >> compilazione.log 2>&1
if not exist "%T%\SI.Marshalling.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\SI.MatchTypes.dll" stampi\SI.MatchTypes.cs >> compilazione.log 2>&1
if not exist "%T%\SI.MatchTypes.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\SI.Match.dll" /r:SI.Marshalling.dll /r:UnityEngine.CoreModule.dll /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll stampi\SI.Match.cs >> compilazione.log 2>&1
if not exist "%T%\SI.Match.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" "/out:%T%\FM.Match.dll" /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:UnityEngine.CoreModule.dll /r:SI.Match.dll /r:SI.MatchTypes.dll /r:SI.Marshalling.dll stampi\FM.Match.cs >> compilazione.log 2>&1
if not exist "%T%\FM.Match.dll" goto errore
"%CSC%" %OPZ% "/lib:%T%" /out:Social90FM.dll /r:System.dll /r:System.Core.dll /r:SI.Bindable.dll /r:SI.Core.dll /r:FM.UI.dll /r:UnityEngine.ImageConversionModule.dll /r:UnityEngine.AssetBundleModule.dll /r:BepInEx.Core.dll /r:Il2CppInterop.Runtime.dll /r:Il2Cppmscorlib.dll /r:BepInEx.Unity.IL2CPP.dll /r:UnityEngine.CoreModule.dll /r:UnityEngine.UIElementsModule.dll /r:UnityEngine.TextRenderingModule.dll /r:UnityEngine.TextCoreTextEngineModule.dll /r:SI.Marshalling.dll /r:SI.MatchTypes.dll /r:SI.Match.dll /r:FM.Match.dll Social90FM.cs >> compilazione.log 2>&1
if not exist Social90FM.dll goto errore
rmdir /s /q "%T%"
echo.
echo   Social90FM e' pronta. Ora puoi aprire FM27.
goto fine
:manca
echo Compilatore di Windows non trovato: %CSC%> compilazione.log
goto errore
:aperto
echo Social90FM.dll e' in uso: chiudi FM27 e riprova.> compilazione.log
:errore
echo.
echo   Non riuscita. Il motivo e' in compilazione.log:
echo.
type compilazione.log
if exist "%T%" rmdir /s /q "%T%"
:fine
echo.
pause
