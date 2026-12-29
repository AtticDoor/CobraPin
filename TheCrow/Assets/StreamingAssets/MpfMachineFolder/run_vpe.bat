@echo off
REM Unity Visual Pinball Engine (VPE) or pure virtual test.
REM Loads config.yaml + config/config_vpe.yaml so platform is virtual.
REM OPP config is not modified.
REM
REM Machine folder is already in the right place for VPE:
REM   Assets/StreamingAssets/MpfMachineFolder
REM
REM In the Unity table:
REM   1. Add component: Pinball > Game Logic Engine > Mission Pinball Framework
REM   2. Click Get Machine Description
REM   3. Click Populate Hardware and wire switches/coils/lamps
cd /d "%~dp0"
echo Starting MPF in VPE / virtual mode (no hardware)...
mpf -c config,config_vpe
