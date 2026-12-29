@echo off
REM Classic Visual Pinball (VPX) via the MPF COM bridge.
REM Keeps config.yaml as OPP. The --vpx flag overrides the platform at runtime only.
REM
REM One-time setup (Administrator CMD):
REM   python register_vpcom.py --register
REM
REM Run order:
REM   1. Start VPX as Administrator
REM   2. Run this bat
REM   3. Launch the table in VPX
REM
REM Table script must contain:
REM   Set Controller = CreateObject("MPF.Controller")
REM   and call Controller.Run in Table_Init
REM Switch/coil numbers must match config/hardware_map.txt
cd /d "%~dp0"
echo Starting MPF with VPX platform override (--vpx)...
mpf both --vpx
