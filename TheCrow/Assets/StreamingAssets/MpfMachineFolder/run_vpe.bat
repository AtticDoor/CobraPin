@echo off
REM Unity Visual Pinball Engine (VPE) or pure virtual test.
REM Loads config.yaml + config/config_vpe.yaml so platform is virtual.
REM OPP config is not modified.
REM
REM Always uses py -m mpf so it works when mpf is not on PATH.
cd /d "%~dp0"
echo Starting MPF in VPE / virtual mode (no hardware)...
call :run -c config,config_vpe
goto :eof

:run
py -m mpf %*
exit /b %errorlevel%
