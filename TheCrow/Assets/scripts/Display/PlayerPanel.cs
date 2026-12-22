using UnityEngine;

/// <summary>
/// Holds the 4 PlayerDisplay slots.
/// Call SetCurrentPlayer / SetScore / SetBall from BCP or game logic.
/// </summary>
public class PlayerPanel : MonoBehaviour
{
    [Header("Slots (size 4)")]
    public PlayerDisplay[] players = new PlayerDisplay[4];

    [Header("Options")]
    [Tooltip("If true, inactive players are hidden instead of just scaled down")]
    public bool hideInactive = false;

    private int _currentPlayer = 0;
    private int _activeCount = 1;

    private void Start()
    {
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] != null)
                players[i].Init(i, $"P{i + 1}");
        }
        SetActivePlayerCount(1);
        SetCurrentPlayer(0);
    }

    /// <summary>0-based index of the player who is up.</summary>
    public void SetCurrentPlayer(int index)
    {
        _currentPlayer = Mathf.Clamp(index, 0, players.Length - 1);
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == null) continue;
            bool isCurrent = (i == _currentPlayer);
            players[i].SetCurrent(isCurrent);

            if (hideInactive)
                players[i].SetVisible(i < _activeCount);
        }
    }

    /// <summary>How many players are in the game (1-4). Affects visibility if hideInactive is on.</summary>
    public void SetActivePlayerCount(int count)
    {
        _activeCount = Mathf.Clamp(count, 1, players.Length);
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == null) continue;
            if (hideInactive)
                players[i].SetVisible(i < _activeCount);
            else
                players[i].SetVisible(true);
        }
    }

    public void SetScore(int playerIndex, long score)
    {
        if (playerIndex < 0 || playerIndex >= players.Length) return;
        players[playerIndex]?.SetScore(score);
    }

    public void SetBall(int playerIndex, int ball)
    {
        if (playerIndex < 0 || playerIndex >= players.Length) return;
        players[playerIndex]?.SetBall(ball);
    }

    public void Show(bool show)
    {
        gameObject.SetActive(show);
    }
}
