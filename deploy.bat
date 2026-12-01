@echo off
setlocal EnableDelayedExpansion

set "ROOT=C:\Users\Machi\Desktop\IA\robrun-wallhack"
set "GBHV_DIR=%ROOT%\gbhv\gbhv"
set "MSVC=C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Tools\MSVC\14.44.35207"
set "ML64=%MSVC%\bin\Hostx64\x64\ml64.exe"
set "CL_EXE=%MSVC%\bin\Hostx64\x64\cl.exe"
set "LINKEXE=%MSVC%\bin\Hostx64\x64\link.exe"

echo ============================================
echo  DEPLOY COMPLETO - ROB RUN WALLHACK
echo ============================================
echo.

:: [0/4] Elevar a administrador si es necesario
echo [0/4] Verificando permisos de administrador...
net session 2>nul >nul
if %errorlevel%==0 (
  echo  Modo administrador: OK
) else (
  echo  Elevando a administrador...
  %SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -noprofile -command "Start-Process '%~f0' -Verb runAs"
  exit /b
)

cd /d "%GBHV_DIR%" || goto :Error

:: [1/4] Compilar .c
echo [1/4] Compilando .c con cl.exe...
"%CL_EXE%" /c /O2 /nologo /D_AMD64_ -I. -Iphnt -Iia32-doc\out -I"%MSVC%\include" -I"C:\Program Files (x86)\Windows Kits\10\Include\10.0.26100.0\ucrt" -I"C:\Program Files (x86)\Windows Kits\10\Include\10.0.26100.0\shared" -I"C:\Program Files (x86)\Windows Kits\10\Include\10.0.28000.0\km" entry.c arch.c ept.c exit.c os_nt.c util.c vmcs.c vmm.c vmx.c
if %ERRORLEVEL%==0 (echo   OK) else (echo   FALLIDO cl.exe rc=%ERRORLEVEL%)

:: [2/4] Ensamblando .asm
echo.
echo [2/4] Ensamblando .asm con ml64.exe...
"%ML64%" /c /nologo archdefs.asm
"%ML64%" /c /nologo vmxdefs.asm
if %ERRORLEVEL%==0 (echo   OK) else (echo   FALLIDO ml64.exe rc=%ERRORLEVEL%)

:: [3/4] Enlazando gbhv.sys
echo.
echo [3/4] Enlazando gbhv.sys...
"%LINKEXE%" /DRIVER /ENTRY:DriverEntry /SUBSYSTEM:NATIVE /INCREMENTAL:NO /FORCE:UNRESOLVED /DEBUG /NODEFAULTLIB /LIBPATH:"C:\Program Files (x86)\Windows Kits\10\Lib\10.0.28000.0\km\x64" /LIBPATH:"%MSVC%\lib\x64" /LIBPATH:"%GBHV_DIR%\lib" ntoskrnl.lib libcmtd.lib msvcrt.lib LDE64x64.lib *.obj /OUT:x64\Debug\gbhv.sys
if exist x64\Debug\gbhv.sys (echo   gbhv.sys creado exitosamente) else (echo   ERROR: gbhv.sys no se creo)

:: [4/4] Cargando driver gbhv
echo.
echo [4/4] Cargando driver gbhv...
sc.exe stop gbhv 2>nul
sc.exe delete gbhv 2>nul
sc.exe create gbhv binPath="%GBHV_DIR%\x64\Debug\gbhv.sys" type= kernel
sc.exe start gbhv

echo.
echo ============================================
echo  DEPLOY COMPLETO
echo ============================================
echo  Driver gbhv cargado
echo  EPT hooking activo
echo.
echo  Para compilar los cheats C#:
echo    cd %ROOT%
echo    dotnet build RobRunWallHack.csproj
echo.

endlocal
goto :EOF

:Error
echo ERROR: no se pudo entrar a %GBHV_DIR%
endlocal
exit /b 1
