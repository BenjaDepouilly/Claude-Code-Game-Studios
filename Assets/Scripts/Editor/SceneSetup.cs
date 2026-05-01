using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SceneSetup
{
    [MenuItem("Tools/Setup Scene")]
    public static void Setup()
    {
        var toClean = new HashSet<string>
        {
            "Ground", "Player", "Enemy", "Resource", "Chest", "RareResource",
            "Arma", "Shrine", "GameDirector", "UIManager", "ZoneMarker", "SafeZone", "Rock", "Grass",
            "MiniBoss", "FinalBoss"
        };
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (toClean.Contains(go.name))
                Object.DestroyImmediate(go);

        // Ground — four zone-tinted planes give spatial cues without UI
        (Vector3 gPos, Vector3 gScale, Color gColor)[] groundZones =
        {
            (new Vector3(0f, 0f,  -5f), new Vector3(3f, 1f, 1f),   new Color(0.09f, 0.13f, 0.11f)), // safe:       muted green-grey
            (new Vector3(0f, 0f,   7f), new Vector3(3f, 1f, 1.4f), new Color(0.06f, 0.08f, 0.13f)), // mid:        muted blue-grey
            (new Vector3(0f, 0f,  18f), new Vector3(3f, 1f, 0.8f), new Color(0.14f, 0.07f, 0.06f)), // danger:     red-grey  (z 14–22)
            (new Vector3(0f, 0f,  25f), new Vector3(3f, 1f, 0.6f), new Color(0.20f, 0.04f, 0.04f)), // boss arena: deep red  (z 22–28)
        };
        foreach (var (gPos2, gScale2, gColor2) in groundZones)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Ground";
            g.transform.position   = gPos2;
            g.transform.localScale = gScale2;
            SetMaterial(g.GetComponent<Renderer>(), gColor2, 0.04f);
        }

        // Ground variation — thin overlay patches break up the flat single-colour zones
        (Vector3 pos, Vector3 scale, Color color)[] groundPatches =
        {
            (new Vector3(-3.5f, 0.015f, -7.0f), new Vector3(5f,  0.03f, 4f),   new Color(0.07f, 0.10f, 0.09f)), // safe dark
            (new Vector3( 4.0f, 0.015f, -3.5f), new Vector3(4f,  0.03f, 3.5f), new Color(0.12f, 0.17f, 0.14f)), // safe light
            (new Vector3(-4.0f, 0.015f,  5.0f), new Vector3(6f,  0.03f, 6f),   new Color(0.05f, 0.06f, 0.11f)), // mid dark
            (new Vector3( 3.5f, 0.015f, 11.0f), new Vector3(5f,  0.03f, 5f),   new Color(0.08f, 0.10f, 0.16f)), // mid light
            (new Vector3(-2.0f, 0.015f, 16.0f), new Vector3(5f,  0.03f, 3f),   new Color(0.11f, 0.06f, 0.05f)), // danger dark
            (new Vector3( 3.0f, 0.015f, 18.5f), new Vector3(4f,  0.03f, 3f),   new Color(0.18f, 0.09f, 0.07f)), // danger light
            (new Vector3(-4.0f, 0.015f, 21.5f), new Vector3(6f,  0.03f, 4f),   new Color(0.22f, 0.05f, 0.04f)), // boss arena dark band
            (new Vector3( 3.5f, 0.015f, 24.5f), new Vector3(5f,  0.03f, 3.5f), new Color(0.16f, 0.03f, 0.03f)), // boss arena recessed
            (new Vector3( 0.0f, 0.015f, 22.5f), new Vector3(3f,  0.03f, 2f),   new Color(0.26f, 0.06f, 0.05f)), // arena threshold
            (new Vector3(-1.5f, 0.015f, 25.5f), new Vector3(4f,  0.03f, 3f),   new Color(0.12f, 0.02f, 0.02f)), // deep boss floor
        };
        foreach (var (pPos, pScale, pColor) in groundPatches)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = "Ground";
            p.transform.position   = pPos;
            p.transform.localScale = pScale;
            SetMaterial(p.GetComponent<Renderer>(), pColor, 0.04f);
            Object.DestroyImmediate(p.GetComponent<Collider>());
        }

        // Player
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name  = "Player";
        player.tag   = "Player";
        player.transform.position = new Vector3(-2f, 1f, -2f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        player.AddComponent<CharacterController>();
        player.AddComponent<PlayerMovement>();
        player.AddComponent<MeleeAttack>();
        player.AddComponent<PlayerHealth>();
        SetMaterial(player.GetComponent<Renderer>(), new Color(0.85f, 0.90f, 1.0f), 0.45f);

        // Visual head — sphere above the capsule body; no collider, purely decorative
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "PlayerHead";
        head.transform.SetParent(player.transform);
        head.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        head.transform.localScale    = Vector3.one * 0.45f;
        Object.DestroyImmediate(head.GetComponent<Collider>());
        SetMaterial(head.GetComponent<Renderer>(), Color.white, 0.45f);

        int layer = GetOrCreateLayer("Enemy");
        SerializedObject attackSO = new SerializedObject(player.GetComponent<MeleeAttack>());
        attackSO.FindProperty("_hitLayers").intValue = 1 << layer;
        attackSO.ApplyModifiedProperties();

        // Per-run parameters — re-run Setup Scene to get a new layout
        bool  crystalCostsArma = Random.value > 0.5f;
        int   crystalCost      = Random.Range(4, 7);   // 4, 5, or 6
        int   midEnemyCount    = Random.Range(1, 3);   // 1 or 2
        float crystalX         = Random.Range(3f, 7f);
        float crystalZ         = Random.Range(15f, 17f);
        float shrineX          = Random.Range(-1.5f, 1.5f);
        float mbossX           = Random.Range(-2f, 2f);

        var occupied = new List<Vector2>
        {
            new Vector2(-2f,      -2f),
            new Vector2(crystalX, crystalZ),
            new Vector2(mbossX,   18f),
            new Vector2(shrineX,  20f),
            new Vector2(0f,       24f),
        };

        // ============================================================
        //  SOUTH (z: -9 to 0) — SAFE ZONE / RESPAWN AREA
        //  No enemies enter here. Player respawns here.
        // ============================================================

        // Safe zone interior floor — slightly lighter than the zone plane, fills the walled area
        var safeFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        safeFloor.name = "SafeZone";
        safeFloor.transform.position   = new Vector3(0f, 0.02f, -5f);
        safeFloor.transform.localScale  = new Vector3(15f, 0.04f, 9f);
        SetMaterial(safeFloor.GetComponent<Renderer>(), new Color(0.12f, 0.16f, 0.14f), 0.04f);
        Object.DestroyImmediate(safeFloor.GetComponent<Collider>());

        // Safe zone walls — enclose the area; north wall has a 4-unit gap centered at x=0 as the only exit
        // Walls keep their Box Colliders so the player physically interacts with them.
        var wallColor = new Color(0.13f, 0.15f, 0.22f);
        (Vector3 pos, Vector3 scale)[] walls =
        {
            (new Vector3( 0f, 1f, -10f), new Vector3(16.4f, 2f,  0.4f)), // south
            (new Vector3(-8f, 1f,  -5f), new Vector3( 0.4f, 2f, 10f)),   // west
            (new Vector3( 8f, 1f,  -5f), new Vector3( 0.4f, 2f, 10f)),   // east
            (new Vector3(-5f, 1f,   0f), new Vector3( 6f,   2f,  0.4f)), // north-left  (x: -8 to -2)
            (new Vector3( 5f, 1f,   0f), new Vector3( 6f,   2f,  0.4f)), // north-right (x:  2 to  8)
        };
        foreach (var (wpos, wscale) in walls)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "SafeZone";
            w.transform.position   = wpos;
            w.transform.localScale = wscale;
            SetMaterial(w.GetComponent<Renderer>(), wallColor, 0.06f);
        }

        SpawnInteractable(new Vector3(-5f, 0.3f, -4f), 0, Interactable.InteractionType.ShortHold, 0.7f, new Color(0.22f, 0.40f, 0.14f), "Wood", 3, 0.45f, 0.08f);
        occupied.Add(new Vector2(-5f, -4f));
        SpawnInteractable(new Vector3( 0f, 0.3f, -6f), 0, Interactable.InteractionType.ShortHold, 0.7f, new Color(0.22f, 0.40f, 0.14f), "Wood", 3, 0.45f, 0.08f);
        occupied.Add(new Vector2( 0f, -6f));
        SpawnInteractable(new Vector3( 5f, 0.3f, -3f), 0, Interactable.InteractionType.ShortHold, 0.7f, new Color(0.22f, 0.40f, 0.14f), "Wood", 3, 0.45f, 0.08f);
        occupied.Add(new Vector2( 5f, -3f));

        // ============================================================
        //  EAST CORRIDOR (x > 3, z: 1 to 8) — RESOURCE PATH
        //  Two Arma nodes; safe staging ground before the gauntlet.
        // ============================================================

        float armaZ1 = Random.Range(1.5f, 3.5f);
        float armaZ2 = Random.Range(5f,   8f);
        SpawnInteractable(new Vector3(6f, 0.3f, armaZ1),
            1, Interactable.InteractionType.ShortHold, 0.5f, new Color(0.72f, 0.55f, 0.08f), "Arma", 3, 0.5f, 0.35f);
        occupied.Add(new Vector2(6f, armaZ1));

        SpawnInteractable(new Vector3(6f, 0.3f, armaZ2),
            1, Interactable.InteractionType.ShortHold, 0.3f, new Color(0.72f, 0.55f, 0.08f), "Arma", 3, 0.5f, 0.35f);
        occupied.Add(new Vector2(6f, armaZ2));

        // ============================================================
        //  WEST CORRIDOR (x < -3, z: 5) — ENEMY PATH
        //  Defensive — slow, retreats, lowest threat.
        // ============================================================

        SpawnEnemy(layer, new Vector3(-5f, 1f, 5f), Enemy.EnemyType.Defensive);
        occupied.Add(new Vector2(-5f, 5f));

        // ============================================================
        //  GATE (z: 7.5) — last safe stop before committing north
        // ============================================================

        SpawnMarker(new Vector3(-6f, 1.5f, 7.5f));
        SpawnMarker(new Vector3( 6f, 1.5f, 7.5f));

        SpawnInteractable(new Vector3(0f, 0.4f, 8.5f),
            1, Interactable.InteractionType.Instant, 0f, new Color(0.72f, 0.55f, 0.08f), "Arma", 5, 0.65f, 0.35f);
        occupied.Add(new Vector2(0f, 8.5f));

        // ============================================================
        //  MID ZONE (z: 11-14) — 1-2 Aggressives depending on the run
        // ============================================================

        Vector3[] midSlots =
        {
            new Vector3( 3f, 1f, 11f),
            new Vector3(-4f, 1f, 14f),
            new Vector3( 0f, 1f, 12f),
            new Vector3( 4f, 1f, 13f),
            new Vector3(-2f, 1f, 11f),
        };
        for (int mi = 0; mi < midEnemyCount; mi++)
        {
            SpawnEnemy(layer, midSlots[mi]);
            occupied.Add(new Vector2(midSlots[mi].x, midSlots[mi].z));
        }

        // ============================================================
        //  DEEP ZONE (z 14–20) — Crystal area + Mini-Boss encounter
        // ============================================================

        SpawnEnemy(layer, new Vector3(crystalX - 2f, 1f, crystalZ), Enemy.EnemyType.Elite);
        occupied.Add(new Vector2(crystalX - 2f, crystalZ));

        // Crystal — position and required resource vary per run
        var crystal = SpawnInteractable(new Vector3(crystalX, 1f, crystalZ),
            2, Interactable.InteractionType.LongHold, 3f, new Color(0.15f, 0.82f, 1.0f), "Crystal", 3, 2f, 0.70f);
        crystal.costResource = crystalCostsArma ? "Arma" : "Wood";
        crystal.costAmount   = crystalCost;

        // Mini-Boss — amber, 1.8× scale, guards the path to the boss arena
        SpawnEnemy(layer, new Vector3(mbossX, 1f, 18f), Enemy.EnemyType.MiniBoss);
        // One Aggressive guard flanking the mini-boss
        SpawnEnemy(layer, new Vector3(mbossX + 2.5f, 1f, 17.5f));
        occupied.Add(new Vector2(mbossX + 2.5f, 17.5f));

        // Shrine landmark — visual only, marks the border between deep zone and boss arena
        SpawnShrineVisual(new Vector3(shrineX, 0.5f, 20f));

        // ============================================================
        //  BOSS ARENA (z 22–28) — Elite sentinel + locked Final Boss
        // ============================================================

        // Elite guards the entrance to the boss arena
        SpawnEnemy(layer, new Vector3(shrineX, 1f, 22f), Enemy.EnemyType.Elite);
        occupied.Add(new Vector2(shrineX, 22f));

        // Final Boss — deep violet, 2.5× scale, locked until Mini-Boss is dead
        SpawnEnemy(layer, new Vector3(0f, 1f, 24f), Enemy.EnemyType.Boss);
        // (already in occupied list)

        // GameDirector
        new GameObject("GameDirector").AddComponent<GameDirector>();
        new GameObject("UIManager").AddComponent<UIManager>();

        // Camera — pulled back to frame all three zones
        if (Camera.main != null)
        {
            Camera.main.transform.position    = new Vector3(-14f, 18f, -14f); // player(-2,-2) + offset(-12,17,-12)
            Camera.main.transform.eulerAngles = new Vector3(45f,  45f,  0f);
            Camera.main.allowHDR = true; // HDR lets emissive materials exceed 1.0 brightness
            if (Camera.main.GetComponent<CameraFollow>() == null)
                Camera.main.gameObject.AddComponent<CameraFollow>();
            if (Camera.main.GetComponent<SimplePostProcess>() == null)
                Camera.main.gameObject.AddComponent<SimplePostProcess>();
        }

        // Lighting — strong directional key light for ISO-CORE contrast and readable shadows
        Light dirLight = null;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { dirLight = l; break; }
        if (dirLight == null)
        {
            dirLight = new GameObject("DirectionalLight").AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }
        dirLight.color          = new Color(1.0f, 0.95f, 0.84f); // warm key — stronger tint for ISO-CORE
        dirLight.intensity      = 1.55f;
        dirLight.shadows        = LightShadows.Soft;
        dirLight.shadowStrength = 0.88f; // slightly softer — keeps scene readable
        dirLight.transform.eulerAngles = new Vector3(50f, -30f, 0f); // angled from upper-front-right
        RenderSettings.ambientLight = new Color(0.02f, 0.03f, 0.05f); // near-black cool fill — maximum ISO-CORE contrast

        // Decor scatter — purely visual, no colliders, no gameplay impact
        ScatterDecor(occupied, rocks: 6,  grass: 12,  -7f,   7f,  -9f,   -0.5f); // safe zone
        ScatterDecor(occupied, rocks: 8,  grass: 10, -13f,  13f,   0.5f, 13.5f); // mid zone
        ScatterDecor(occupied, rocks: 5,  grass:  4, -13f,  13f,  14.5f, 22.0f); // danger zone
        ScatterDecor(occupied, rocks: 3,  grass:  0,  -9f,   9f,  22.5f, 27.5f); // boss arena (sparse)

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Scene ready. Crystal costs {crystalCost} {(crystalCostsArma ? "Arma" : "Wood")}. Mid enemies: {midEnemyCount}. Mini-boss at x={mbossX:F1}. Hit Play.");
    }

    // Places within a radius of center, honouring minimum separation from occupied spots.
    private static Vector3 PlaceNear(List<Vector2> occupied, Vector2 center, float radius, float minDist, float y)
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float d     = Random.Range(0f, radius);
            float x     = center.x + Mathf.Cos(angle) * d;
            float z     = center.y + Mathf.Sin(angle) * d;
            var p = new Vector2(x, z);
            bool valid = true;
            foreach (var o in occupied)
                if (Vector2.Distance(p, o) < minDist) { valid = false; break; }
            if (valid) { occupied.Add(p); return new Vector3(x, y, z); }
        }
        occupied.Add(center);
        return new Vector3(center.x, y, center.y);
    }

    private static void SpawnEnemy(int layer, Vector3 pos, Enemy.EnemyType type = Enemy.EnemyType.Aggressive)
    {
        string name = type == Enemy.EnemyType.MiniBoss ? "MiniBoss"
                    : type == Enemy.EnemyType.Boss     ? "FinalBoss"
                    : "Enemy";
        GameObject e = GameObject.CreatePrimitive(PrimitiveType.Cube);
        e.name  = name;
        e.layer = layer;
        e.transform.position = pos;
        Object.DestroyImmediate(e.GetComponent<BoxCollider>());
        e.AddComponent<CharacterController>();
        e.AddComponent<Enemy>().Configure(type);
    }

    // Decorative pillar — no collider, marks zone boundaries visually.
    private static void SpawnMarker(Vector3 pos)
    {
        GameObject m = GameObject.CreatePrimitive(PrimitiveType.Cube);
        m.name = "ZoneMarker";
        m.transform.position   = pos;
        m.transform.localScale = new Vector3(0.4f, 3f, 0.4f);
        SetMaterial(m.GetComponent<Renderer>(), new Color(0.48f, 0.28f, 0.06f), 0.18f);
        Object.DestroyImmediate(m.GetComponent<Collider>());
    }

    private static readonly string[] TypeNames = { "Resource", "Chest", "RareResource", "Shrine" };

    private static Interactable SpawnInteractable(Vector3 pos, int typeIndex, Interactable.InteractionType intType,
        float duration, Color color, string resName, int amount = 3, float scale = 1f, float smoothness = 0.10f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = TypeNames[typeIndex];
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * scale;
        SetMaterial(go.GetComponent<Renderer>(), color, smoothness);
        var interactable = go.AddComponent<Interactable>();
        interactable.interactionType  = intType;
        interactable.interactDuration = duration;
        interactable.resourceName     = resName;
        interactable.amount           = amount;
        SerializedObject so = new SerializedObject(interactable);
        so.FindProperty("_type").enumValueIndex = typeIndex;
        so.ApplyModifiedProperties();
        return interactable;
    }

    // Purely decorative shrine — visual landmark with no Interactable. Marks boss arena entrance.
    private static void SpawnShrineVisual(Vector3 pos)
    {
        GameObject shrine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shrine.name = "Shrine";
        shrine.transform.position   = new Vector3(pos.x, 4.5f, pos.z);
        shrine.transform.localScale = new Vector3(2f, 9f, 2f);
        SetMaterial(shrine.GetComponent<Renderer>(), new Color(0.78f, 0f, 1f), 0.60f);
        Object.DestroyImmediate(shrine.GetComponent<Collider>());

        var sentinelColor = new Color(0.5f, 0f, 0.72f);
        (float dx, float dz)[] offsets = { (-2.5f, -2f), (2.5f, -2f), (-2.5f, 2f), (2.5f, 2f) };
        foreach (var (dx, dz) in offsets)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = "Shrine";
            s.transform.position   = new Vector3(pos.x + dx, 2f, pos.z + dz);
            s.transform.localScale = new Vector3(0.5f, 4f, 0.5f);
            SetMaterial(s.GetComponent<Renderer>(), sentinelColor, 0.40f);
            Object.DestroyImmediate(s.GetComponent<Collider>());
        }
    }

    private static Interactable SpawnShrine(Vector3 pos)
    {
        // Central obelisk — 2×9×2, visible from the safe zone, clearly the map's endpoint
        GameObject shrine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shrine.name = "Shrine";
        shrine.transform.position   = new Vector3(pos.x, 4.5f, pos.z);
        shrine.transform.localScale = new Vector3(2f, 9f, 2f);
        SetMaterial(shrine.GetComponent<Renderer>(), new Color(0.78f, 0f, 1f), 0.60f);
        var shrineI = shrine.AddComponent<Interactable>();
        shrineI.interactionType  = Interactable.InteractionType.LongHold;
        shrineI.interactDuration = 3f;
        shrineI.resourceName     = "Shrine";
        shrineI.canRespawn       = false;
        var shrineSO = new SerializedObject(shrineI);
        shrineSO.FindProperty("_type").enumValueIndex = 3;
        shrineSO.ApplyModifiedProperties();

        // Four sentinel pillars around the base — mark it as a place of significance
        var sentinelColor = new Color(0.5f, 0f, 0.72f);
        (float dx, float dz)[] offsets = { (-2.5f, -2f), (2.5f, -2f), (-2.5f, 2f), (2.5f, 2f) };
        foreach (var (dx, dz) in offsets)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = "Shrine";
            s.transform.position   = new Vector3(pos.x + dx, 2f, pos.z + dz);
            s.transform.localScale = new Vector3(0.5f, 4f, 0.5f);
            SetMaterial(s.GetComponent<Renderer>(), sentinelColor, 0.40f);
            Object.DestroyImmediate(s.GetComponent<Collider>());
        }

        return shrineI;
    }

    private static void ScatterDecor(List<Vector2> gameplay, int rocks, int grass,
        float xMin, float xMax, float zMin, float zMax)
    {
        var placed = new List<Vector2>();

        void TryPlace(bool isGrass)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float x = Random.Range(xMin, xMax);
                float z = Random.Range(zMin, zMax);
                var p = new Vector2(x, z);
                bool bad = false;
                foreach (var g in gameplay) if (Vector2.Distance(p, g) < 1.5f) { bad = true; break; }
                if (bad) continue;
                foreach (var d in placed)   if (Vector2.Distance(p, d) < 0.7f) { bad = true; break; }
                if (bad) continue;
                placed.Add(p);
                if (isGrass)
                {
                    int blades = Random.Range(2, 5);
                    for (int b = 0; b < blades; b++)
                        SpawnGrassBlade(x + Random.Range(-0.25f, 0.25f), z + Random.Range(-0.25f, 0.25f));
                }
                else
                {
                    SpawnRock(x, z);
                }
                return;
            }
        }

        for (int i = 0; i < rocks; i++) TryPlace(false);
        for (int i = 0; i < grass; i++) TryPlace(true);
    }

    private static void SpawnRock(float x, float z)
    {
        var r = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        r.name = "Rock";
        r.transform.position    = new Vector3(x, Random.Range(0.04f, 0.12f), z);
        r.transform.localScale  = new Vector3(
            Random.Range(0.15f, 0.42f),
            Random.Range(0.10f, 0.24f),
            Random.Range(0.15f, 0.42f));
        r.transform.eulerAngles = new Vector3(
            Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));
        float v = Random.Range(0.10f, 0.18f);
        SetMaterial(r.GetComponent<Renderer>(), new Color(v, v * 0.95f, v * 0.88f), 0.04f);
        Object.DestroyImmediate(r.GetComponent<Collider>());
    }

    private static void SpawnGrassBlade(float x, float z)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Grass";
        float h = Random.Range(0.14f, 0.38f);
        g.transform.position    = new Vector3(x, h * 0.5f, z);
        g.transform.localScale  = new Vector3(
            Random.Range(0.04f, 0.08f), h, Random.Range(0.04f, 0.08f));
        g.transform.eulerAngles = new Vector3(
            Random.Range(-15f, 15f), Random.Range(0f, 360f), 0f);
        float bright = Random.Range(0.55f, 0.85f);
        SetMaterial(g.GetComponent<Renderer>(), new Color(bright * 0.10f, bright * 0.24f, bright * 0.08f), 0.04f);
        Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    // Creates a new material instance with the given color and smoothness.
    // Sets both _Smoothness (URP/HDRP Lit) and _Glossiness (Built-in Standard) for pipeline portability.
    private static void SetMaterial(Renderer r, Color c, float smoothness = 0.10f)
    {
        var mat = new Material(r.sharedMaterial) { color = c };
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Glossiness", smoothness);
        r.sharedMaterial = mat;
    }

    private static void SetColor(Renderer r, Color c) => SetMaterial(r, c);

    private static int GetOrCreateLayer(string layerName)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 0; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                return i;

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }

        return 0;
    }
}
