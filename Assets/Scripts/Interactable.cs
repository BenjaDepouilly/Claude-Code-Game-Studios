using System.Collections.Generic;
using UnityEngine;

public class Interactable : MonoBehaviour
{
    public enum InteractableType  { Resource, Chest, RareResource, Shrine }
    public enum InteractionType   { AutoPickup, Instant, ShortHold, LongHold }

    [SerializeField] private InteractableType _type          = InteractableType.Resource;
    [SerializeField] private float            _respawnDelay  = 3f;
    [SerializeField] private float            _autoPickupRange = 1.2f;
    public bool            canRespawn       = true;
    public InteractionType interactionType  = InteractionType.Instant;
    public float           interactDuration = 1f;
    public string          resourceName     = "Resource";
    public int             amount           = 3;
    public string          costResource     = "";
    public int             costAmount       = 0;

    public static event System.Action OnShrineActivated;
    public static event System.Action OnCrystalCollected;

    private static readonly Dictionary<string, int> _inventory = new Dictionary<string, int>();
    private static bool _objectiveAnnounced     = false;
    private static bool _crystalMilestoneLogged = false;
    private static bool _objectiveComplete      = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetStaticState()
    {
        _inventory.Clear();
        _objectiveAnnounced     = false;
        _crystalMilestoneLogged = false;
        _objectiveComplete      = false;
    }

    public static bool TrySpend(string resName, int amount)
    {
        _inventory.TryGetValue(resName, out int current);
        if (current < amount) { Debug.Log($"Not enough {resName} ({current}/{amount})"); return false; }
        _inventory[resName] = current - amount;
        Debug.Log($"Used {amount} {resName}. {resName}: {_inventory[resName]}");
        return true;
    }

    public static int GetCount(string name) { _inventory.TryGetValue(name, out int n); return n; }

    public static void ApplyDeathPenalty(Vector3 deathPos)
    {
        var keys = new List<string>(_inventory.Keys);
        foreach (var key in keys)
        {
            int count = _inventory[key];
            if (count <= 0) continue;
            _inventory[key] = 0;

            float   angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 pos   = new Vector3(deathPos.x + Mathf.Cos(angle) * 0.5f, 0.5f,
                                        deathPos.z + Mathf.Sin(angle) * 0.5f);
            GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drop.name = "Resource";
            drop.transform.position   = pos;
            drop.transform.localScale = Vector3.one * 0.45f;
            var dropMat = drop.GetComponent<Renderer>().material;
            dropMat.color = new Color(0.30f, 0.65f, 0.88f);
            dropMat.SetFloat("_Smoothness", 0.50f);
            dropMat.SetFloat("_Glossiness", 0.50f);
            var i = drop.AddComponent<Interactable>();
            i.SetType(InteractableType.Chest);
            i.interactionType = InteractionType.Instant;
            i.resourceName    = key;
            i.amount          = count;
            i.canRespawn      = false;
        }
        Debug.LogWarning("Died — all resources dropped here. Recover them or lose them.");
    }

    public void SetType(InteractableType t) => _type = t;

    public virtual bool CanInteract()
    {
        if (_type == InteractableType.Shrine)
            return GetCount("Crystal") >= 1 &&
                   (costAmount <= 0 || GetCount(costResource) >= costAmount);
        if (costAmount > 0) return GetCount(costResource) >= costAmount;
        return true;
    }

    public string GetBlockedMessage()
    {
        if (_type == InteractableType.Shrine)
        {
            if (GetCount("Crystal") < 1) return "The Shrine requires a Crystal.";
            return $"The Shrine also requires {costAmount} {costResource} ({GetCount(costResource)}/{costAmount}).";
        }
        if (costAmount > 0) return $"Requires {costAmount} {costResource} ({GetCount(costResource)}/{costAmount}).";
        return $"Cannot interact with {resourceName}.";
    }

    private static void CheckCrystalMilestone()
    {
        if (_crystalMilestoneLogged) return;
        if (GetCount("Crystal") < 1) return;
        _crystalMilestoneLogged = true;
        Debug.Log("Crystal obtained! Defeat the Mini-boss first, then challenge the Final Boss beyond the shrine.");
        OnCrystalCollected?.Invoke();
    }

