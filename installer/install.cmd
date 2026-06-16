@echo off
setlocal

set "APP_DIR=%LOCALAPPDATA%\ZY\ZYRemote"
set "START_DIR=%APPDATA%\Microsoft\Windows\Start Menu\Programs\ZY"

if not exist "%APP_DIR%" mkdir "%APP_DIR%"
if not exist "%START_DIR%" mkdir "%START_DIR%"

copy /Y "%~dp0appsettings.Development.json" "%APP_DIR%\" >nul
copy /Y "%~dp0appsettings.json" "%APP_DIR%\" >nul
copy /Y "%~dp0zy-icon.ico" "%APP_DIR%\" >nul
copy /Y "%~dp0zy-logo.png" "%APP_DIR%\" >nul
copy /Y "%~dp0PcAgent.deps.json" "%APP_DIR%\" >nul
copy /Y "%~dp0PcAgent.dll" "%APP_DIR%\" >nul
copy /Y "%~dp0PcAgent.exe" "%APP_DIR%\" >nul
copy /Y "%~dp0PcAgent.runtimeconfig.json" "%APP_DIR%\" >nul
copy /Y "%~dp0PcAgent.staticwebassets.endpoints.json" "%APP_DIR%\" >nul
copy /Y "%~dp0web.config" "%APP_DIR%\" >nul

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$app='%APP_DIR%';" ^
  "$desktop=[Environment]::GetFolderPath('Desktop');" ^
  "$start='%START_DIR%';" ^
  "$shell=New-Object -ComObject WScript.Shell;" ^
  "$shortcut=$shell.CreateShortcut((Join-Path $desktop 'ZY Remote.lnk'));" ^
  "$shortcut.TargetPath=(Join-Path $app 'PcAgent.exe');" ^
  "$shortcut.Arguments='--port 5055';" ^
  "$shortcut.WorkingDirectory=$app;" ^
  "$shortcut.IconLocation=(Join-Path $app 'PcAgent.exe');" ^
  "$shortcut.Save();" ^
  "$menu=$shell.CreateShortcut((Join-Path $start 'ZY Remote.lnk'));" ^
  "$menu.TargetPath=(Join-Path $app 'PcAgent.exe');" ^
  "$menu.Arguments='--port 5055';" ^
  "$menu.WorkingDirectory=$app;" ^
  "$menu.IconLocation=(Join-Path $app 'PcAgent.exe');" ^
  "$menu.Save();"

start "" "%APP_DIR%\PcAgent.exe" --port 5055
endlocal
exit /b 0
