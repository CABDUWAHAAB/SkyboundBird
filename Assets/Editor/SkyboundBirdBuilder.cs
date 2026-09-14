using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

[InitializeOnLoad]
public static class SkyboundBirdBuilder
{
    const string BuiltMarker = "Assets/.skybound-built";

    static SkyboundBirdBuilder() => EditorApplication.delayCall += TryBuild;

    public static void BuildWebGL()
    {
        string[] args = Environment.GetCommandLineArgs();
        int outputIndex = Array.IndexOf(args, "-buildOutput");
        string output = outputIndex >= 0 && outputIndex + 1 < args.Length ? args[outputIndex + 1] : "Builds/WebGL";
        BuildReport report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, output, BuildTarget.WebGL, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"WebGL build failed: {report.summary.result}");
    }

    [MenuItem("Tools/Skybound Bird/Rebuild Game")]
    public static void Build()
    {
        EnsureFolders();
        AssetDatabase.Refresh();

        Material groundMaterial = Material("Assets/Materials/Ground.mat", new Color(0.16f, 0.48f, 0.27f), 0f, 0.18f);
        Material wallMaterial = Material("Assets/Materials/Walls.mat", new Color(0.08f, 0.18f, 0.28f), 0.05f, 0.3f);
        Material obstacleMaterial = Material("Assets/Materials/Obstacles.mat", new Color(0.1f, 0.75f, 0.95f), 0.15f, 0.45f);
        Material birdBlue = Material("Assets/Materials/BirdBlue.mat", new Color(0.05f, 0.55f, 0.95f), 0.05f, 0.5f);
        Material birdWhite = Material("Assets/Materials/BirdWhite.mat", new Color(0.95f, 0.98f, 1f), 0f, 0.35f);
        Material birdOrange = Material("Assets/Materials/BirdOrange.mat", new Color(1f, 0.46f, 0.08f), 0f, 0.3f);
        Material birdBlack = Material("Assets/Materials/BirdBlack.mat", new Color(0.015f, 0.02f, 0.03f), 0f, 0.15f);
        Material indicatorMaterial = Material("Assets/Materials/LandingIndicator.mat", new Color(0.05f, 0.09f, 0.14f, 0.45f), 0f, 0f);
        Material cloudMaterial = Material("Assets/Materials/Cloud.mat", new Color(0.92f, 0.97f, 1f), 0f, 0.1f);

        CreateAudioAssets();
        InputActionAsset input = CreateInputActions();
        AnimatorController birdAnimator = CreateBirdAnimator();
        GameObject[] obstacleVariants = CreateObstaclePrefabs(obstacleMaterial);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Game";

        Camera camera = CreateCamera();
        CreateLighting();
        CreateEnvironment(groundMaterial, wallMaterial, cloudMaterial);

        Transform indicator = Primitive("Landing Indicator", PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 0f), new Vector3(0.85f, 0.025f, 0.85f), indicatorMaterial, false).transform;
        GameObject bird = CreateBird(input, birdAnimator, birdBlue, birdWhite, birdOrange, birdBlack, indicator);
        CreateGameSystems(bird, obstacleVariants);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.44f, 0.58f, 0.72f);
        camera.backgroundColor = new Color(0.34f, 0.72f, 0.93f);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Game.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true) };
        AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");

        PlayerSettings.productName = "Skybound Bird";
        PlayerSettings.companyName = "Abdika Games";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.runInBackground = true;
        QualitySettings.vSyncCount = 1;

        File.WriteAllText(BuiltMarker, "Built by SkyboundBirdBuilder");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Skybound Bird project built successfully.");
    }

    static void TryBuild()
    {
        if (File.Exists(BuiltMarker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryBuild;
            return;
        }

        try { Build(); }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    static void EnsureFolders()
    {
        foreach (string folder in new[] { "Assets/Scenes", "Assets/Materials", "Assets/Prefabs", "Assets/Animations", "Assets/Audio", "Assets/UI" })
            Directory.CreateDirectory(folder);
    }

    static Camera CreateCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.SetPositionAndRotation(new Vector3(0f, 5.2f, -12f), Quaternion.Euler(8f, 0f, 0f));
        var camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.fieldOfView = 62f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 180f;
        go.AddComponent<AudioListener>();
        return camera;
    }

    static void CreateLighting()
    {
        var sun = new GameObject("Directional Light");
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.96f, 0.86f);
        light.intensity = 1.35f;
        light.shadows = LightShadows.Soft;
    }

    static void CreateEnvironment(Material ground, Material walls, Material clouds)
    {
        var environment = new GameObject("Environment");
        GameObject floor = Primitive("Ground", PrimitiveType.Cube, new Vector3(0f, -0.25f, 48f), new Vector3(12f, 0.5f, 120f), ground, true);
        floor.transform.SetParent(environment.transform);

        foreach (float x in new[] { -6.25f, 6.25f })
        {
            GameObject wall = Primitive(x < 0 ? "West Wall" : "East Wall", PrimitiveType.Cube, new Vector3(x, 5f, 48f), new Vector3(0.5f, 10.5f, 120f), walls, true);
            wall.transform.SetParent(environment.transform);
        }

        for (int i = 0; i < 12; i++)
        {
            var cloud = new GameObject($"Cloud {i + 1:00}");
            cloud.transform.SetParent(environment.transform);
            cloud.transform.position = new Vector3((i % 2 == 0 ? -1f : 1f) * (7f + i % 3), 7f + i % 4, 12f + i * 9f);
            for (int puff = 0; puff < 3; puff++)
            {
                GameObject part = Primitive($"Puff {puff}", PrimitiveType.Sphere, new Vector3((puff - 1) * 0.8f, puff == 1 ? 0.35f : 0f, 0f), new Vector3(1.2f, 0.7f, 0.65f), clouds, false);
                part.transform.SetParent(cloud.transform, false);
            }
        }
    }

    static GameObject CreateBird(InputActionAsset input, AnimatorController controller, Material blue, Material white, Material orange, Material black, Transform indicator)
    {
        var bird = new GameObject("Bird");
        bird.transform.position = new Vector3(0f, 3.3f, 0f);
        var body = bird.AddComponent<Rigidbody>();
        body.mass = 1.15f;
        body.linearDamping = 0.65f;
        body.angularDamping = 2f;
        body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        var collider = bird.AddComponent<SphereCollider>();
        collider.radius = 0.58f;

        var playerInput = bird.AddComponent<PlayerInput>();
        playerInput.actions = input;
        playerInput.defaultActionMap = "Bird";
        playerInput.notificationBehavior = PlayerNotifications.SendMessages;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(bird.transform, false);
        ChildPrimitive(visual.transform, "Body", PrimitiveType.Sphere, new Vector3(0f, 0f, 0f), new Vector3(1.05f, 0.78f, 1.25f), blue);
        ChildPrimitive(visual.transform, "Chest", PrimitiveType.Sphere, new Vector3(0f, -0.12f, 0.33f), new Vector3(0.68f, 0.58f, 0.74f), white);
        ChildPrimitive(visual.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.38f, 0.43f), new Vector3(0.72f, 0.65f, 0.72f), blue);
        ChildPrimitive(visual.transform, "Beak", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0.95f), new Vector3(0.28f, 0.2f, 0.46f), orange).transform.rotation = Quaternion.Euler(8f, 0f, 0f);
        ChildPrimitive(visual.transform, "LeftEye", PrimitiveType.Sphere, new Vector3(-0.24f, 0.5f, 0.72f), new Vector3(0.13f, 0.13f, 0.08f), black);
        ChildPrimitive(visual.transform, "RightEye", PrimitiveType.Sphere, new Vector3(0.24f, 0.5f, 0.72f), new Vector3(0.13f, 0.13f, 0.08f), black);
        ChildPrimitive(visual.transform, "Tail", PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.75f), new Vector3(0.38f, 0.16f, 0.58f), blue).transform.rotation = Quaternion.Euler(-20f, 0f, 0f);
        ChildPrimitive(visual.transform, "LeftWing", PrimitiveType.Cube, new Vector3(-0.68f, 0f, 0f), new Vector3(0.7f, 0.13f, 0.72f), blue).transform.rotation = Quaternion.Euler(0f, -8f, 18f);
        ChildPrimitive(visual.transform, "RightWing", PrimitiveType.Cube, new Vector3(0.68f, 0f, 0f), new Vector3(0.7f, 0.13f, 0.72f), blue).transform.rotation = Quaternion.Euler(0f, 8f, -18f);

        Animator animator = bird.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        AudioSource audio = bird.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.volume = 0.7f;
        var script = bird.AddComponent<BirdController>();
        var serialized = new SerializedObject(script);
        Object(serialized, "landingIndicator", indicator);
        Object(serialized, "animator", animator);
        Object(serialized, "audioSource", audio);
        Object(serialized, "flapClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Flap.wav"));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return bird;
    }

    static void CreateGameSystems(GameObject bird, GameObject[] variants)
    {
        var spawnerObject = new GameObject("Obstacle Manager");
        var spawner = spawnerObject.AddComponent<ObstacleSpawner>();
        var spawnerData = new SerializedObject(spawner);
        SerializedProperty list = spawnerData.FindProperty("obstacleVariants");
        list.arraySize = variants.Length;
        for (int i = 0; i < variants.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = variants[i];
        spawnerData.ApplyModifiedPropertiesWithoutUndo();

        PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1920, 1080);
        panel.match = 0.5f;
        AssetDatabase.DeleteAsset("Assets/UI/HUDPanel.asset");
        AssetDatabase.CreateAsset(panel, "Assets/UI/HUDPanel.asset");

        var managerObject = new GameObject("Game Manager");
        var document = managerObject.AddComponent<UIDocument>();
        document.panelSettings = panel;
        document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/HUD.uxml");

        AudioSource music = managerObject.AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music.wav");
        music.loop = true;
        music.playOnAwake = false;
        music.volume = 0.16f;
        AudioSource effects = managerObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.volume = 0.65f;

        var manager = managerObject.AddComponent<GameManager>();
        var data = new SerializedObject(manager);
        Object(data, "hud", document);
        Object(data, "bird", bird.GetComponent<BirdController>());
        Object(data, "spawner", spawner);
        Object(data, "musicSource", music);
        Object(data, "effectsSource", effects);
        Object(data, "pointClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Point.wav"));
        Object(data, "collisionClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Collision.wav"));
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static InputActionAsset CreateInputActions()
    {
        AssetDatabase.DeleteAsset("Assets/Bird.inputactions");
        InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
        InputActionMap map = asset.AddActionMap("Bird");
        map.AddAction("Vertical", InputActionType.Button).AddBinding("<Keyboard>/w");
        InputAction horizontal = map.AddAction("Horizontal", InputActionType.Value);
        horizontal.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        File.WriteAllText("Assets/Bird.inputactions", asset.ToJson());
        UnityEngine.Object.DestroyImmediate(asset);
        AssetDatabase.ImportAsset("Assets/Bird.inputactions", ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Bird.inputactions");
    }

    static AnimatorController CreateBirdAnimator()
    {
        AssetDatabase.DeleteAsset("Assets/Animations/Bird.controller");
        AssetDatabase.DeleteAsset("Assets/Animations/Flap.anim");
        AssetDatabase.DeleteAsset("Assets/Animations/Death.anim");

        var flap = new AnimationClip { name = "Flap", frameRate = 30f };
        Curve(flap, "Visual/LeftWing", "localEulerAnglesRaw.z", new Keyframe(0f, 20f), new Keyframe(0.16f, 62f), new Keyframe(0.32f, 20f));
        Curve(flap, "Visual/RightWing", "localEulerAnglesRaw.z", new Keyframe(0f, -20f), new Keyframe(0.16f, -62f), new Keyframe(0.32f, -20f));
        AnimationClipSettings flapSettings = AnimationUtility.GetAnimationClipSettings(flap);
        flapSettings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(flap, flapSettings);
        AssetDatabase.CreateAsset(flap, "Assets/Animations/Flap.anim");

        var death = new AnimationClip { name = "Death", frameRate = 30f };
        Curve(death, string.Empty, "localEulerAnglesRaw.z", new Keyframe(0f, 0f), new Keyframe(0.65f, 150f));
        Curve(death, "Visual", "m_LocalScale.x", new Keyframe(0f, 1f), new Keyframe(0.2f, 1.22f), new Keyframe(0.65f, 0.82f));
        Curve(death, "Visual", "m_LocalScale.y", new Keyframe(0f, 1f), new Keyframe(0.2f, 0.82f), new Keyframe(0.65f, 1.08f));
        AssetDatabase.CreateAsset(death, "Assets/Animations/Death.anim");

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/Bird.controller");
        controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState flapState = machine.AddState("Flap");
        flapState.motion = flap;
        machine.defaultState = flapState;
        AnimatorState deathState = machine.AddState("Death");
        deathState.motion = death;
        AnimatorStateTransition transition = flapState.AddTransition(deathState);
        transition.hasExitTime = false;
        transition.duration = 0.08f;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
        return controller;
    }

    static GameObject[] CreateObstaclePrefabs(Material material)
    {
        AssetDatabase.DeleteAsset("Assets/Prefabs/ObstacleBase.prefab");
        for (int i = 0; i < 9; i++) AssetDatabase.DeleteAsset($"Assets/Prefabs/ObstacleVariant{i + 1:00}.prefab");

        GameObject root = CreateObstacleObject(material);
        GameObject basePrefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/ObstacleBase.prefab");
        UnityEngine.Object.DestroyImmediate(root);

        var variants = new GameObject[9];
        for (int i = 0; i < variants.Length; i++)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = $"Obstacle Variant {i + 1:00}";
            ConfigureObstacle(instance, i);
            string path = $"Assets/Prefabs/ObstacleVariant{i + 1:00}.prefab";
            variants[i] = PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        return variants;
    }

    static GameObject CreateObstacleObject(Material material)
    {
        var root = new GameObject("Obstacle Base");
        root.AddComponent<ObstacleMover>();
        for (int lane = 0; lane < 3; lane++)
        {
            var pillar = new GameObject($"Pillar {lane + 1}");
            pillar.transform.SetParent(root.transform, false);
            pillar.transform.localPosition = new Vector3((lane - 1) * 3.5f, 0f, 0f);
            ChildPrimitive(pillar.transform, "Bottom", PrimitiveType.Cube, Vector3.zero, Vector3.one, material);
            ChildPrimitive(pillar.transform, "Top", PrimitiveType.Cube, Vector3.zero, Vector3.one, material);
            ChildPrimitive(pillar.transform, "Bottom Cap", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.85f, 0.15f, 0.85f), material);
            ChildPrimitive(pillar.transform, "Top Cap", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.85f, 0.15f, 0.85f), material);
        }
        var gate = new GameObject("Score Gate");
        gate.transform.SetParent(root.transform, false);
        var gateCollider = gate.AddComponent<BoxCollider>();
        gateCollider.isTrigger = true;
        gateCollider.size = new Vector3(11.5f, 9f, 0.8f);
        gateCollider.center = new Vector3(0f, 4.5f, 0f);
        gate.AddComponent<ScoreGate>();
        ConfigureObstacle(root, 0);
        return root;
    }

    static void ConfigureObstacle(GameObject root, int variant)
    {
        const float ceiling = 10f;
        const float gapSize = 2.65f;
        for (int lane = 0; lane < 3; lane++)
        {
            float gapCenter = 2.4f + ((variant * 2 + lane) % 4) * 1.35f;
            Transform pillar = root.transform.Find($"Pillar {lane + 1}");
            Transform bottom = pillar.Find("Bottom");
            Transform top = pillar.Find("Top");
            Transform bottomCap = pillar.Find("Bottom Cap");
            Transform topCap = pillar.Find("Top Cap");
            float bottomHeight = Mathf.Max(0.6f, gapCenter - gapSize * 0.5f);
            float topStart = gapCenter + gapSize * 0.5f;
            float topHeight = Mathf.Max(0.6f, ceiling - topStart);
            bottom.localPosition = new Vector3(0f, bottomHeight * 0.5f, 0f);
            bottom.localScale = new Vector3(1.35f, bottomHeight, 1.15f);
            top.localPosition = new Vector3(0f, topStart + topHeight * 0.5f, 0f);
            top.localScale = new Vector3(1.35f, topHeight, 1.15f);
            bottomCap.localPosition = new Vector3(0f, bottomHeight, 0f);
            topCap.localPosition = new Vector3(0f, topStart, 0f);
        }
    }

    static Material Material(string path, Color color, float metallic, float smoothness)
    {
        AssetDatabase.DeleteAsset(path);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (color.a < 1f)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider && go.TryGetComponent<Collider>(out Collider component)) UnityEngine.Object.DestroyImmediate(component);
        return go;
    }

    static GameObject ChildPrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject go = Primitive(name, type, Vector3.zero, localScale, material, true);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        if (parent.root.name == "Bird" && go.TryGetComponent<Collider>(out Collider component)) UnityEngine.Object.DestroyImmediate(component);
        return go;
    }

    static void Object(SerializedObject serialized, string field, UnityEngine.Object value)
        => serialized.FindProperty(field).objectReferenceValue = value;

    static void Curve(AnimationClip clip, string path, string property, params Keyframe[] keys)
        => AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), new AnimationCurve(keys));

    static void CreateAudioAssets()
    {
        WriteWave("Assets/Audio/Flap.wav", 0.13f, (t, random) => Mathf.Sin(t * 950f) * Mathf.Exp(-t * 24f));
        WriteWave("Assets/Audio/Point.wav", 0.2f, (t, random) => Mathf.Sin(t * (1250f + t * 1800f)) * Mathf.Exp(-t * 11f));
        WriteWave("Assets/Audio/Collision.wav", 0.42f, (t, random) => ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 7f));
        WriteWave("Assets/Audio/Music.wav", 6f, (t, random) =>
        {
            float[] notes = { 261.63f, 329.63f, 392f, 523.25f, 392f, 329.63f };
            float frequency = notes[Mathf.FloorToInt(t * 2f) % notes.Length];
            return (Mathf.Sin(t * frequency * Mathf.PI * 2f) + 0.35f * Mathf.Sin(t * frequency * Mathf.PI * 4f)) * 0.28f;
        });
        AssetDatabase.Refresh();
    }

    static void WriteWave(string path, float duration, Func<float, System.Random, float> sample)
    {
        const int rate = 44100;
        int sampleCount = Mathf.CeilToInt(duration * rate);
        byte[] bytes = new byte[44 + sampleCount * 2];
        using var stream = new MemoryStream(bytes);
        using var writer = new BinaryWriter(stream);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + sampleCount * 2);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(sampleCount * 2);
        var random = new System.Random(path.GetHashCode());
        for (int i = 0; i < sampleCount; i++)
        {
            float value = Mathf.Clamp(sample(i / (float)rate, random), -1f, 1f);
            writer.Write((short)(value * short.MaxValue));
        }
        File.WriteAllBytes(path, bytes);
    }
}