    private Renderer  _renderer;
    private Collider  _collider;
    private Transform _player;
    private Camera    _cam;
    private float     _respawnTime = -1f;

    private Vector3    _basePosition;
    private Vector3    _baseScale;
    private Color      _baseColor;
    private GameObject _barBg;
    private GameObject _barFill;
    private Vector3    _barRight;
    private Vector3    _barCenter;
    private Vector3    _barFillBase;
    private bool       _interactionActive;
    private bool       _consumed; // set the moment Destroy() is called — blocks same-frame re-entry
    private float      _collectStartTime = -1f;

    private void Awake()
    {
        _renderer     = GetComponent<Renderer>();
        _collider     = GetComponent<Collider>();
        _basePosition = transform.position;
        _baseScale    = transform.localScale;
        _baseColor    = _renderer.material.color;

        var go = GameObject.FindWithTag("Player");
        if (go != null) _player = go.transform;
        _cam = Camera.main;
    }

    private void Start()
    {
        if (_objectiveAnnounced) return;
        _objectiveAnnounced = true;
        Debug.Log("OBJECTIVE: Gather resources. Defeat the Mini-boss. Then challenge the Final Boss.");
    }

    private void Update()
    {
        if (_collectStartTime > 0f)
        {
            float t = (Time.time - _collectStartTime) / 0.15f;
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.localScale = _baseScale * (1f - t);
            return;
        }

        if (_consumed) return;

        if (_respawnTime > 0 && Time.time >= _respawnTime)
        {
            _renderer.enabled = true;
            if (_collider != null) _collider.enabled = true;
            _renderer.material.color = _baseColor;
            _respawnTime = -1f;
        }

        if (!_renderer.enabled) return;

        Animate();

        if (interactionType == InteractionType.AutoPickup && _player != null)
        {
            float dx = _basePosition.x - _player.position.x;
            float dz = _basePosition.z - _player.position.z;
            if (dx * dx + dz * dz <= _autoPickupRange * _autoPickupRange)
                Interact();
        }
    }

    public void SetProgress(float t)
    {
        _interactionActive = t > 0f;
        _renderer.material.color = Color.Lerp(_baseColor, Color.white, t * 0.6f);

        if (t <= 0f)
        {
            if (_barBg != null) { _barBg.SetActive(false); _barFill.SetActive(false); }
            return;
        }

        if (_barBg == null) BuildProgressBar();

        _barBg.SetActive(true);
        _barFill.SetActive(true);

        float fillW = Mathf.Max(t * 0.7f, 0.001f);
        _barFill.transform.localScale = new Vector3(fillW, 0.1f, 0.04f);
        // left edge stays fixed at _barFillBase; center shifts right as fill grows
        _barFill.transform.position   = _barFillBase + _barRight * (fillW * 0.5f);
    }

    private void BuildProgressBar()
    {
        if (_cam == null) _cam = Camera.main;
        _barCenter   = _basePosition + Vector3.up * 1.2f;
        _barRight    = _cam.transform.right;
        // _barFillBase: left anchor of fill, pushed 0.02 toward camera to prevent z-fighting
        _barFillBase = _barCenter - _barRight * 0.35f - _cam.transform.forward * 0.02f;
        Quaternion rot = Quaternion.LookRotation(-_cam.transform.forward, _cam.transform.up);

        _barBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _barBg.name = "ProgressBarBg";
        Destroy(_barBg.GetComponent<Collider>());
        _barBg.transform.position   = _barCenter;
        _barBg.transform.rotation   = rot;
        _barBg.transform.localScale = new Vector3(0.7f, 0.1f, 0.04f);
        _barBg.GetComponent<Renderer>().material.color = new Color(0.04f, 0.04f, 0.06f);

        _barFill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _barFill.name = "ProgressBarFill";
        Destroy(_barFill.GetComponent<Collider>());
        _barFill.transform.rotation   = rot;
        _barFill.transform.localScale = new Vector3(0.001f, 0.1f, 0.04f);
        _barFill.transform.position   = _barFillBase;
        _barFill.GetComponent<Renderer>().material.color = Color.white;
    }

