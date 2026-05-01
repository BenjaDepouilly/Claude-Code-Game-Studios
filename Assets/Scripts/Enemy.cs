using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    public enum EnemyType { Aggressive, Defensive, Elite, MiniBoss, Boss }

    [SerializeField] private EnemyType _enemyType      = EnemyType.Aggressive;
    [SerializeField] private int   _health             = 3;
    [SerializeField] private float _moveSpeed          = 6.5f;
    [SerializeField] private float _stopRange          = 0.8f;
    [SerializeField] private float _retreatRange       = 0f;
    [SerializeField] private int   _damage             = 1;
    [SerializeField] private float _attackCooldown     = 0.45f;

    private CharacterController _controller;
    private Transform    _player;
    private PlayerHealth _playerHealth;
    private float        _nextAttackTime;
    private Renderer     _renderer;
    [SerializeField] private Color _baseColor = new Color(0.92f, 0.10f, 0.06f);
    private float        _flashEndTime  = -1f;
    private Vector3      _knockback;
    private bool         _dead;
    private float        _punchStartTime = -1f;
    private float        _deathStartTime = -1f;
    private bool         _locked;
    private Vector3      _baseScale;
    private float        _aggroRange  = Mathf.Infinity; // Infinity = always chasing (normal enemies)
    private bool         _aggroed;
    private Vector3      _homePosition;
    private float        _auraNextSpawnTime = -1f;

    public static bool MiniBossDefeated;
    public static event System.Action OnMiniBossDied;
    public static event System.Action OnFinalBossDied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetStaticState()
    {
        MiniBossDefeated = false;
        OnMiniBossDied   = null;
        OnFinalBossDied  = null;
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _renderer   = GetComponent<Renderer>();
        _renderer.material.color = _baseColor;
        _renderer.material.SetFloat("_Smoothness", 0.15f);
        _renderer.material.SetFloat("_Glossiness", 0.15f);

        var go = GameObject.FindWithTag("Player");
        if (go != null)
        {
            _player       = go.transform;
            _playerHealth = go.GetComponent<PlayerHealth>();
        }

        _nextAttackTime = Time.time + _attackCooldown;
        _baseScale      = transform.localScale;
        _homePosition   = transform.position;
    }

    public void Configure(EnemyType type)
    {
        _enemyType = type;
        if (type == EnemyType.Defensive)
        {
            _moveSpeed      = 3f;
            _stopRange      = 3.5f;
            _retreatRange   = 2f;
            _attackCooldown = 0.7f;
            _baseColor      = new Color(0.72f, 0.16f, 0.12f);
        }
        else if (type == EnemyType.Elite)
        {
            _health         = 5;
            _moveSpeed      = 9f;
            _stopRange      = 0.6f;
            _retreatRange   = 0f;
            _attackCooldown = 0.28f;
            _baseColor      = new Color(0.42f, 0.02f, 0.02f);
        }
        else if (type == EnemyType.MiniBoss)
        {
            _health         = 15;
            _moveSpeed      = 7f;
            _stopRange      = 1.0f;
            _retreatRange   = 0f;
            _attackCooldown = 0.30f;
            _damage         = 2;
            _baseColor      = new Color(0.92f, 0.28f, 0.0f); // searing orange — zero green keeps it far from resource gold
            _aggroRange     = 8f;
            transform.localScale = Vector3.one * 1.8f;
        }
        else if (type == EnemyType.Boss)
        {
            _health         = 30;
            _moveSpeed      = 7.5f;
            _stopRange      = 1.1f;
            _retreatRange   = 0f;
            _attackCooldown = 0.20f;
            _damage         = 3;
            _baseColor      = new Color(0.32f, 0.0f, 0.85f); // intense violet — vivid, dominant
            _aggroRange     = 5f;
            _locked         = true;
            transform.localScale = Vector3.one * 2.5f;
        }

        if (_renderer != null)
        {
            float smoothness = type == EnemyType.Defensive ? 0.06f
                             : type == EnemyType.Elite     ? 0.50f
                             : type == EnemyType.MiniBoss  ? 0.65f
                             : type == EnemyType.Boss      ? 0.88f
                             : 0.15f;
            // Boss starts dark metallic grey while locked; Unlock() restores _baseColor
            Color c = (type == EnemyType.Boss) ? new Color(0.20f, 0.20f, 0.24f) : _baseColor;
            _renderer.material.color = c;
            _renderer.material.SetFloat("_Smoothness", smoothness);
            _renderer.material.SetFloat("_Glossiness", smoothness);
            // Boss emission starts off while dormant
            if (type == EnemyType.Boss)
            {
                _renderer.material.DisableKeyword("_EMISSION");
                _renderer.material.SetColor("_EmissionColor", Color.black);
            }
        }
        _baseScale = transform.localScale;
    }

    private void Unlock()
    {
        _locked = false;
        transform.localScale = _baseScale;
        if (_renderer != null)
        {
            _renderer.material.color = _baseColor;
            _renderer.material.SetFloat("_Smoothness", 0.88f);
            _renderer.material.SetFloat("_Glossiness", 0.88f);
            _renderer.material.EnableKeyword("_EMISSION");
            _renderer.material.SetColor("_EmissionColor", _baseColor * 0.5f);
        }
        Debug.Log("=== THE FINAL BOSS AWAKENS! ===");
    }

    private void Update()
    {
        if (_deathStartTime > 0f)
        {
            float t = (Time.time - _deathStartTime) / 0.18f;
            if (t >= 1f)
            {
                // Events fire when animation completes, not at the kill frame
                if (_enemyType == EnemyType.MiniBoss) { MiniBossDefeated = true; OnMiniBossDied?.Invoke(); }
                else if (_enemyType == EnemyType.Boss) OnFinalBossDied?.Invoke();
                Destroy(gameObject);
                return;
            }
            transform.localScale = _baseScale * (1f - t);
            return;
        }

        if (_dead) return;

        if (_locked)
        {
            if (MiniBossDefeated)
                Unlock();
            else
            {
                // Slow ominous pulse while dormant
                transform.localScale = _baseScale * (1f + Mathf.Sin(Time.time * 0.9f) * 0.04f);
                return;
            }
        }

        if (Time.time >= _flashEndTime)
        {
            if (_enemyType == EnemyType.Boss)
            {
                // Color + emission pulse — creates a strong glow feel
                float cp = (Mathf.Sin(Time.time * 1.3f) + 1f) * 0.5f;
                _renderer.material.color = Color.Lerp(_baseColor, new Color(0.58f, 0.12f, 1.0f), cp * 0.40f);
                _renderer.material.SetColor("_EmissionColor", _baseColor * (0.4f + cp * 1.6f));
            }
            else if (_enemyType == EnemyType.MiniBoss)
            {
                // Subtle heat shimmer — brightens toward white at peak
                float cp = (Mathf.Sin(Time.time * 2.2f) + 1f) * 0.5f;
                _renderer.material.color = Color.Lerp(_baseColor, Color.white, cp * 0.18f);
            }
            else
            {
                _renderer.material.color = _baseColor;
            }
        }

        if (_punchStartTime > 0f)
        {
            float t = (Time.time - _punchStartTime) / 0.15f;
            if (t >= 1f)
            {
                transform.localScale = _baseScale;
                _punchStartTime = -1f;
            }
            else
            {
                float s = t < 0.4f
                    ? Mathf.Lerp(1f, 1.15f, t / 0.4f)
                    : Mathf.Lerp(1.15f, 1f, (t - 0.4f) / 0.6f);
                transform.localScale = _baseScale * s;
            }
        }
        else if (_enemyType == EnemyType.MiniBoss)
        {
            // Rapid aggressive pulse — 2.2 Hz, 8% amplitude
            transform.localScale = _baseScale * (1f + Mathf.Sin(Time.time * 2.2f) * 0.08f);
        }
        else if (_enemyType == EnemyType.Boss)
        {
            // Slow ominous pulse — 1.1 Hz, 5% amplitude
            transform.localScale = _baseScale * (1f + Mathf.Sin(Time.time * 1.1f) * 0.05f);
        }

        // Boss aura — continuous violet particle drift when alive and unlocked
        if (_enemyType == EnemyType.Boss && Time.time >= _auraNextSpawnTime)
        {
            _auraNextSpawnTime = Time.time + 0.12f;
            Vector3 ap  = transform.position
                        + Vector3.up * Random.Range(0.3f, 1.5f)
                        + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
            Vector3 vel = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 0.8f), Random.Range(-0.4f, 0.4f));
            VFX.SpawnAuraParticle(ap, vel, _baseColor);
        }

        Vector3 move = Vector3.down * 9.81f;

        if (_knockback != Vector3.zero)
        {
            move += _knockback;
            _knockback = Vector3.Lerp(_knockback, Vector3.zero, 18f * Time.deltaTime);
            if (_knockback.sqrMagnitude < 0.01f) _knockback = Vector3.zero;
        }
        else if (_player != null)
        {
            if (transform.position.z < 0f)
            {
                move += Vector3.forward * _moveSpeed;
                transform.forward = Vector3.forward;
            }
            else if (_player.position.z >= 0f)
            {
                float dist = Vector3.Distance(transform.position, _player.position);
                Vector3 dir = (_player.position - transform.position).normalized;

                // Aggro on entry; de-aggro when player retreats beyond 2.5× the trigger radius
                if (!_aggroed && dist <= _aggroRange)         _aggroed = true;
                if ( _aggroed && dist > _aggroRange * 2.5f)   _aggroed = false;

                if (!_aggroed)
                {
                    // Leash: range-limited enemies walk back to spawn when idle
                    if (_aggroRange < Mathf.Infinity)
                    {
                        float homeDist = Vector3.Distance(transform.position, _homePosition);
                        if (homeDist > 0.5f)
                        {
                            Vector3 homeDir = (_homePosition - transform.position).normalized;
                            move += homeDir * _moveSpeed;
                            transform.forward = homeDir;
                        }
                    }
                }
                else if (_enemyType == EnemyType.Defensive && dist < _retreatRange)
                {
                    move += -dir * _moveSpeed;
                    transform.forward = dir;
                }
                else if (dist > _stopRange)
                {
                    move += dir * _moveSpeed;
                    transform.forward = dir;
                }
                else if (_playerHealth != null && Time.time >= _nextAttackTime)
                {
                    _nextAttackTime = Time.time + _attackCooldown;
                    _playerHealth.TakeDamage(_damage, transform.position);
                }
            }
        }

        _controller.Move(move * Time.deltaTime);
    }

    private void SpawnDrop()
    {
        int count = _enemyType == EnemyType.MiniBoss ? 3
                  : _enemyType == EnemyType.Boss     ? 0
                  : 1;
        for (int i = 0; i < count; i++)
        {
            float   angle = count > 1 ? (i / (float)count) * Mathf.PI * 2f : 0f;
            float   dist  = count > 1 ? Random.Range(0.3f, 0.8f) : 0f;
            Vector3 pos   = new Vector3(
                transform.position.x + Mathf.Cos(angle) * dist,
                0.3f,
                transform.position.z + Mathf.Sin(angle) * dist);

            GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drop.name = "Resource";
            drop.transform.position   = pos;
            drop.transform.localScale = Vector3.one * 0.35f;
            var dropMat = drop.GetComponent<Renderer>().material;
            dropMat.color = new Color(0.72f, 0.55f, 0.08f);
            dropMat.SetFloat("_Smoothness", 0.35f);
            dropMat.SetFloat("_Glossiness", 0.35f);
            var interactable = drop.AddComponent<Interactable>();
            interactable.canRespawn      = false;
            interactable.interactionType = Interactable.InteractionType.AutoPickup;
            interactable.resourceName    = "Arma";
        }
    }

    public void TakeDamage(int amount)
    {
        if (_dead)   return;
        if (_locked) return;
        _health -= amount;
        if (_health <= 0)
        {
            _dead = true;
            _punchStartTime = -1f;
            transform.localScale = _baseScale;
            SpawnDrop();
            VFX.DeathBurst(transform.position + Vector3.up * 0.5f, _baseColor);
            _deathStartTime = Time.time;
            return;
        }
        _renderer.material.color = Color.white;
        _flashEndTime   = Time.time + 0.15f;
        _punchStartTime = Time.time;
        VFX.HitBurst(transform.position + Vector3.up * 0.5f);
        _knockback = (_player != null)
            ? (transform.position - _player.position).normalized * 8f
            : Vector3.zero;
    }
}
