@echo off
REM Unity Visual Pinball Engine (VPE) or pure virtual test.
REM Loads config.yaml + config/config_vpe.yaml so platform is virtual.
REM OPP config is not modified.
REM
REM Works on both PCs: uses mpf if it is on PATH, otherwise py -m mpf.
cd /d "%~dp0"
echo Starting MPF in VPE / virtual mode (no hardware)...
call :run -c config,config_vpe
goto :eof

:run
where mpf >nul 2>&1
if %errorlevel%==0 (
  mpf %*
  exit /b %errorlevel%
)
py -m mpf %*
exit /b %errorlevel%
