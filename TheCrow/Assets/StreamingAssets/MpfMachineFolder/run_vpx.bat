@echo off
REM Classic Visual Pinball (VPX) via the MPF COM bridge.
REM Keeps config.yaml as OPP. The --vpx flag overrides the platform at runtime only.
REM
REM Works on both PCs: uses mpf if it is on PATH, otherwise py -m mpf.
REM
REM One-time setup (Administrator CMD):
REM   py register_vpcom.py --register
REM
REM Run order:
REM   1. Start VPX as Administrator
REM   2. Run this bat
REM   3. Launch the table in VPX
cd /d "%~dp0"
echo Starting MPF with VPX platform override (--vpx)...
call :run both --vpx
goto :eof

:run
where mpf >nul 2>&1
if %errorlevel%==0 (
  mpf %*
  exit /b %errorlevel%
)
py -m mpf %*
exit /b %errorlevel%
