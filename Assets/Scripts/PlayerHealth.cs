using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int _health = 10;

    private int                 _maxHealth;
    private Vector3             _spawnPoint;
    private Renderer            _renderer;
    private CharacterController _controller;
    private MeleeAttack         _meleeAttack;
    private float               _flashEndTime    = -1f;
    private Vector3             _knockback;
    private float               _squishStartTime = -1f;
    private bool                _dead;

    public static event System.Action OnPlayerDied;

    private void Awake()
    {
        _renderer    = GetComponent<Renderer>();
        _controller  = GetComponent<CharacterController>();
        _meleeAttack = GetComponent<MeleeAttack>();
        _maxHealth   = _health;
        _spawnPoint  = transform.position;
    }

    private void Update()
    {
        if (Time.time >= _flashEndTime)
            _renderer.material.color = Color.white;

        if (_squishStartTime > 0f)
        {
            float t = (Time.time - _squishStartTime) / 0.15f;
            if (t >= 1f)
            {
                transform.localScale = Vector3.one;
                _squishStartTime = -1f;
            }
            else
            {
                float s = t < 0.5f
                    ? Mathf.Lerp(1f, 0.92f, t / 0.5f)
                    : Mathf.Lerp(0.92f, 1f, (t - 0.5f) / 0.5f);
                transform.localScale = Vector3.one * s;
            }
        }

        if (_knockback != Vector3.zero)
        {
            _controller.Move(_knockback * Time.deltaTime);
            _knockback = Vector3.Lerp(_knockback, Vector3.zero, 15f * Time.deltaTime);
            if (_knockback.sqrMagnitude < 0.01f) _knockback = Vector3.zero;
        }
    }

    public void TakeDamage(int amount, Vector3 attackerPos)
    {
        if (_dead) return;
        _health -= amount;
        Debug.LogWarning($"Player Hit — HP: {_health}");
        _renderer.material.color = new Color(1f, 0.1f, 0.8f);
        _flashEndTime    = Time.time + 0.20f;
        _squishStartTime = Time.time;
        _meleeAttack.CancelInteraction();
        _knockback = (transform.position - attackerPos).normalized * 2f;
        if (_health <= 0)
        {
            _dead = true;
            Interactable.ApplyDeathPenalty(transform.position);
            OnPlayerDied?.Invoke();
        }
    }
}
