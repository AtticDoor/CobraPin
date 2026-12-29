@echo off
REM Real CobraPin hardware. Uses config.yaml (platform: opp, COM3+COM4).
REM Does not touch the virtual / VPX overrides.
cd /d "%~dp0"
echo Starting MPF on real hardware (OPP / COM3+COM4)...
mpf both