    private void OnDestroy()
    {
        if (_barBg   != null) Destroy(_barBg);
        if (_barFill != null) Destroy(_barFill);
    }

    private void Animate()
    {
        float t = Time.time;
        bool inRange = interactionType != InteractionType.AutoPickup
                       && _player != null
                       && Vector3.Distance(transform.position, _player.position) <= 1.2f;

        switch (interactionType)
        {
            case InteractionType.AutoPickup:
                transform.position   = _basePosition + Vector3.up * Mathf.Sin(t * 1.5f) * 0.08f;
                transform.localScale = _baseScale;
                break;

            case InteractionType.Instant:
                transform.position   = _basePosition;
                transform.localScale = _baseScale;
                transform.Rotate(0f, (inRange ? 120f : 45f) * Time.deltaTime, 0f, Space.World);
                break;

            case InteractionType.ShortHold:
                transform.position   = _basePosition;
                transform.localScale = _interactionActive
                    ? _baseScale
                    : _baseScale * (1f + Mathf.Sin(t * 2f) * (inRange ? 0.14f : 0.05f));
                break;

            case InteractionType.LongHold:
                transform.position = _basePosition;
                if (_interactionActive)
                {
                    transform.localScale = _baseScale;
                }
                else
                {
                    float pulse = Mathf.Sin(t * 1.4f);
                    transform.localScale = _baseScale * (1f + pulse * (inRange ? 0.18f : 0.12f));
                    float bright = 1f + pulse * 0.28f;
                    _renderer.material.color = new Color(
                        Mathf.Clamp01(_baseColor.r * bright),
                        Mathf.Clamp01(_baseColor.g * bright),
                        Mathf.Clamp01(_baseColor.b * bright));
                }
                break;
        }
    }

    public virtual void Interact()
    {
        transform.localScale = _baseScale;
        transform.position   = _basePosition;

        switch (_type)
        {
            case InteractableType.Resource:
            case InteractableType.RareResource:
                if (costAmount > 0) TrySpend(costResource, costAmount);
                _inventory.TryGetValue(resourceName, out int prev);
                _inventory[resourceName] = prev + 1;
                Debug.Log($"Collected {resourceName}. {resourceName}: {_inventory[resourceName]}");
                CheckCrystalMilestone();
                VFX.CollectBurst(transform.position, _baseColor);
                if (canRespawn)
                {
                    _renderer.enabled = false;
                    if (_collider != null) _collider.enabled = false;
                    _respawnTime = Time.time + _respawnDelay;
                }
                else
                {
                    _consumed = true;
                    if (_collider != null) _collider.enabled = false;
                    _collectStartTime = Time.time;
                }
                break;

            case InteractableType.Chest:
                _inventory.TryGetValue(resourceName, out int chestPrev);
                _inventory[resourceName] = chestPrev + amount;
                Debug.Log($"Chest opened! +{amount} {resourceName}. {resourceName}: {_inventory[resourceName]}");
                VFX.CollectBurst(transform.position, _baseColor);
                if (canRespawn)
                {
                    _renderer.enabled = false;
                    if (_collider != null) _collider.enabled = false;
                    _respawnTime = Time.time + _respawnDelay;
                }
                else
                {
                    _consumed = true;
                    if (_collider != null) _collider.enabled = false;
                    _collectStartTime = Time.time;
                }
                break;

            case InteractableType.Shrine:
                if (costAmount > 0) TrySpend(costResource, costAmount);
                TrySpend("Crystal", 1);
                _objectiveComplete = true;
                _consumed = true;
                if (_collider != null) _collider.enabled = false;
                OnShrineActivated?.Invoke();
                Debug.Log("=== OBJECTIVE COMPLETE: The Crystal is restored! The world shifts... ===");
                Destroy(gameObject);
                break;
        }
    }
}
