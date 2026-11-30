using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FirefighterSceneSetup
{
    private const string ScenePath = "Assets/Scenes/FirefighterGame.unity";
    private const string MaterialsFolder = "Assets/Materials";
    private const string SoftParticleTexPath = "Assets/Materials/SoftParticle.png";
    private const string WhiteSpritePath = "Assets/Materials/WhiteSquare.png";
    private const string SimpleCrosshairPath = "Assets/Materials/SimpleCrosshair.png";

    [MenuItem("WorkshopPiranti/Setup Firefighter Game Scene", false, 1)]
    public static void SetupFirefighterGameScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets", "Scenes");

        Texture2D softParticleTex = EnsureSoftParticleTexture();
        Sprite whiteSprite = EnsureWhiteSprite();
        Sprite crosshairSprite = EnsureSimpleCrosshairSprite();

        // Material Hutan Kebakaran (URP Lit)
        Material forestGroundMat = CreateLitMaterial("ForestGroundMat", new Color(0.14f, 0.21f, 0.11f), 0.08f, 0.0f);
        Material dirtPathMat = CreateLitMaterial("DirtPathMat", new Color(0.28f, 0.21f, 0.14f), 0.06f, 0.0f);
        Material barkMat = CreateLitMaterial("TreeBarkMat", new Color(0.26f, 0.16f, 0.09f), 0.08f, 0.0f);
        Material pineDarkMat = CreateLitMaterial("PineLeafDarkMat", new Color(0.08f, 0.25f, 0.11f), 0.12f, 0.0f);
        Material pineMidMat = CreateLitMaterial("PineLeafMidMat", new Color(0.13f, 0.31f, 0.13f), 0.12f, 0.0f);
        Material burningLeafMat = CreateLitMaterial("BurningLeafMat", new Color(0.38f, 0.19f, 0.08f), 0.10f, 0.0f);
        Material extinguishedLeafMat = CreateLitMaterial("ExtinguishedLeafMat", new Color(0.16f, 0.20f, 0.15f), 0.22f, 0.0f);
        Material rockMat = CreateLitMaterial("ForestRockMat", new Color(0.32f, 0.31f, 0.29f), 0.10f, 0.0f);
        Material charMat = CreateLitMaterial("CharMat", new Color(0.10f, 0.09f, 0.09f), 0.05f, 0.0f);
        Material hoseMat = CreateLitMaterial("HoseMat", new Color(0.14f, 0.16f, 0.19f), 0.35f, 0.1f);
        Material nozzleRedMat = CreateLitMaterial("NozzleRedMat", new Color(0.80f, 0.14f, 0.12f), 0.50f, 0.3f);
        Material nozzleMetalMat = CreateLitMaterial("NozzleMetalMat", new Color(0.76f, 0.80f, 0.84f), 0.75f, 0.85f);
        Material nozzleHoleMat = CreateLitMaterial("NozzleHoleMat", new Color(0.03f, 0.04f, 0.06f), 0.10f, 0.0f);

        // Material Partikel & Aliran Air (URP Particles/Unlit)
        Material flameParticleMat = CreateParticleMaterial("FlameParticleMat", softParticleTex, true);
        Material emberParticleMat = CreateParticleMaterial("EmberParticleMat", softParticleTex, true);
        Material waterParticleMat = CreateParticleMaterial("WaterParticleMat", softParticleTex, false);
        Material waterStreamLineMat = CreateStreamLineMaterial("WaterStreamLineMat");
        Material steamParticleMat = CreateParticleMaterial("SteamParticleMat", softParticleTex, false);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Atmosfer Hutan Kebakaran
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.26f, 0.19f, 0.16f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.18f, 0.11f, 0.08f);
        RenderSettings.fogStartDistance = 10f;
        RenderSettings.fogEndDistance = 32f;

        GameObject lightGo = new GameObject("Directional Light");
        Light dirLight = lightGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(1.0f, 0.78f, 0.56f);
        dirLight.intensity = 0.78f;
        dirLight.shadows = LightShadows.Soft;
        lightGo.AddComponent<UniversalAdditionalLightData>();
        lightGo.transform.rotation = Quaternion.Euler(36f, -32f, 0f);

        // Audio SFX Kebakaran, Semprotan Air, dan Desis Uap
        AudioClip fireLoopClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_fire_loop.ogg");
        AudioClip waterSprayClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_water_spray_loop.ogg");
        AudioClip steamSizzleClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_steam_sizzle_loop.ogg");

        // Lingkungan Hutan + 8 Pohon Utama yang Benar-Benar Bisa Terbakar
        List<FireTarget> burningTrees = BuildBurningForestEnvironment(
            forestGroundMat,
            dirtPathMat,
            barkMat,
            pineDarkMat,
            pineMidMat,
            burningLeafMat,
            extinguishedLeafMat,
            rockMat,
            charMat,
            flameParticleMat,
            emberParticleMat,
            steamParticleMat,
            fireLoopClip
        );

        // First-Person Player (gerak kiri-kanan saja + partikel air terkunci tepat di NozzleTip)
        BuildPlayerRig(
            hoseMat,
            nozzleRedMat,
            nozzleMetalMat,
            nozzleHoleMat,
            waterParticleMat,
            waterStreamLineMat,
            waterSprayClip,
            steamSizzleClip,
            out SensorInputReader sensorInput,
            out FirstPersonSensorController playerController,
            out WaterSprayer waterSprayer
        );

        // Game Manager (3 ronde, tiap ronde 3 pohon berbeda, lalu selesai!)
        GameObject managerGo = new GameObject("GameManager");
        FireGameManager gameManager = managerGo.AddComponent<FireGameManager>();
        AudioSource sfxSource = managerGo.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        gameManager.fireTargets = burningTrees;
        gameManager.totalWaves = 3;
        gameManager.firesPerWave = 3;
        gameManager.nextWaveDelay = 1.6f;
        gameManager.playerController = playerController;
        gameManager.waterSprayer = waterSprayer;
        gameManager.sfxSource = sfxSource;
        gameManager.extinguishFireClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_parry.wav");
        gameManager.victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_critical.wav");

        // HUD sederhana tanpa kotak-kotak berat
        BuildHUD(gameManager, sensorInput, waterSprayer, whiteSprite, crosshairSprite);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[FirefighterSceneSetup] Scene berhasil diperbarui di " + ScenePath);
    }

    [MenuItem("WorkshopPiranti/Open Firefighter Game Scene", false, 2)]
    public static void OpenFirefighterGameScene()
    {
        if (!File.Exists(ScenePath))
        {
            SetupFirefighterGameScene();
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }

    private static List<FireTarget> BuildBurningForestEnvironment(
        Material groundMat,
        Material dirtPathMat,
        Material barkMat,
        Material pineDarkMat,
        Material pineMidMat,
        Material burningLeafMat,
        Material extinguishedLeafMat,
        Material rockMat,
        Material charMat,
        Material flameMat,
        Material emberMat,
        Material steamMat,
        AudioClip fireLoopClip)
    {
        GameObject envRoot = new GameObject("ForestEnvironment");

        CreatePrimitive("ForestGround", PrimitiveType.Cube, envRoot.transform,
            new Vector3(0f, -0.25f, 8f), Vector3.zero, new Vector3(48f, 0.5f, 44f), groundMat).isStatic = true;

        CreatePrimitive("PatrolDirtPath", PrimitiveType.Cube, envRoot.transform,
            new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(13.8f, 0.03f, 2.2f), dirtPathMat, false).isStatic = true;

        GameObject burningTreesRoot = new GameObject("BurnableForestTrees");
        burningTreesRoot.transform.SetParent(envRoot.transform, false);

        Vector3[] burnableTreePositions =
        {
            new Vector3(-5.1f, 0f, 5.4f),
            new Vector3(-3.6f, 0f, 6.5f),
            new Vector3(-2.1f, 0f, 5.1f),
            new Vector3(-0.7f, 0f, 6.3f),
            new Vector3(0.8f, 0f, 5.2f),
            new Vector3(2.3f, 0f, 6.6f),
            new Vector3(3.7f, 0f, 5.3f),
            new Vector3(5.1f, 0f, 6.2f)
        };

        List<FireTarget> burningTrees = new List<FireTarget>(burnableTreePositions.Length);
        for (int i = 0; i < burnableTreePositions.Length; i++)
        {
            float scale = 0.90f + ((i * 23) % 5) * 0.05f;
            Material healthyMat = (i % 2 == 0) ? pineDarkMat : pineMidMat;

            FireTarget treeTarget = BuildBurnableTree(
                "BurningTree_" + (i + 1),
                burningTreesRoot.transform,
                burnableTreePositions[i],
                scale,
                barkMat,
                healthyMat,
                burningLeafMat,
                extinguishedLeafMat,
                charMat,
                flameMat,
                emberMat,
                steamMat,
                fireLoopClip
            );
            burningTrees.Add(treeTarget);
        }

        GameObject bgTreesRoot = new GameObject("BackgroundTrees");
        bgTreesRoot.transform.SetParent(envRoot.transform, false);

        Vector3[] bgTreePositions =
        {
            new Vector3(-8.2f, 0f, 8.8f),
            new Vector3(-5.6f, 0f, 10.2f),
            new Vector3(-2.8f, 0f, 10.8f),
            new Vector3(0.2f, 0f, 10.4f),
            new Vector3(3.0f, 0f, 10.9f),
            new Vector3(5.8f, 0f, 10.0f),
            new Vector3(8.4f, 0f, 8.9f),

            new Vector3(-10.5f, 0f, 13.4f),
            new Vector3(-7.0f, 0f, 14.0f),
            new Vector3(-3.5f, 0f, 14.6f),
            new Vector3(-0.2f, 0f, 13.8f),
            new Vector3(3.2f, 0f, 14.5f),
            new Vector3(6.8f, 0f, 13.9f),
            new Vector3(10.4f, 0f, 13.2f),

            new Vector3(-8.8f, 0f, 5.4f),
            new Vector3(-8.0f, 0f, 2.2f),
            new Vector3(-9.4f, 0f, -0.8f),
            new Vector3(8.8f, 0f, 5.6f),
            new Vector3(8.1f, 0f, 2.4f),
            new Vector3(9.4f, 0f, -0.6f)
        };

        for (int i = 0; i < bgTreePositions.Length; i++)
        {
            float scale = 0.95f + ((i * 37) % 8) * 0.06f;
            Material leafMat = (i % 2 == 0) ? pineDarkMat : pineMidMat;
            CreateDecorPineTree("ForestTree_" + (i + 1), bgTreesRoot.transform, bgTreePositions[i], scale, barkMat, leafMat);
        }

        GameObject propsRoot = new GameObject("ForestProps");
        propsRoot.transform.SetParent(envRoot.transform, false);

        CreateRock("Rock_L1", propsRoot.transform, new Vector3(-6.9f, 0.35f, 4.2f), new Vector3(1.2f, 0.7f, 1.0f), rockMat);
        CreateRock("Rock_L2", propsRoot.transform, new Vector3(-6.5f, 0.28f, 7.8f), new Vector3(1.0f, 0.6f, 0.9f), rockMat);
        CreateRock("Rock_R1", propsRoot.transform, new Vector3(7.0f, 0.40f, 4.5f), new Vector3(1.3f, 0.8f, 1.1f), rockMat);
        CreateRock("Rock_R2", propsRoot.transform, new Vector3(6.6f, 0.28f, 8.1f), new Vector3(1.0f, 0.6f, 0.9f), rockMat);

        CreatePrimitive("Stump_Left", PrimitiveType.Cylinder, propsRoot.transform,
            new Vector3(-6.8f, 0.35f, 1.8f), Vector3.zero, new Vector3(0.65f, 0.35f, 0.65f), barkMat).isStatic = true;
        CreatePrimitive("Stump_Right", PrimitiveType.Cylinder, propsRoot.transform,
            new Vector3(6.9f, 0.30f, 1.6f), Vector3.zero, new Vector3(0.58f, 0.30f, 0.58f), barkMat).isStatic = true;

        CreateAmbientForestEmbers(envRoot.transform, emberMat);

        return burningTrees;
    }

    private static FireTarget BuildBurnableTree(
        string name,
        Transform parent,
        Vector3 position,
        float scale,
        Material barkMat,
        Material healthyLeafMat,
        Material burningLeafMat,
        Material extinguishedLeafMat,
        Material charMat,
        Material flameMat,
        Material emberMat,
        Material steamMat,
        AudioClip fireLoopClip)
    {
        GameObject treeRoot = new GameObject(name);
        treeRoot.transform.SetParent(parent, false);
        treeRoot.transform.position = position;

        BoxCollider fireHitbox = treeRoot.AddComponent<BoxCollider>();
        fireHitbox.isTrigger = true;
        fireHitbox.center = new Vector3(0f, 1.75f, 0f);
        fireHitbox.size = new Vector3(1.85f, 3.3f, 1.85f);

        GameObject visualRoot = new GameObject("TreeVisual");
        visualRoot.transform.SetParent(treeRoot.transform, false);
        visualRoot.transform.localScale = Vector3.one * scale;

        CreatePrimitive("BaseSoil", PrimitiveType.Cylinder, visualRoot.transform,
            new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(1.65f, 0.03f, 1.65f), charMat, false);

        CreatePrimitive("Trunk", PrimitiveType.Cylinder, visualRoot.transform,
            new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(0.46f, 1.35f, 0.46f), barkMat, true);

        GameObject f1 = CreatePrimitive("Foliage_Bottom", PrimitiveType.Sphere, visualRoot.transform,
            new Vector3(0f, 2.55f, 0f), Vector3.zero, new Vector3(2.25f, 1.55f, 2.25f), healthyLeafMat, false);
        GameObject f2 = CreatePrimitive("Foliage_Mid", PrimitiveType.Sphere, visualRoot.transform,
            new Vector3(0f, 3.60f, 0f), Vector3.zero, new Vector3(1.75f, 1.38f, 1.75f), healthyLeafMat, false);
        GameObject f3 = CreatePrimitive("Foliage_Top", PrimitiveType.Sphere, visualRoot.transform,
            new Vector3(0f, 4.50f, 0f), Vector3.zero, new Vector3(1.10f, 1.25f, 1.10f), healthyLeafMat, false);

        Renderer[] foliageRenderers =
        {
            f1.GetComponent<Renderer>(),
            f2.GetComponent<Renderer>(),
            f3.GetComponent<Renderer>()
        };

        ParticleSystem flamePs = CreateTreeFlameParticles(treeRoot.transform, flameMat);
        ParticleSystem emberPs = CreateEmberParticles(treeRoot.transform, emberMat);
        ParticleSystem steamPs = CreateSteamParticles(treeRoot.transform, steamMat);

        GameObject lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(treeRoot.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.8f, -0.7f);
        Light pointLight = lightGo.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(1.0f, 0.50f, 0.14f);
        pointLight.intensity = 5.8f;
        pointLight.range = 9.5f;
        pointLight.shadows = LightShadows.None;
        lightGo.AddComponent<UniversalAdditionalLightData>();

        // Audio Kebakaran 3D per pohon
        AudioSource fireAudio = treeRoot.AddComponent<AudioSource>();
        fireAudio.clip = fireLoopClip;
        fireAudio.loop = true;
        fireAudio.playOnAwake = false;
        fireAudio.spatialBlend = 0.85f;
        fireAudio.rolloffMode = AudioRolloffMode.Linear;
        fireAudio.minDistance = 2.5f;
        fireAudio.maxDistance = 16f;
        fireAudio.volume = 0.55f;

        FireTarget target = treeRoot.AddComponent<FireTarget>();
        target.maxHealth = 85f;
        target.regrowRate = 0f;
        target.flameParticles = flamePs;
        target.emberParticles = emberPs;
        target.steamParticles = steamPs;
        target.fireLight = pointLight;
        target.baseLightIntensity = 5.8f;
        target.foliageRenderers = foliageRenderers;
        target.healthyLeafMaterial = healthyLeafMat;
        target.burningLeafMaterial = burningLeafMat;
        target.extinguishedLeafMaterial = extinguishedLeafMat;
        target.fireAudioSource = fireAudio;
        target.maxFireVolume = 0.55f;

        return target;
    }

    private static void CreateDecorPineTree(string name, Transform parent, Vector3 pos, float scale, Material barkMat, Material leafMat)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;
        tree.transform.localScale = Vector3.one * scale;

        CreatePrimitive("Trunk", PrimitiveType.Cylinder, tree.transform,
            new Vector3(0f, 1.35f, 0f), Vector3.zero, new Vector3(0.44f, 1.35f, 0.44f), barkMat).isStatic = true;
        CreatePrimitive("Foliage_Bottom", PrimitiveType.Sphere, tree.transform,
            new Vector3(0f, 2.7f, 0f), Vector3.zero, new Vector3(2.4f, 1.6f, 2.4f), leafMat, false).isStatic = true;
        CreatePrimitive("Foliage_Mid", PrimitiveType.Sphere, tree.transform,
            new Vector3(0f, 3.8f, 0f), Vector3.zero, new Vector3(1.85f, 1.45f, 1.85f), leafMat, false).isStatic = true;
        CreatePrimitive("Foliage_Top", PrimitiveType.Sphere, tree.transform,
            new Vector3(0f, 4.8f, 0f), Vector3.zero, new Vector3(1.15f, 1.35f, 1.15f), leafMat, false).isStatic = true;
    }

    private static void CreateRock(string name, Transform parent, Vector3 pos, Vector3 scale, Material rockMat)
    {
        CreatePrimitive(name, PrimitiveType.Sphere, parent, pos, new Vector3(12f, 25f, 8f), scale, rockMat).isStatic = true;
    }

    private static void CreateAmbientForestEmbers(Transform parent, Material emberMat)
    {
        GameObject go = new GameObject("AmbientWildfireEmbers");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0f, 0.6f, 6.5f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new Color(1f, 0.62f, 0.18f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;

        var emission = ps.emission;
        emission.rateOverTime = 24f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(14f, 0.5f, 8f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f);
        vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.8f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = emberMat;
    }

    private static void BuildPlayerRig(
        Material hoseMat,
        Material nozzleRedMat,
        Material nozzleMetalMat,
        Material nozzleHoleMat,
        Material waterMat,
        Material waterLineMat,
        AudioClip waterSprayClip,
        AudioClip steamSizzleClip,
        out SensorInputReader sensorInput,
        out FirstPersonSensorController playerController,
        out WaterSprayer waterSprayer)
    {
        GameObject playerRoot = new GameObject("Player");
        playerRoot.transform.position = new Vector3(0f, 0f, 0f);

        sensorInput = playerRoot.AddComponent<SensorInputReader>();
        sensorInput.portName = "COM4";
        sensorInput.baudRate = 9600;
        sensorInput.deadZone = 0.1f;
        sensorInput.smoothing = 10f;
        sensorInput.enableKeyboardFallback = true;

        playerController = playerRoot.AddComponent<FirstPersonSensorController>();
        playerController.controlMode = SensorControlMode.MovePlayer;
        playerController.allowForwardBackward = false;
        playerController.moveSpeed = 5.5f;
        playerController.minX = -5.5f;
        playerController.maxX = 5.5f;

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(playerRoot.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        camGo.transform.localRotation = Quaternion.Euler(1.5f, 0f, 0f);

        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.18f, 0.11f, 0.08f);
        cam.fieldOfView = 64f;
        cam.nearClipPlane = 0.08f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>();

        playerController.aimPivot = camGo.transform;

        GameObject hosePivot = new GameObject("WaterHosePivot");
        hosePivot.transform.SetParent(camGo.transform, false);
        hosePivot.transform.localPosition = new Vector3(0.32f, -0.30f, 0.48f);
        hosePivot.transform.localRotation = Quaternion.identity;
        playerController.nozzlePivot = hosePivot.transform;

        GameObject nozzleAimRoot = new GameObject("NozzleAimRoot");
        nozzleAimRoot.transform.SetParent(hosePivot.transform, false);
        nozzleAimRoot.transform.localPosition = Vector3.zero;
        nozzleAimRoot.transform.localRotation = Quaternion.identity;

        CreatePrimitive("HoseBody", PrimitiveType.Cylinder, nozzleAimRoot.transform,
            new Vector3(0f, 0f, -0.16f), new Vector3(90f, 0f, 0f), new Vector3(0.085f, 0.24f, 0.085f), hoseMat, false);
        CreatePrimitive("NozzleCollar", PrimitiveType.Cylinder, nozzleAimRoot.transform,
            new Vector3(0f, 0f, 0.08f), new Vector3(90f, 0f, 0f), new Vector3(0.105f, 0.05f, 0.105f), nozzleRedMat, false);
        CreatePrimitive("NozzleBarrel", PrimitiveType.Cylinder, nozzleAimRoot.transform,
            new Vector3(0f, 0f, 0.20f), new Vector3(90f, 0f, 0f), new Vector3(0.068f, 0.12f, 0.068f), nozzleMetalMat, false);
        CreatePrimitive("NozzleOpening", PrimitiveType.Cylinder, nozzleAimRoot.transform,
            new Vector3(0f, 0f, 0.320f), new Vector3(90f, 0f, 0f), new Vector3(0.044f, 0.002f, 0.044f), nozzleHoleMat, false);

        // Titik exact di mulut ujung selang (z = 0.320)
        GameObject nozzleTip = new GameObject("NozzleTip");
        nozzleTip.transform.SetParent(nozzleAimRoot.transform, false);
        nozzleTip.transform.localPosition = new Vector3(0f, 0f, 0.320f);
        nozzleTip.transform.localRotation = Quaternion.identity;

        LineRenderer streamLine = nozzleTip.AddComponent<LineRenderer>();
        streamLine.sharedMaterial = waterLineMat;
        streamLine.useWorldSpace = true;
        streamLine.shadowCastingMode = ShadowCastingMode.Off;
        streamLine.receiveShadows = false;
        streamLine.numCapVertices = 4;
        streamLine.numCornerVertices = 4;
        streamLine.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.032f),
            new Keyframe(0.18f, 0.052f),
            new Keyframe(1f, 0.135f)
        );
        Gradient lineGrad = new Gradient();
        lineGrad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.88f, 0.97f, 1f), 0f),
                new GradientColorKey(new Color(0.38f, 0.82f, 0.98f), 0.55f),
                new GradientColorKey(new Color(0.76f, 0.94f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.90f, 0f),
                new GradientAlphaKey(0.68f, 0.7f),
                new GradientAlphaKey(0.20f, 1f)
            }
        );
        streamLine.colorGradient = lineGrad;

        ParticleSystem waterStreamPs = CreateWaterStreamParticles(nozzleTip.transform, waterMat);
        ParticleSystem waterSplashPs = CreateWaterSplashParticles(playerRoot.transform, waterMat);

        // Audio semprotan air dari ujung selang
        AudioSource sprayAudio = nozzleTip.AddComponent<AudioSource>();
        sprayAudio.clip = waterSprayClip;
        sprayAudio.loop = true;
        sprayAudio.playOnAwake = false;
        sprayAudio.spatialBlend = 0.2f;
        sprayAudio.volume = 0.38f;

        // Audio desis uap saat air mengenai pohon yang terbakar
        AudioSource sizzleAudio = waterSplashPs.gameObject.AddComponent<AudioSource>();
        sizzleAudio.clip = steamSizzleClip;
        sizzleAudio.loop = true;
        sizzleAudio.playOnAwake = false;
        sizzleAudio.spatialBlend = 0.7f;
        sizzleAudio.rolloffMode = AudioRolloffMode.Linear;
        sizzleAudio.minDistance = 2f;
        sizzleAudio.maxDistance = 16f;
        sizzleAudio.volume = 0f;

        waterSprayer = hosePivot.AddComponent<WaterSprayer>();
        waterSprayer.autoSpray = true;
        waterSprayer.sprayRange = 14f;
        waterSprayer.sprayRadius = 0.65f;
        waterSprayer.extinguishPower = 34f;
        waterSprayer.waterSpeed = 14.5f;
        waterSprayer.aimOrigin = camGo.transform;
        waterSprayer.nozzleAimTransform = nozzleAimRoot.transform;
        waterSprayer.nozzleOrigin = nozzleTip.transform;
        waterSprayer.waterStreamParticles = waterStreamPs;
        waterSprayer.waterSplashParticles = waterSplashPs;
        waterSprayer.waterStreamLine = streamLine;
        waterSprayer.sprayAudioSource = sprayAudio;
        waterSprayer.sizzleAudioSource = sizzleAudio;
        waterSprayer.sprayVolume = 0.38f;
        waterSprayer.sizzleVolume = 0.52f;
    }

    private static void BuildHUD(
        FireGameManager gameManager,
        SensorInputReader sensorInput,
        WaterSprayer waterSprayer,
        Sprite whiteSprite,
        Sprite crosshairSprite)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasGo = new GameObject("HUDCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();
        FireGameHUD hud = canvasGo.AddComponent<FireGameHUD>();
        hud.gameManager = gameManager;
        hud.sensorInput = sensorInput;
        hud.waterSprayer = waterSprayer;

        // Kiri Atas: Teks polos dengan bayangan tipis + 1 bar progress sederhana (tanpa kotak/panel)
        hud.roundLabel = CreateShadowText("RoundLabel", canvasGo.transform, font, "Ronde 1 / 3", 28,
            TextAnchor.MiddleLeft, Color.white, new Vector2(36f, -30f), new Vector2(260f, 36f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), FontStyle.Bold);

        hud.fireCountLabel = CreateShadowText("FireCountLabel", canvasGo.transform, font, "Api padam: 0 / 3", 19,
            TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.88f), new Vector2(36f, -66f), new Vector2(240f, 26f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), FontStyle.Normal);

        GameObject barTrackGo = CreateUIObject("ProgressTrack", canvasGo.transform);
        RectTransform trackRect = barTrackGo.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 1f);
        trackRect.anchorMax = new Vector2(0f, 1f);
        trackRect.pivot = new Vector2(0f, 1f);
        trackRect.anchoredPosition = new Vector2(36f, -98f);
        trackRect.sizeDelta = new Vector2(220f, 8f);
        Image trackImg = barTrackGo.AddComponent<Image>();
        trackImg.sprite = whiteSprite;
        trackImg.color = new Color(0f, 0f, 0f, 0.45f);

        GameObject barFillGo = CreateUIObject("ProgressFill", barTrackGo.transform);
        RectTransform fillRect = barFillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImg = barFillGo.AddComponent<Image>();
        fillImg.sprite = whiteSprite;
        fillImg.color = new Color(0.95f, 0.56f, 0.22f, 1f);
        hud.progressFillRect = fillRect;

        // Kanan Atas: Timer polos dengan bayangan tipis
        hud.timerLabel = CreateShadowText("TimerLabel", canvasGo.transform, font, "00:00", 26,
            TextAnchor.MiddleRight, Color.white, new Vector2(-36f, -30f), new Vector2(140f, 34f),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), FontStyle.Bold);

        // Tengah: Crosshair titik+garis simpel
        GameObject chGo = CreateUIObject("Crosshair", canvasGo.transform);
        RectTransform chRect = chGo.GetComponent<RectTransform>();
        chRect.anchorMin = new Vector2(0.5f, 0.5f);
        chRect.anchorMax = new Vector2(0.5f, 0.5f);
        chRect.sizeDelta = new Vector2(20f, 20f);
        Image chImg = chGo.AddComponent<Image>();
        chImg.sprite = crosshairSprite;
        chImg.color = hud.crosshairNormalColor;
        chImg.raycastTarget = false;
        hud.crosshairImage = chImg;

        // Bar tipis sisa api pohon yang sedang disemprot (muncul tepat di bawah crosshair saat kena api)
        GameObject targetBarBg = CreateUIObject("TargetFireBar", canvasGo.transform);
        RectTransform tbRect = targetBarBg.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0.5f, 0.5f);
        tbRect.anchorMax = new Vector2(0.5f, 0.5f);
        tbRect.anchoredPosition = new Vector2(0f, -24f);
        tbRect.sizeDelta = new Vector2(56f, 5f);
        Image tbImg = targetBarBg.AddComponent<Image>();
        tbImg.sprite = whiteSprite;
        tbImg.color = new Color(0f, 0f, 0f, 0.55f);
        tbImg.raycastTarget = false;

        GameObject targetFillGo = CreateUIObject("TargetFireFill", targetBarBg.transform);
        RectTransform tfRect = targetFillGo.GetComponent<RectTransform>();
        tfRect.anchorMin = new Vector2(0f, 0f);
        tfRect.anchorMax = new Vector2(1f, 1f);
        tfRect.offsetMin = Vector2.zero;
        tfRect.offsetMax = Vector2.zero;
        Image tfImg = targetFillGo.AddComponent<Image>();
        tfImg.sprite = whiteSprite;
        tfImg.color = new Color(1f, 0.55f, 0.2f, 1f);
        tfImg.raycastTarget = false;

        targetBarBg.SetActive(false);
        hud.targetBarRoot = targetBarBg;
        hud.targetBarFillRect = tfRect;

        // Kiri Bawah: Petunjuk kontrol singkat polos (tanpa kotak)
        hud.controlHintLabel = CreateShadowText("ControlHintLabel", canvasGo.transform, font,
            "A / D: Gerak   |   Space: Kalibrasi   |   R: Ulang", 16,
            TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.72f), new Vector2(36f, 24f), new Vector2(540f, 28f),
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), FontStyle.Normal);

        // Teks transisi antar ronde (polos di tengah atas, tanpa kotak)
        hud.roundBannerLabel = CreateShadowText("RoundBannerLabel", canvasGo.transform, font,
            "Ronde 1 selesai!", 32, TextAnchor.MiddleCenter, Color.white,
            new Vector2(0f, 140f), new Vector2(700f, 48f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FontStyle.Bold);
        hud.roundBannerLabel.gameObject.SetActive(false);

        // Layar Selesai (overlay gelap halus + teks bersih + tombol Main Lagi)
        GameObject winOverlay = CreateUIObject("WinOverlay", canvasGo.transform);
        RectTransform winRect = winOverlay.GetComponent<RectTransform>();
        winRect.anchorMin = Vector2.zero;
        winRect.anchorMax = Vector2.one;
        winRect.offsetMin = Vector2.zero;
        winRect.offsetMax = Vector2.zero;
        Image winBg = winOverlay.AddComponent<Image>();
        winBg.sprite = whiteSprite;
        winBg.color = new Color(0f, 0f, 0f, 0.58f);

        CreateShadowText("WinTitle", winOverlay.transform, font, "Selesai!", 54,
            TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 56f), new Vector2(500f, 68f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FontStyle.Bold);

        hud.winSummaryLabel = CreateShadowText("WinSummary", winOverlay.transform, font,
            "9 pohon api berhasil dipadamkan dalam 00:00", 24,
            TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.90f), new Vector2(0f, -6f), new Vector2(680f, 38f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FontStyle.Normal);

        GameObject btnGo = CreateUIObject("PlayAgainButton", winOverlay.transform);
        RectTransform btnRect = btnGo.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.5f);
        btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = new Vector2(0f, -84f);
        btnRect.sizeDelta = new Vector2(200f, 50f);
        Image btnImg = btnGo.AddComponent<Image>();
        btnImg.sprite = whiteSprite;
        btnImg.color = Color.white;
        Button btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        hud.playAgainButton = btn;

        CreateUIText("PlayAgainLabel", btnGo.transform, font, "Main Lagi", 20,
            TextAnchor.MiddleCenter, new Color(0.12f, 0.12f, 0.12f, 1f),
            Vector2.zero, new Vector2(180f, 40f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FontStyle.Bold);

        winOverlay.SetActive(false);
        hud.winOverlayRoot = winOverlay;

        // EventSystem
        GameObject esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
    }

    private static Text CreateShadowText(
        string name,
        Transform parent,
        Font font,
        string content,
        int fontSize,
        TextAnchor alignment,
        Color color,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        FontStyle fontStyle = FontStyle.Normal)
    {
        Text txt = CreateUIText(name, parent, font, content, fontSize, alignment, color, anchoredPos, sizeDelta, anchorMin, anchorMax, pivot, fontStyle);
        Shadow shadow = txt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return txt;
    }

    private static ParticleSystem CreateTreeFlameParticles(Transform parent, Material mat)
    {
        GameObject go = new GameObject("FlameParticles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 1.35f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
        main.startColor = new Color(1f, 0.72f, 0.22f, 0.95f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 180;

        var emission = ps.emission;
        emission.rateOverTime = 52f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(1.15f, 1.85f, 1.15f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.55f), 0f),
                new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.45f),
                new GradientColorKey(new Color(0.65f, 0.08f, 0.02f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.95f, 0.15f),
                new GradientAlphaKey(0.8f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = grad;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.65f),
            new Keyframe(0.3f, 1.15f),
            new Keyframe(1f, 0.15f)
        );
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 1.5f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;

        return ps;
    }

    private static ParticleSystem CreateEmberParticles(Transform parent, Material mat)
    {
        GameObject go = new GameObject("EmberParticles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 1.8f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new Color(1f, 0.8f, 0.25f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 18f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 28f;
        shape.radius = 0.7f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.8f;
        noise.frequency = 1.8f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;

        return ps;
    }

    private static ParticleSystem CreateSteamParticles(Transform parent, Material mat)
    {
        GameObject go = new GameObject("SteamParticles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.35f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startColor = new Color(0.88f, 0.92f, 0.96f, 0.45f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;

        var emission = ps.emission;
        emission.rateOverTime = 26f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.85f, 0.9f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.2f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;

        return ps;
    }

    private static ParticleSystem CreateWaterStreamParticles(Transform parent, Material mat)
    {
        GameObject go = new GameObject("WaterStreamParticles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = 0.42f;
        main.startSpeed = 14.5f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.11f);
        main.startColor = new Color(0.60f, 0.89f, 1.0f, 0.85f);
        main.gravityModifier = 0f;
        // Local space di dalam NozzleTip -> setiap partikel keluar 100% dari lubang mulut selang tanpa lag
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 450;

        var emission = ps.emission;
        emission.rateOverTime = 240f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 1.4f;
        shape.radius = 0.008f;
        shape.position = Vector3.zero;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.88f, 0.97f, 1f), 0f),
                new GradientColorKey(new Color(0.38f, 0.82f, 0.98f), 0.6f),
                new GradientColorKey(new Color(0.76f, 0.94f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.72f, 0.78f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = grad;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.42f),
            new Keyframe(0.45f, 1.15f),
            new Keyframe(1f, 2.1f)
        ));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;

        return ps;
    }

    private static ParticleSystem CreateWaterSplashParticles(Transform parent, Material mat)
    {
        GameObject go = new GameObject("WaterSplashParticles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 1.4f, 5f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.40f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startColor = new Color(0.78f, 0.94f, 1f, 0.75f);
        main.gravityModifier = 0.8f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;

        var emission = ps.emission;
        emission.rateOverTime = 60f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.24f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;

        return ps;
    }

    private static GameObject CreatePrimitive(
        string name,
        PrimitiveType type,
        Transform parent,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat,
        bool keepCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null && mat != null)
        {
            rend.sharedMaterial = mat;
        }

        if (!keepCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        return go;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static Text CreateUIText(
        string name,
        Transform parent,
        Font font,
        string content,
        int fontSize,
        TextAnchor alignment,
        Color color,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        FontStyle fontStyle = FontStyle.Normal)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;

        Text txt = go.AddComponent<Text>();
        txt.font = font;
        txt.fontStyle = fontStyle;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = alignment;
        txt.color = color;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
        return txt;
    }

    private static Material CreateLitMaterial(string name, Color color, float smoothness, float metallic)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        Material mat = existing != null ? existing : new Material(shader);
        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);

        if (existing == null)
        {
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static Material CreateStreamLineMaterial(string name)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Sprites/Default");

        Material mat = existing != null ? existing : new Material(shader);
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_BLENDMODE_ADD");
        mat.renderQueue = (int)RenderQueue.Transparent;

        if (existing == null)
        {
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static Material CreateParticleMaterial(string name, Texture2D mainTex, bool additive)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Particles/Standard Unlit")
                        ?? Shader.Find("Sprites/Default");

        Material mat = existing != null ? existing : new Material(shader);
        mat.shader = shader;
        mat.SetTexture("_BaseMap", mainTex);
        mat.SetTexture("_MainTex", mainTex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", additive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

        if (additive)
        {
            mat.EnableKeyword("_BLENDMODE_ADD");
        }
        else
        {
            mat.DisableKeyword("_BLENDMODE_ADD");
        }

        mat.renderQueue = (int)RenderQueue.Transparent;

        if (existing == null)
        {
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static Texture2D EnsureSoftParticleTexture()
    {
        if (!File.Exists(SoftParticleTexPath))
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(SoftParticleTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SoftParticleTexPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(SoftParticleTexPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(SoftParticleTexPath);
    }

    private static Sprite EnsureWhiteSprite()
    {
        if (!File.Exists(WhiteSpritePath))
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(WhiteSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(WhiteSpritePath, ImportAssetOptions.ForceUpdate);
        }

        return ImportAsSingleSprite(WhiteSpritePath);
    }

    private static Sprite EnsureSimpleCrosshairSprite()
    {
        if (!File.Exists(SimpleCrosshairPath))
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, clear);
                }
            }

            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= 4.5f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(SimpleCrosshairPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SimpleCrosshairPath, ImportAssetOptions.ForceUpdate);
        }

        return ImportAsSingleSprite(SimpleCrosshairPath);
    }

    private static Sprite ImportAsSingleSprite(string assetPath)
    {
        if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
        {
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string full = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == scenePath)
            {
                scenes[i].enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
