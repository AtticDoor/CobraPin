using UnityEditor;
using UnityEngine;

// Pinball -> CobraPin -> Create Switch Markers
// Builds a grid of named cubes, one per switch in hardware_map.txt.
// Drag each marker onto the playfield, then turn it into a VPE Trigger
// (or wire it in Pinball -> Switch Manager).
public static class CreateSwitchMarkers
{
    static readonly string[] Switches =
    {
        "s_flipper_left", "s_flipper_right", "s_start_btn", "s_ball_launch_button",
        "s_3bank_right", "s_3bank_mid", "s_3bank_left",
        "s_rl_standup", "s_rr_standup",
        "s_left_outlane", "s_left_inlane", "s_left_slingshot",
        "s_right_outlane", "s_right_inlane", "s_right_slingshot",
        "s_trough1", "s_trough2", "s_trough3", "s_trough4", "s_trough5",
        "s_shooter_lane",
        "s_orbit_left", "s_orbit_center", "s_vuk_left",
        "s_ll_standup", "s_lr_standup",
        "s_right_ramp_standup_right", "s_right_ramp_standup_left",
        "s_right_ramp_exit", "s_right_ramp_enter",
        "s_left_ramp_exit", "s_left_ramp_enter",
        "s_top_rollover_right", "s_top_rollover_mid", "s_top_rollover_left",
        "s_left_ramp_standup_right", "s_left_ramp_standup_left",
        "s_left_return_lane", "s_center_ramp_standup", "s_upper_ball_launch",
        "s_lower_super_vuk", "s_left_orbit_rollover", "s_upper_vuk",
        "s_pop_right", "s_pop_bottom", "s_pop_left",
        "s_shark_scoop", "s_under_playfield_ramp_enter", "s_upper_right_shark_rollover",
        "s_2bank_bottom", "s_spinner", "s_center_ramp_exit"
    };

    [MenuItem("Pinball/CobraPin/Create Switch Markers")]
    public static void Create()
    {
        var root = new GameObject("CobraPin Switches");
        Undo.RegisterCreatedObjectUndo(root, "Create Switch Markers");

        const int columns = 8;
        const float spacing = 0.08f;

        for (int i = 0; i < Switches.Length; i++)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = Switches[i];
            marker.transform.SetParent(root.transform, false);
            marker.transform.localScale = new Vector3(0.04f, 0.005f, 0.04f);
            marker.transform.localPosition = new Vector3(
                (i % columns) * spacing,
                0.02f,
                (i / columns) * spacing);
            Undo.RegisterCreatedObjectUndo(marker, "Create Switch Marker");
        }

        Selection.activeGameObject = root;
        Debug.Log($"Created {Switches.Length} switch markers under 'CobraPin Switches'. Drag each onto the playfield.");
    }
}
