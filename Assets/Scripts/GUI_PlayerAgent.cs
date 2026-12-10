using UnityEngine;

public class GUI_PlayerAgent : MonoBehaviour
{
    [SerializeField] private EnvController _envController;
    [SerializeField] private PlayerAgent _playerAgent;

    private GUIStyle _defaultStyle = new GUIStyle();
    private GUIStyle _positiveStyle = new GUIStyle();
    private GUIStyle _negativeStyle = new GUIStyle();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _defaultStyle.fontSize = 20;
        _defaultStyle.normal.textColor = Color.yellow;

        _positiveStyle.fontSize = 20;
        _positiveStyle.normal.textColor = Color.green;

        _negativeStyle.fontSize = 20;
        _negativeStyle.normal.textColor = Color.red;
    }

    private void OnGUI()
    {
        string debugEpisode = "Episode: " + _envController.CurrentEpisode + " - Step: " + _envController.ResetTimer + " - Score: Blue (" + _envController.BlueWins + ") x Red (" + _envController.RedWins + ")";
        string debugReward = "Blue Reward: " + (_envController.BlueCumulativeReward + _playerAgent.GetCumulativeReward()).ToString();

        GUIStyle rewardStyle = (_envController.BlueCumulativeReward + _playerAgent.GetCumulativeReward()) < 0 ? _negativeStyle : _positiveStyle;

        GUI.Label(new Rect(20, 20, 500, 30), debugEpisode, _defaultStyle);
        GUI.Label(new Rect(20, 60, 500, 30), debugReward, rewardStyle);
    }
}
