# CobraPin virtual test bench

Hardware source of truth stays OPP (COM3 + COM4) in `config/config.yaml`.
Nothing here permanently replaces that.

## Switch between real hardware and virtual

From this folder:

| Bat file | What it does |
|---|---|
| `run_hardware.bat` | Real machine. `mpf both` with platform opp. |
| `run_vpx.bat` | Classic VPX. `mpf both --vpx` (runtime override only). |
| `run_vpe.bat` | Unity VPE / no hardware. `mpf -c config,config_vpe`. |

## Classic VPX

1. One time, Administrator CMD: `python register_vpcom.py --register`
2. Start VPX as Administrator.
3. Run `run_vpx.bat`.
4. Launch the table.

The last binary table is `VPX_design/Cobrapin_RHK_Homebrew12.vpx`. It predates the
final hardware and is missing switches. A new `.vpx` cannot be generated here
(binary format). Wire the missing switches in the VPX editor using
`hardware_map.txt`. Table script needs:

```
Set Controller = CreateObject("MPF.Controller")
```

and `Controller.Run` in `Table_Init`. Switch/coil numbers are strings like `"1-0-40"`.

## Unity VPE

The machine folder is already in the right place:
`Assets/StreamingAssets/MpfMachineFolder`

1. On the table root, add component **Pinball > Game Logic Engine > Mission Pinball Framework**.
2. Click **Get Machine Description** (pulls switches, coils, lamps from this config).
3. Click **Populate Hardware** and wire the playfield items.
4. Run `run_vpe.bat` (or let the Unity launcher start MPF), then play.

`config/config_vpe.yaml` sets `platform: virtual` and starts with 3 balls in the trough
so a game can begin without hardware.
