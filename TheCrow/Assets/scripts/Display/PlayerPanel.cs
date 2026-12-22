using UnityEngine;

/// <summary>
/// Holds the 4 PlayerDisplay slots and keeps them in sync with PlayerStateCache.
/// </summary>
public class PlayerPanel : MonoBehaviour
{
    [Header("Slots (size 4)")]
    public PlayerDisplay[] players = new PlayerDisplay[4];

    [Header("Options")]
    [Tooltip("If true, inactive players are hidden instead of just scaled down")]
    public bool hideInactive = false;

    private void Start()
    {
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] != null)
                players[i].Init(i, PlayerStateCache.GetName(i));
        }
        Refresh();
    }

    private void OnEnable()
    {
        PlayerStateCache.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        PlayerStateCache.Changed -= Refresh;
    }

    public void Refresh()
    {
        int current = PlayerStateCache.CurrentPlayer;
        int count = PlayerStateCache.PlayerCount;

        for (int i = 0; i < players.Length; i++)
        {
            var slot = players[i];
            if (slot == null) continue;

            slot.SetName(PlayerStateCache.GetName(i));
            slot.SetScore(PlayerStateCache.GetScore(i));
            slot.SetBall(PlayerStateCache.GetBall(i));
            slot.SetCurrent(i == current);

            if (hideInactive)
                slot.SetVisible(i < count);
            else
                slot.SetVisible(true);
        }
    }

    public void Show(bool show)
    {
        gameObject.SetActive(show);
    }

    public void SetCurrentPlayer(int index)
    {
        PlayerStateCache.SetCurrentPlayer(index);
        Refresh();
    }

    public void SetActivePlayerCount(int count)
    {
        PlayerStateCache.SetPlayerCount(count);
        Refresh();
    }

    public void SetScore(int player, long score)
    {
        PlayerStateCache.SetScore(player, score);
        Refresh();
    }

    public void SetBall(int player, int ball)
    {
        PlayerStateCache.SetBall(player, ball);
        Refresh();
    }
}
