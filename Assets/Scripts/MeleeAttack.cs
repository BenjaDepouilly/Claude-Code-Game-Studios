using UnityEngine;

public class MeleeAttack : MonoBehaviour
{
    [SerializeField] private float _range        = 1.5f;
    [SerializeField] private float _cooldown     = 0.4f;
    [SerializeField] private float _interactRange = 1.2f;
    [SerializeField] private int   _damage       = 1;
    [SerializeField] private LayerMask _hitLayers;

    private float          _nextAttackTime;
    private float          _indicatorEndTime;
    private GameObject     _indicator;
    private Interactable   _pendingInteractable;
    private float          _interactTimer;
    private PlayerMovement _playerMovement;

    private void Awake()
    {
        _playerMovement = GetComponent<PlayerMovement>();
        _indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _indicator.transform.SetParent(transform);
        _indicator.transform.localPosition = Vector3.forward * (_range * 0.5f);
        _indicator.transform.localScale    = Vector3.one * _range;
        Destroy(_indicator.GetComponent<Collider>());
        _indicator.GetComponent<Renderer>().material.color = Color.white;
        _indicator.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetButtonDown("Fire1") && Time.time >= _nextAttackTime)
            Attack();

        if (Input.GetKeyDown(KeyCode.E) && Interactable.TrySpend("Wood", 10))
        {
            CancelInteraction();
            SpawnStructure(transform.position + transform.forward * 1.5f, new Color(0.55f, 0.27f, 0.07f), "WoodStructure");
        }

        if (Input.GetKeyDown(KeyCode.Q) && Interactable.TrySpend("Arma", 5))
        {
            CancelInteraction();
            SpawnStructure(transform.position + transform.forward * 1.5f, Color.cyan, "ArmaStructure");
        }

        HandleInteraction();

        if (_indicator.activeSelf && Time.time >= _indicatorEndTime)
            _indicator.SetActive(false);
    }

    private void HandleInteraction()
    {
        // Locked onto a target: advance or cancel — no retargeting until resolved
        if (_pendingInteractable != null)
        {
            if (!Input.GetKey(KeyCode.R))
            {
                CancelInteraction();
                return;
            }

            _interactTimer += Time.deltaTime;

            // Re-validate: Destroy() is deferred, so the object can become null this frame
            if (_pendingInteractable == null)
            {
                _interactTimer = 0f;
                return;
            }

            _pendingInteractable.SetProgress(_interactTimer / _pendingInteractable.interactDuration);
            if (_interactTimer >= _pendingInteractable.interactDuration)
            {
                var completed    = _pendingInteractable;
                _pendingInteractable = null;
                _interactTimer       = 0f;
                completed.SetProgress(0f);
                completed.Interact();
            }
            return;
        }

        // No active interaction — pick a target only on a fresh key press
        if (!Input.GetKeyDown(KeyCode.R)) return;

        var target = FindInteractable();
        if (target == null) return;

        if (!target.CanInteract())
        {
            Debug.Log(target.GetBlockedMessage());
            return;
        }

        if (target.interactionType == Interactable.InteractionType.Instant)
        {
            target.Interact();
        }
        else
        {
            _pendingInteractable = target;
            _interactTimer = 0f;
            Debug.Log($"Gathering {target.resourceName}...");
        }
    }

    public void CancelInteraction()
    {
        var target           = _pendingInteractable;
        _pendingInteractable = null;
        _interactTimer       = 0f;
        if (target == null) return;
        target.SetProgress(0f);
        Debug.Log($"Gathering {target.resourceName} cancelled");
    }

    private Interactable FindInteractable()
    {
        Interactable closest = null;
        float closestDist = float.MaxValue;

        foreach (var hit in Physics.OverlapSphere(transform.position, _interactRange))
        {
            if (hit.gameObject == gameObject) continue;
            if (!hit.TryGetComponent<Interactable>(out var i)) continue;
            if (i.interactionType == Interactable.InteractionType.AutoPickup) continue;

            float dist = Vector3.Distance(transform.position, hit.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = i;
            }
        }
        return closest;
    }

    public bool IsInteracting => _pendingInteractable != null;

    private void Attack()
    {
        if (_pendingInteractable != null) return;
        _nextAttackTime = Time.time + _cooldown;
        _indicator.SetActive(true);
        _indicatorEndTime = Time.time + 0.08f;

        Vector3 center = transform.position + transform.forward * (_range * 0.5f);
        float   radius = _range * 0.5f;

        bool hitEnemy = false;
        foreach (var hit in Physics.OverlapSphere(center, radius, _hitLayers))
        {
            if (hit.TryGetComponent<Enemy>(out var enemy))
            {
                enemy.TakeDamage(_damage);
                hitEnemy = true;
            }
        }

        if (hitEnemy) _playerMovement.OnHitLanded();
        Debug.Log(hitEnemy ? "Hit!" : "Miss");
    }

    private void SpawnStructure(Vector3 pos, Color color, string label)
    {
        pos.y = 0.5f;
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = label;
        obj.transform.position = pos;
        obj.GetComponent<Renderer>().material.color = color;

        Vector3 spawnDir = (pos - transform.position).normalized;
        Vector3 enemyPos = new Vector3(pos.x + spawnDir.x * 3f, 1f, pos.z + spawnDir.z * 3f);
        int layer = LayerMask.NameToLayer("Enemy");
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name  = "Enemy";
        enemy.layer = layer >= 0 ? layer : 0;
        enemy.transform.position = enemyPos;
        var cap = enemy.GetComponent<CapsuleCollider>();
        cap.enabled = false;
        Destroy(cap);
        enemy.AddComponent<CharacterController>();
        enemy.AddComponent<Enemy>();
        // Enemy.Awake() already sets _baseColor — no override needed

        Debug.Log($"Built {label} — enemy attracted!");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, _interactRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + transform.forward * (_range * 0.5f), _range * 0.5f);
    }
}
