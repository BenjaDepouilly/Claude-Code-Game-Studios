using UnityEngine;

public class GameDirector : MonoBehaviour
{
    private bool      _woodObjectiveDone    = false;
    private bool      _bonusCrystalSpawned = false;
    private Transform _player;
    private float     _nextSurgeTime;
    private float     _dangerZoneTime = 0f;

    private void Start()
    {
        var go = GameObject.FindWithTag("Player");
        if (go != null) _player = go.transform;

        _nextSurgeTime = Time.time + Random.Range(50f, 65f);
    }

    private void OnEnable()
    {
        Enemy.OnMiniBossDied            += HandleMiniBossDefeated;
        Enemy.OnFinalBossDied           += HandleVictory;
        Interactable.OnCrystalCollected += SpawnCrystalPressure;
    }

    private void OnDisable()
    {
        Enemy.OnMiniBossDied            -= HandleMiniBossDefeated;
        Enemy.OnFinalBossDied           -= HandleVictory;
        Interactable.OnCrystalCollected -= SpawnCrystalPressure;
    }

    private void Update()
    {
        if (_player != null)
            _dangerZoneTime = _player.position.z >= 0f ? _dangerZoneTime + Time.deltaTime : 0f;

        if (!_woodObjectiveDone && Interactable.GetCount("Wood") >= 10)
        {
            _woodObjectiveDone = true;
            Debug.Log("Objective complete: 10 Wood collected.");
            SpawnWoodReward();
        }

        if (!_bonusCrystalSpawned && Interactable.GetCount("Arma") >= 5)
        {
            _bonusCrystalSpawned = true;
            SpawnBonusCrystal();
        }

        if (Time.time >= _nextSurgeTime)
        {
            float urgency  = Mathf.Clamp01(_dangerZoneTime / 180f);
            _nextSurgeTime = Time.time + Random.Range(Mathf.Lerp(50f, 10f, urgency),
                                                       Mathf.Lerp(70f, 15f, urgency));
            int count = 2 + Mathf.Min(2, Mathf.FloorToInt(_dangerZoneTime / 60f));
            TriggerPressureSurge(count);
        }
    }

    private void TriggerPressureSurge(int count)
    {
        if (_player == null) return;
        if (_player.position.z < 0f) return; // player is in safe zone

        int layer = LayerMask.NameToLayer("Enemy");
        if (layer < 0) layer = 0;

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist  = Random.Range(4f, 6f);
            Vector3 pos = new Vector3(
                _player.position.x + Mathf.Cos(angle) * dist,
                1f,
                Mathf.Max(1f, _player.position.z + Mathf.Sin(angle) * dist)); // never inside safe zone

            GameObject e = GameObject.CreatePrimitive(PrimitiveType.Cube);
            e.name  = "Enemy";
            e.layer = layer;
            e.transform.position = pos;
            var surge_box = e.GetComponent<BoxCollider>();
            surge_box.enabled = false;
            Destroy(surge_box);
            e.AddComponent<CharacterController>();
            e.AddComponent<Enemy>();
        }

        Debug.Log($"Pressure surge ×{count} ({_dangerZoneTime:F0}s in zone).");
    }

    private void SpawnCrystalPressure()
    {
        if (_player == null) return;
        int layer = LayerMask.NameToLayer("Enemy");
        if (layer < 0) layer = 0;
        for (int i = 0; i < 2; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist  = Random.Range(4f, 7f);
            Vector3 pos = new Vector3(
                _player.position.x + Mathf.Cos(angle) * dist,
                1f,
                Mathf.Max(1f, _player.position.z + Mathf.Sin(angle) * dist));
            GameObject e = GameObject.CreatePrimitive(PrimitiveType.Cube);
            e.name  = "Enemy";
            e.layer = layer;
            e.transform.position = pos;
            var crystal_box = e.GetComponent<BoxCollider>();
            crystal_box.enabled = false;
            Destroy(crystal_box);
            e.AddComponent<CharacterController>();
            e.AddComponent<Enemy>().Configure(Enemy.EnemyType.Aggressive);
        }
        Debug.Log("Crystal claimed — enemies close in.");
    }

    private void SpawnWoodReward()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Chest";
        go.transform.position   = new Vector3(0f, 0.5f, -3f);
        go.transform.localScale = Vector3.one * 1.2f;
        go.GetComponent<Renderer>().material.color = new Color(0.72f, 0.55f, 0.08f);
        var i = go.AddComponent<Interactable>();
        i.SetType(Interactable.InteractableType.Chest);  // ensures amount field is used
        i.interactionType  = Interactable.InteractionType.Instant;
        i.interactDuration = 0f;
        i.resourceName     = "Arma";
        i.amount           = 8;
        i.canRespawn       = false;
    }

    private void SpawnBonusCrystal()
    {
        float x = Random.Range(4f, 8f);
        float z = Random.Range(0f, 4f);
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "RareResource";
        go.transform.position = new Vector3(x, 0.5f, z);
        go.transform.localScale = Vector3.one * 0.7f;
        go.GetComponent<Renderer>().material.color = new Color(0.10f, 0.72f, 0.95f);
        var i = go.AddComponent<Interactable>();
        i.interactionType  = Interactable.InteractionType.ShortHold;
        i.interactDuration = 1.5f;
        i.resourceName     = "Crystal";
        i.canRespawn       = false;
        Debug.Log("=== PROGRESSION: A Crystal Fragment has appeared to the east! ===");
    }

    private void HandleMiniBossDefeated()
    {
        Debug.Log("=== MINI-BOSS DEFEATED — The Final Boss stirs. ===");
        TriggerPressureSurge(3);
    }

    private void HandleVictory()
    {
        Debug.Log("=== VICTORY: The Final Boss has fallen. ===");
        Time.timeScale = 0f;
    }
}
