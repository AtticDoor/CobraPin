@echo off
REM Start MPF in virtual mode for VPE Unity testing
REM Adjust the cd path if your machine folder is elsewhere
cd C:\CobraPin\tutorial\unity-bcp-server\Assets\StreamingAssets\MpfMachineFolder
python -m mpf -c config,config_vpe -b
pause
