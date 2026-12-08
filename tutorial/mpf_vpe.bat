@echo off
REM Start MPF in virtual mode for VPE Unity testing
REM Usage: double-click or run from the tutorial folder
cd /d "%~dp0"
python -m mpf -c config,config_vpe -b
pause
