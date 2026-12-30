@echo off
REM Real CobraPin hardware. Uses config.yaml (platform: opp, COM3+COM4).
REM Does not touch the virtual / VPX overrides.
REM
REM Works on both PCs: uses mpf if it is on PATH, otherwise py -m mpf.
cd /d "%~dp0"
echo Starting MPF on real hardware (OPP / COM3+COM4)...
call :run both
goto :eof

:run
where mpf >nul 2>&1
if %errorlevel%==0 (
  mpf %*
  exit /b %errorlevel%
)
py -m mpf %*
exit /b %errorlevel%
