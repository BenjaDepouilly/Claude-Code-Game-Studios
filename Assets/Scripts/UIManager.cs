using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    private enum State { Start, Playing, Dead, Victory }

    private State    _state = State.Start;
    private GUIStyle _style;

    private void Awake() => Time.timeScale = 0f;

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += HandleDeath;
        Enemy.OnFinalBossDied     += HandleVictory;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= HandleDeath;
        Enemy.OnFinalBossDied     -= HandleVictory;
    }

    private void HandleDeath()   { _state = State.Dead;    Time.timeScale = 0f; }
    private void HandleVictory() { _state = State.Victory; }

    private void Update()
    {
        if (_state == State.Start && Input.anyKeyDown)
        {
            _state = State.Playing;
            Time.timeScale = 1f;
        }
        else if ((_state == State.Dead || _state == State.Victory) && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void OnGUI()
    {
        if (_state == State.Playing) return;

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize  = 32,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
            };
            _style.normal.textColor = Color.white;
        }

        string msg = _state switch
        {
            State.Start   => "Press any key to start",
            State.Dead    => "You died\nPress R to restart",
            State.Victory => "Victory!\nPress R to restart",
            _             => ""
        };

        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), msg, _style);
    }
}
