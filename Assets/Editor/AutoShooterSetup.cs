using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

public static class AutoShooterSetup
{
    private const string ModelsPath = "Assets/Models";
    private const string AnimPath = "Assets/Animations";
    private const string MatPath = "Assets/Materials";
    private const string TexPath = "Assets/Textures";
    private const string UITexPath = "Assets/Textures/UI";
    private const string PrefabPath = "Assets/Prefabs";
    private const string ScenePath = "Assets/Scenes/Game.unity";

    private static Sprite _uiPanelSprite;
    private static Sprite _uiButtonSprite;
    private static Sprite _uiHeartSprite;
    private static Sprite _uiShieldSprite;
    private static Sprite _uiCoinSprite;
    private static Sprite _uiHPBarSprite;

    [MenuItem("Tools/AutoShooter/Setup Everything (1-Click)")]
    public static void SetupEverything()
    {
        EnsureTag("Enemy");
        EnsureFolders();
        if (Shader.Find("Custom/AutoShooter ToonLit") == null)
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        CreateUISprites();
        ConfigureFBXModels();
        var animController = CreateAnimatorController();
        var heroController = CreateHeroAnimatorController();
        EnsureVFXResourceMaterial();

        var hpBarPrefab = CreateEnemyHPBarPrefab();
        var bulletPrefab = CreateBulletPrefab();
        var playerPrefab = CreatePlayerPrefab(heroController, bulletPrefab);

        var goblinPrefab = CreateEnemyPrefab<EnemyGoblin>("Enemy_Goblin", animController, hpBarPrefab, 0.50f, "Characters/Goblin_Full.fbx", "Enemies/Goblin_Weapon.fbx");
        var orcPrefab = CreateEnemyPrefab<EnemyOrc>("Enemy_Orc", animController, hpBarPrefab, 0.68f, "Characters/Orc_Full.fbx", "Enemies/Orc_Weapon.fbx");
        var golemPrefab = CreateEnemyPrefab<EnemyGolem>("Enemy_Golem", animController, hpBarPrefab, 0.88f, "Characters/Golem_Full.fbx", null);
        var bossPrefab = CreateEnemyPrefab<BossEnemy>("Enemy_Boss", animController, hpBarPrefab, 1.15f, "Characters/Boss_Full.fbx", "Enemies/Boss_Weapon.fbx");
        var miniBossPrefab = CreateEnemyPrefab<EnemyMiniBoss>("Enemy_MiniBoss", animController, hpBarPrefab, 0.96f, "Characters/MiniBoss_Full.fbx", "Enemies/MiniBoss_Weapon.fbx");

        var buffDamage = CreateBuffPrefab<BuffDamage>("Buff_Damage", "УРОН x2", new Color(1f, 0.25f, 0.25f), "Buffs/Buff_Sword.fbx");
        var buffFireRate = CreateBuffPrefab<BuffFireRate>("Buff_FireRate", "СКОРОСТЬ", new Color(1f, 0.85f, 0.1f), "Buffs/Buff_Lightning.fbx");
        var buffExtra = CreateBuffPrefab<BuffExtraShooter>("Buff_ExtraShooter", "+1 СТРЕЛОК", new Color(0.2f, 0.7f, 1f), "Buffs/Buff_ExtraShooter.fbx");
        var buffShield = CreateBuffPrefab<BuffShield>("Buff_Shield", "ЩИТ", new Color(0.2f, 1f, 0.9f), "Buffs/Buff_Shield.fbx");
        var buffMagnet = CreateBuffPrefab<BuffMagnet>("Buff_Magnet", "МАГНИТ", new Color(0.8f, 0.3f, 1f), "Buffs/Buff_Magnet.fbx");
        var buffExplosion = CreateBuffPrefab<BuffExplosion>("Buff_Explosion", "ВЗРЫВ", new Color(1f, 0.5f, 0.1f), "Buffs/Buff_Bomb.fbx");

        BuildGameScene(
            playerPrefab,
            goblinPrefab, orcPrefab, golemPrefab, bossPrefab, miniBossPrefab,
            buffDamage, buffFireRate, buffExtra, buffShield, buffMagnet, buffExplosion
        );

        ConfigureWebGLDefaults();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "AutoShooter Setup Complete!",
                "Сцена Game.unity, Blender-модели, префабы, звук и UI полностью настроены!\n\nНажми Play (▶) чтобы протестировать игру.",
                "Погнали!");
        }
        Debug.Log("[AutoShooterSetup] Setup Complete!");
    }

    [MenuItem("Tools/AutoShooter/Build WebGL")]
    public static void BuildWebGL()
    {
        SetupEverything();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        }

        string buildPath = "Builds/WebGL";
        if (Directory.Exists(buildPath))
            Directory.Delete(buildPath, true);
        Directory.CreateDirectory(buildPath);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = buildPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[AutoShooterSetup] BUILD_RESULT: {report.summary.result}, Errors: {report.summary.totalErrors}, Size: {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception($"WebGL build failed with result: {report.summary.result}");
        }
    }

    private static void ConfigureWebGLDefaults()
    {
        PlayerSettings.bundleVersion = "1.8.0";
        PlayerSettings.WebGL.template = "PROJECT:YandexGames";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
    }

    private static void EnsureTag(string tag)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        var tagManager = new SerializedObject(assets[0]);
        var tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    private static void EnsureFolders()
    {
        string[] folders =
        {
            "Assets/Animations",
            "Assets/Materials",
            "Assets/Materials/Toon",
            "Assets/Textures",
            "Assets/Textures/UI",
            "Assets/Resources",
            "Assets/Prefabs",
            "Assets/Prefabs/Enemies",
            "Assets/Prefabs/Buffs",
            "Assets/Scenes",
            "Assets/Shaders"
        };
        foreach (var f in folders)
        {
            if (!AssetDatabase.IsValidFolder(f))
            {
                string parent = Path.GetDirectoryName(f)?.Replace("\\", "/");
                string name = Path.GetFileName(f);
                if (!string.IsNullOrEmpty(parent))
                    AssetDatabase.CreateFolder(parent, name);
            }
        }
    }

    private static void ConfigureFBXModels()
    {
        string baseAvatarPath = $"{ModelsPath}/Animations/Mixamo/Idle.fbx";
        ConfigureFBX(baseAvatarPath, true, true, null);

        var baseAvatar = LoadAvatar(baseAvatarPath);
        ConfigureFBX($"{ModelsPath}/Animations/Mixamo/Run_Smooth.fbx", true, true, baseAvatar);
        ConfigureFBX($"{ModelsPath}/Animations/Mixamo/Death.fbx", true, false, baseAvatar);
        ConfigureFBX($"{ModelsPath}/Animations/Hero/Hero_Idle.fbx", true, true, baseAvatar);
        ConfigureFBX($"{ModelsPath}/Animations/Hero/Hero_RunFwd.fbx", true, true, baseAvatar);
        ConfigureFBX($"{ModelsPath}/Animations/Hero/Hero_StrafeLeft.fbx", true, true, baseAvatar);
        ConfigureFBX($"{ModelsPath}/Animations/Hero/Hero_StrafeRight.fbx", true, true, baseAvatar);

        // Импортируем материалы внутрь Blender-моделей корректно
        string[] propFbxs =
        {
            $"{ModelsPath}/Weapons/AssaultRifle.fbx",
            $"{ModelsPath}/Weapons/LaserRifle.fbx",
            $"{ModelsPath}/Weapons/MachineGun.fbx",
            $"{ModelsPath}/Weapons/RocketLauncher.fbx",
            $"{ModelsPath}/Buffs/BuffCrate.fbx",
            $"{ModelsPath}/Buffs/Buff_Sword.fbx",
            $"{ModelsPath}/Buffs/Buff_Lightning.fbx",
            $"{ModelsPath}/Buffs/Buff_ExtraShooter.fbx",
            $"{ModelsPath}/Buffs/Buff_Shield.fbx",
            $"{ModelsPath}/Buffs/Buff_Magnet.fbx",
            $"{ModelsPath}/Buffs/Buff_Bomb.fbx",
            $"{ModelsPath}/Environment/Building_A.fbx",
            $"{ModelsPath}/Environment/Building_B.fbx",
            $"{ModelsPath}/Environment/Tree_Planter.fbx",
            $"{ModelsPath}/Environment/StreetLamp.fbx",
            $"{ModelsPath}/Environment/Car_Van.fbx",
            $"{ModelsPath}/Environment/RoadBarrier.fbx",
            $"{ModelsPath}/Environment/City_Hydrant.fbx",
            $"{ModelsPath}/Environment/City_TrafficLight.fbx",
            $"{ModelsPath}/Environment/Forest_PineTree.fbx",
            $"{ModelsPath}/Environment/Forest_Rock.fbx",
            $"{ModelsPath}/Environment/Forest_Mushroom.fbx",
            $"{ModelsPath}/Environment/Forest_Cabin.fbx",
            $"{ModelsPath}/Environment/Highway_Arch.fbx",
            $"{ModelsPath}/Environment/Highway_Cone.fbx",
            $"{ModelsPath}/Environment/Highway_CanyonRock.fbx",
            $"{ModelsPath}/Environment/Coast_PalmTree.fbx",
            $"{ModelsPath}/Environment/Coast_Umbrella.fbx",
            $"{ModelsPath}/Environment/Coast_LifeguardTower.fbx",
            $"{ModelsPath}/Environment/Volcano_Spire.fbx",
            $"{ModelsPath}/Environment/Volcano_Brazier.fbx",
            $"{ModelsPath}/Environment/Volcano_Arch.fbx",
            $"{ModelsPath}/Player/Hero_Head.fbx",
            $"{ModelsPath}/Player/Hero_Chest.fbx",
            $"{ModelsPath}/Enemies/Goblin_Head.fbx",
            $"{ModelsPath}/Enemies/Goblin_Chest.fbx",
            $"{ModelsPath}/Enemies/Goblin_Weapon.fbx",
            $"{ModelsPath}/Enemies/Orc_Head.fbx",
            $"{ModelsPath}/Enemies/Orc_Chest.fbx",
            $"{ModelsPath}/Enemies/Orc_Weapon.fbx",
            $"{ModelsPath}/Enemies/Golem_Head.fbx",
            $"{ModelsPath}/Enemies/Golem_Chest.fbx",
            $"{ModelsPath}/Enemies/Boss_Head.fbx",
            $"{ModelsPath}/Enemies/Boss_Chest.fbx",
            $"{ModelsPath}/Enemies/Boss_Weapon.fbx",
            $"{ModelsPath}/Enemies/MiniBoss_Head.fbx",
            $"{ModelsPath}/Enemies/MiniBoss_Chest.fbx",
            $"{ModelsPath}/Enemies/MiniBoss_Weapon.fbx",
            $"{ModelsPath}/Enemies/BossCrown.fbx"
        };
        foreach (var p in propFbxs)
        {
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp != null)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                imp.SaveAndReimport();
            }
        }

        string[] charFbxs =
        {
            $"{ModelsPath}/Characters/Hero_Full.fbx",
            $"{ModelsPath}/Characters/Goblin_Full.fbx",
            $"{ModelsPath}/Characters/Orc_Full.fbx",
            $"{ModelsPath}/Characters/Golem_Full.fbx",
            $"{ModelsPath}/Characters/MiniBoss_Full.fbx",
            $"{ModelsPath}/Characters/Boss_Full.fbx"
        };
        foreach (var cf in charFbxs)
        {
            var imp = AssetImporter.GetAtPath(cf) as ModelImporter;
            if (imp != null)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                imp.SaveAndReimport();
            }
        }
    }

    private static Avatar LoadAvatar(string fbxPath)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is Avatar av) return av;
        }
        return null;
    }

    private static void ConfigureFBX(string path, bool hasClips, bool loop, Avatar sourceAvatar)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;

        importer.animationType = ModelImporterAnimationType.Human;
        if (sourceAvatar != null)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
        }
        else
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        if (hasClips)
        {
            // Всегда берём defaultClipAnimations, чтобы не застревали старые lastFrame: 250 из .meta
            var clips = importer.defaultClipAnimations;

            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = loop;
                clips[i].lockRootRotation = true;
                clips[i].lockRootHeightY = true;
                clips[i].lockRootPositionXZ = true;
                clips[i].keepOriginalOrientation = true;
                clips[i].keepOriginalPositionY = true;
                clips[i].keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
        }

        importer.SaveAndReimport();
    }

    private static AnimatorController CreateAnimatorController()
    {
        string path = $"{AnimPath}/CharacterAnimator.controller";
        if (File.Exists(path))
            AssetDatabase.DeleteAsset(path);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        var root = controller.layers[0].stateMachine;

        var idleState = root.AddState("Idle");
        var runState = root.AddState("Run");
        var deathState = root.AddState("Death");
        root.defaultState = idleState;

        idleState.motion = LoadClip($"{ModelsPath}/Animations/Mixamo/Idle.fbx");
        runState.motion = LoadClip($"{ModelsPath}/Animations/Mixamo/Run_Smooth.fbx");
        deathState.motion = LoadClip($"{ModelsPath}/Animations/Mixamo/Death.fbx");

        var toRun = idleState.AddTransition(runState);
        toRun.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        toRun.hasExitTime = false;
        toRun.duration = 0.1f;

        var toIdle = runState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.1f;

        var toDeath = root.AddAnyStateTransition(deathState);
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "IsDead");
        toDeath.hasExitTime = false;
        toDeath.duration = 0.1f;
        toDeath.canTransitionToSelf = false;

        return controller;
    }

    private static AnimatorController CreateHeroAnimatorController()
    {
        string path = $"{AnimPath}/HeroAnimator.controller";
        if (File.Exists(path))
            AssetDatabase.DeleteAsset(path);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        var root = controller.layers[0].stateMachine;

        var idleState = root.AddState("Idle");
        idleState.motion = LoadClip($"{ModelsPath}/Animations/Hero/Hero_Idle.fbx")
                        ?? LoadClip($"{ModelsPath}/Animations/Mixamo/Idle.fbx");
        root.defaultState = idleState;

        var moveState = controller.CreateBlendTreeInController("CombatMove", out BlendTree moveTree, 0);
        moveTree.blendType = BlendTreeType.Simple1D;
        moveTree.blendParameter = "MoveX";
        moveTree.useAutomaticThresholds = false;

        var leftClip  = LoadClip($"{ModelsPath}/Animations/Hero/Hero_StrafeLeft.fbx")  ?? LoadClip($"{ModelsPath}/Animations/Mixamo/Run_Smooth.fbx");
        var fwdClip   = LoadClip($"{ModelsPath}/Animations/Hero/Hero_RunFwd.fbx")      ?? LoadClip($"{ModelsPath}/Animations/Mixamo/Run_Smooth.fbx");
        var rightClip = LoadClip($"{ModelsPath}/Animations/Hero/Hero_StrafeRight.fbx") ?? LoadClip($"{ModelsPath}/Animations/Mixamo/Run_Smooth.fbx");

        if (leftClip != null)  moveTree.AddChild(leftClip, -1f);
        if (fwdClip != null)   moveTree.AddChild(fwdClip, 0f);
        if (rightClip != null) moveTree.AddChild(rightClip, 1f);

        var deathState = root.AddState("Death");
        deathState.motion = LoadClip($"{ModelsPath}/Animations/Mixamo/Death.fbx");

        var toMove = idleState.AddTransition(moveState);
        toMove.AddCondition(AnimatorConditionMode.Greater, 0.08f, "MoveSpeed");
        toMove.hasExitTime = false;
        toMove.duration = 0.08f;

        var toIdle = moveState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.05f, "MoveSpeed");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.12f;

        var toDeath = root.AddAnyStateTransition(deathState);
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "IsDead");
        toDeath.hasExitTime = false;
        toDeath.duration = 0.1f;
        toDeath.canTransitionToSelf = false;

        return controller;
    }

    private static AnimationClip LoadClip(string fbxPath)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }

    private static Sprite SaveUISprite(string name, int size, Vector4 border, System.Func<int, int, Color> pixelFunc)
    {
        string path = $"{UITexPath}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixelFunc(x, y));
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static float RoundedRectSDF(float x, float y, float halfW, float halfH, float r)
    {
        float dx = Mathf.Max(Mathf.Abs(x) - (halfW - r), 0f);
        float dy = Mathf.Max(Mathf.Abs(y) - (halfH - r), 0f);
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    private static void CreateUISprites()
    {
        // 1. Закруглённая панель (9-slice) с мягким контуром
        _uiPanelSprite = SaveUISprite("UI_Panel", 128, new Vector4(28, 28, 28, 28), (x, y) =>
        {
            float d = RoundedRectSDF(x - 63.5f, y - 63.5f, 61.5f, 61.5f, 22f);
            float alpha = Mathf.Clamp01(1f - d);
            bool rim = d > -3.2f && d <= 0.5f;
            float topGrad = Mathf.Lerp(0.90f, 1.08f, y / 127f);
            Color c = rim ? new Color(1f, 1f, 1f, alpha * 0.85f) : new Color(topGrad, topGrad, topGrad, alpha);
            return c;
        });

        // 2. Глянцевая закруглённая кнопка-пилюля (9-slice) с бликом сверху и тенью снизу
        _uiButtonSprite = SaveUISprite("UI_Button", 128, new Vector4(32, 32, 32, 32), (x, y) =>
        {
            float d = RoundedRectSDF(x - 63.5f, y - 63.5f, 61.5f, 61.5f, 26f);
            float alpha = Mathf.Clamp01(1f - d);
            float t = y / 127f;
            float shade = (t < 0.14f) ? 0.72f : ((t > 0.78f && d < -3f) ? 1.15f : Mathf.Lerp(0.88f, 1.05f, t));
            bool rim = d > -2.5f && d <= 0.5f;
            if (rim) shade = 1.18f;
            return new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), alpha);
        });

        // 3. Иконка Сердца
        _uiHeartSprite = SaveUISprite("UI_Heart", 64, Vector4.zero, (x, y) =>
        {
            float px = (x - 31.5f) / 22f;
            float py = (y - 29f) / 22f;
            float v = Mathf.Pow(px * px + py * py - 0.65f, 3f) - px * px * py * py * py * 1.1f;
            float alpha = Mathf.Clamp01(-v * 6f);
            float shine = (px < -0.1f && py > 0.15f) ? 1.15f : Mathf.Lerp(0.82f, 1.02f, y / 63f);
            return new Color(shine, shine, shine, alpha);
        });

        // 4. Иконка Щита
        _uiShieldSprite = SaveUISprite("UI_Shield", 64, Vector4.zero, (x, y) =>
        {
            float px = Mathf.Abs(x - 31.5f) / 24f;
            float py = (y - 31.5f) / 26f;
            float w = py > 0f ? 0.92f : Mathf.Max(0f, 0.92f * (1f + py * 0.95f));
            bool inside = px <= w && py <= 0.85f && py >= -0.95f;
            float border = Mathf.Abs(px - w) < 0.12f || py > 0.72f ? 1.2f : 0.92f;
            return new Color(border, border, border, inside ? 1f : 0f);
        });

        // 5. Иконка Монеты
        _uiCoinSprite = SaveUISprite("UI_Coin", 64, Vector4.zero, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
            float alpha = Mathf.Clamp01((27f - r) * 0.9f);
            bool ring = r > 17f && r < 21f;
            float shade = ring ? 0.82f : Mathf.Lerp(0.88f, 1.12f, y / 63f);
            return new Color(shade, shade * 0.95f, shade * 0.7f, alpha);
        });

        // 6. Тонкий скруглённый HP-бар (64x64, border = 10px -> не ломается при малом размере)
        _uiHPBarSprite = SaveUISprite("UI_HPBar", 64, new Vector4(10, 10, 10, 10), (x, y) =>
        {
            float d = RoundedRectSDF(x - 31.5f, y - 31.5f, 30f, 30f, 9f);
            float alpha = Mathf.Clamp01(1f - d);
            float t = y / 63f;
            float grad = Mathf.Lerp(0.86f, 1.10f, t);
            return new Color(Mathf.Min(1f, grad), Mathf.Min(1f, grad), Mathf.Min(1f, grad), alpha);
        });
    }

    private static Material EnsureVFXResourceMaterial()
    {
        string path = "Assets/Resources/Mat_VFX.mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }
        mat.color = Color.white;
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor"))
            mat.SetColor("_EmissionColor", Color.white * 1.6f);
        EditorUtility.SetDirty(mat);

        string laserPath = "Assets/Resources/Mat_LaserBeam.mat";
        Shader laserShader = Shader.Find("Custom/AutoShooter Laser");
        if (laserShader == null) laserShader = shader;
        var laserMat = AssetDatabase.LoadAssetAtPath<Material>(laserPath);
        if (laserMat == null)
        {
            laserMat = new Material(laserShader);
            AssetDatabase.CreateAsset(laserMat, laserPath);
        }
        else if (laserMat.shader != laserShader && laserShader != null)
        {
            laserMat.shader = laserShader;
        }
        laserMat.color = Color.white;
        if (laserMat.HasProperty("_BaseColor")) laserMat.SetColor("_BaseColor", Color.white);
        if (laserMat.HasProperty("_EmissionColor")) laserMat.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.12f) * 2.2f);
        EditorUtility.SetDirty(laserMat);

        return mat;
    }

    private static Material CreateShaderMaterial(string name, string shaderName)
    {
        string path = $"{MatPath}/{name}.mat";
        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static string SanitizeAssetName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "Mat";
        raw = raw.Replace(" (Instance)", "");
        foreach (char c in Path.GetInvalidFileNameChars())
            raw = raw.Replace(c, '_');
        return raw.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
    }

    private static void UpgradeHierarchyMaterials(
        GameObject root, string categoryTag, Color rimColor,
        float rimPower = 3.2f, float rimStrength = 0.62f, Color? shadowTint = null)
    {
        if (root == null) return;
        Shader toonShader = Shader.Find("Custom/AutoShooter ToonLit");
        if (toonShader == null) return;

        Color stColor = shadowTint ?? new Color(0.46f, 0.48f, 0.62f, 1f);
        var cache = new System.Collections.Generic.Dictionary<Material, Material>();

        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponentInParent<EnemyHPBar>(true) != null) continue;

            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (src == null) continue;

                if (cache.TryGetValue(src, out var mapped))
                {
                    mats[i] = mapped;
                    changed = true;
                    continue;
                }

                Color baseCol = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
                Texture baseTex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
                Vector2 texScale = src.HasProperty("_BaseMap") ? src.GetTextureScale("_BaseMap") : Vector2.one;
                Vector2 texOffset = src.HasProperty("_BaseMap") ? src.GetTextureOffset("_BaseMap") : Vector2.zero;
                float smooth = src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness") : 0.35f;
                float metal = src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0f;
                Color emis = Color.black;
                if (src.HasProperty("_EmissionColor") && src.IsKeywordEnabled("_EMISSION"))
                    emis = src.GetColor("_EmissionColor");
                else if (src.HasProperty("_EmissionColor"))
                {
                    Color rawE = src.GetColor("_EmissionColor");
                    if (rawE.maxColorComponent > 0.05f) emis = rawE;
                }

                string safeName = SanitizeAssetName(src.name);
                string dstPath = $"{MatPath}/Toon/{categoryTag}_{safeName}.mat";
                var dst = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
                if (dst == null)
                {
                    dst = new Material(toonShader);
                    AssetDatabase.CreateAsset(dst, dstPath);
                }
                else if (dst.shader != toonShader)
                {
                    dst.shader = toonShader;
                }

                dst.SetColor("_BaseColor", baseCol);
                dst.color = baseCol;
                if (baseTex != null)
                {
                    dst.SetTexture("_BaseMap", baseTex);
                    dst.SetTextureScale("_BaseMap", texScale);
                    dst.SetTextureOffset("_BaseMap", texOffset);
                }
                if (categoryTag.StartsWith("Env_") && metal < 0.25f)
                    smooth = Mathf.Min(smooth, 0.22f);
                dst.SetFloat("_Smoothness", smooth);
                dst.SetFloat("_Metallic", metal);
                dst.SetColor("_EmissionColor", emis);
                dst.SetColor("_ShadowTint", stColor);
                if (dst.HasProperty("_WarmSunTint")) dst.SetColor("_WarmSunTint", new Color(1.01f, 0.98f, 0.93f, 1f));
                if (dst.HasProperty("_DetailStrength")) dst.SetFloat("_DetailStrength", categoryTag.StartsWith("Env_") ? 0.05f : 0.02f);
                dst.SetColor("_RimColor", rimColor);
                dst.SetFloat("_RimPower", rimPower);
                dst.SetFloat("_RimStrength", rimStrength);
                dst.SetFloat("_HitFlash", 0f);
                EditorUtility.SetDirty(dst);

                cache[src] = dst;
                mats[i] = dst;
                changed = true;
            }
            if (changed)
                r.sharedMaterials = mats;
        }
    }

    private static Texture2D CreateProceduralTexture(string name, int size, System.Func<int, int, Color> pixelFunc)
    {
        string path = $"{TexPath}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixelFunc(x, y));
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material CreateLitMaterial(string name, Color color, float smoothness = 0.35f, Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
    {
        string path = $"{MatPath}/{name}.mat";
        Shader shader = Shader.Find("Custom/AutoShooter ToonLit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader && shader != null)
        {
            mat.shader = shader;
        }

        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.05f);
        if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.85f, 0.93f, 1.0f));
        if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", new Color(0.62f, 0.62f, 0.72f));
        if (mat.HasProperty("_WarmSunTint")) mat.SetColor("_WarmSunTint", new Color(1.01f, 0.98f, 0.93f));
        if (mat.HasProperty("_DetailStrength")) mat.SetFloat("_DetailStrength", 0.045f);
        if (tex != null)
        {
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (tiling.HasValue)
            {
                mat.mainTextureScale = tiling.Value;
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
            }
        }
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateEnemyHPBarPrefab()
    {
        var canvasGo = new GameObject("EnemyHPBar");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(210f, 40f);
        rt.localScale = Vector3.one * 0.0085f;

        var bg = new GameObject("BG");
        bg.transform.SetParent(canvasGo.transform, false);
        var bgRt = bg.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.05f, 0.07f, 0.11f, 0.94f);
        if (_uiHPBarSprite != null) { bgImg.sprite = _uiHPBarSprite; bgImg.type = Image.Type.Sliced; }

        var sliderGo = new GameObject("Slider");
        sliderGo.transform.SetParent(canvasGo.transform, false);
        var sRt = sliderGo.AddComponent<RectTransform>();
        sRt.anchorMin = Vector2.zero;
        sRt.anchorMax = Vector2.one;
        sRt.offsetMin = new Vector2(5f, 5f);
        sRt.offsetMax = new Vector2(-5f, -5f);
        sliderGo.AddComponent<RectMask2D>();
        var slider = sliderGo.AddComponent<Slider>();
        slider.interactable = false;

        var fill = new GameObject("Fill");
        fill.transform.SetParent(sliderGo.transform, false);
        var fRt = fill.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.sizeDelta = Vector2.zero;
        var fImg = fill.AddComponent<Image>();
        fImg.color = new Color(0.18f, 0.80f, 0.36f);
        slider.fillRect = fRt;

        var hpTextGo = new GameObject("HPText");
        hpTextGo.transform.SetParent(canvasGo.transform, false);
        var tRt = hpTextGo.AddComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.sizeDelta = Vector2.zero;
        var hpTmp = hpTextGo.AddComponent<TextMeshProUGUI>();
        hpTmp.text = "";
        hpTmp.fontSize = 24f;
        hpTmp.fontStyle = FontStyles.Bold;
        hpTmp.alignment = TextAlignmentOptions.Center;
        hpTmp.color = Color.white;

        var barComp = canvasGo.AddComponent<EnemyHPBar>();
        barComp.slider = slider;
        barComp.hpText = hpTmp;

        string path = $"{PrefabPath}/EnemyHPBar.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, path);
        Object.DestroyImmediate(canvasGo);
        return prefab;
    }

    private static GameObject CreateBulletPrefab()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Bullet";
        go.transform.localScale = new Vector3(0.14f, 0.14f, 0.75f);

        var col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.65f;

        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var bulletMat = CreateLitMaterial("Mat_Bullet", new Color(1f, 0.85f, 0.25f), 0.8f, null, null, new Color(1.6f, 0.95f, 0.20f));
        var trailMat = Resources.Load<Material>("Mat_LaserBeam") ?? bulletMat;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = bulletMat;

        // Светящийся след пули (TrailRenderer на аддитивном HDR шейдере)
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.12f;
        trail.startWidth = 0.15f;
        trail.endWidth = 0.01f;
        trail.sharedMaterial = trailMat;
        trail.startColor = new Color(1f, 0.72f, 0.18f, 0.95f);
        trail.endColor = new Color(1f, 0.4f, 0.1f, 0f);

        go.AddComponent<Bullet>();

        string path = $"{PrefabPath}/Bullet.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void AttachRifleAndFirePoint(
        Transform parent, string fpName, Animator anim,
        out Transform firePoint, out HeroRigController rigCtrl)
    {
        var socketGo = new GameObject("WeaponSocket");
        socketGo.transform.SetParent(parent, false);
        socketGo.transform.localPosition = new Vector3(0.15f, 1.30f, 0.34f);

        string[] weaponFbxs =
        {
            $"{ModelsPath}/Weapons/AssaultRifle.fbx",
            $"{ModelsPath}/Weapons/LaserRifle.fbx",
            $"{ModelsPath}/Weapons/MachineGun.fbx",
            $"{ModelsPath}/Weapons/RocketLauncher.fbx"
        };
        var weaponModels = new GameObject[4];
        for (int i = 0; i < weaponFbxs.Length; i++)
        {
            var weaponAsset = AssetDatabase.LoadAssetAtPath<GameObject>(weaponFbxs[i]);
            if (weaponAsset == null) continue;
            var wGo = (GameObject)PrefabUtility.InstantiatePrefab(weaponAsset);
            wGo.name = $"WeaponModel_{i}";
            wGo.transform.SetParent(socketGo.transform, false);
            wGo.transform.localPosition = Vector3.zero;
            wGo.transform.localRotation = Quaternion.identity;
            wGo.transform.localScale = Vector3.one * 1.35f;
            wGo.SetActive(i == 0);
            weaponModels[i] = wGo;
        }

        firePoint = new GameObject(fpName).transform;
        firePoint.SetParent(parent, false);
        firePoint.localPosition = new Vector3(0.15f, 1.34f, 1.15f);

        rigCtrl = GetOrAdd<HeroRigController>(parent.gameObject);
        rigCtrl.animator = anim;
        rigCtrl.weaponSocket = socketGo.transform;
        rigCtrl.weaponModels = weaponModels;
        rigCtrl.firePoint = firePoint;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var comp = go.GetComponent<T>();
        return comp != null ? comp : go.AddComponent<T>();
    }

    private static Transform FindBoneRecursive(Transform root, string boneName)
    {
        if (root.name == boneName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindBoneRecursive(root.GetChild(i), boneName);
            if (found != null) return found;
        }
        return null;
    }

    private static void AttachGearToBone(
        GameObject modelRoot, string boneName, string fbxRelPath,
        Vector3 localPosition, Vector3 localForward, Vector3 localUp)
    {
        if (string.IsNullOrEmpty(fbxRelPath)) return;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/{fbxRelPath}");
        if (asset == null) return;

        Transform bone = FindBoneRecursive(modelRoot.transform, boneName);
        if (bone == null) return;

        var gear = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        // Крепим строго в локальных координатах кости RightHand (внутри сжатого кулака, а не на запястье)
        gear.transform.SetParent(bone, false);
        gear.transform.localPosition = localPosition;
        gear.transform.localRotation = Quaternion.LookRotation(localForward.normalized, localUp.normalized);
        gear.transform.localScale = Vector3.one;
    }

    private static GameObject CreatePlayerPrefab(AnimatorController controller, GameObject bulletPrefab)
    {
        var root = new GameObject("Player");
        root.tag = "Player";

        const float playerScale = 0.62f;
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/Characters/Hero_Full.fbx");
        if (modelAsset == null)
            modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/Animations/Mixamo/Idle.fbx");

        Animator heroAnim = null;
        if (modelAsset != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * playerScale;

            heroAnim = GetOrAdd<Animator>(model);
            heroAnim.runtimeAnimatorController = controller;
            heroAnim.applyRootMotion = false;
            GetOrAdd<CharacterAnimator>(model);
        }

        AttachRifleAndFirePoint(root.transform, "FirePoint", heroAnim, out Transform firePoint, out _);

        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.1f, 0f);
        col.height = 2.2f;
        col.radius = 0.65f;

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // PlayerController сам добавляет PlayerShooter и PlayerHealth через [RequireComponent] — не дублируем!
        root.AddComponent<PlayerController>();
        var shooter = GetOrAdd<PlayerShooter>(root);
        GetOrAdd<PlayerHealth>(root);

        // 4 визуальных бойца отряда с винтовками
        Vector3[] squadOffsets =
        {
            new Vector3(-1.05f, 0f, -0.35f),
            new Vector3( 1.05f, 0f, -0.35f),
            new Vector3(-0.55f, 0f, -1.35f),
            new Vector3( 0.55f, 0f, -1.35f)
        };

        var squadList = new GameObject[squadOffsets.Length];
        var extraPoints = new Transform[squadOffsets.Length];

        for (int i = 0; i < squadOffsets.Length; i++)
        {
            var member = new GameObject($"SquadMember_{i + 1}");
            member.transform.SetParent(root.transform, false);
            member.transform.localPosition = squadOffsets[i];

            Animator mAnim = null;
            if (modelAsset != null)
            {
                var mModel = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                mModel.transform.SetParent(member.transform, false);
                mModel.transform.localPosition = Vector3.zero;
                mModel.transform.localRotation = Quaternion.identity;
                mModel.transform.localScale = Vector3.one * playerScale;

                mAnim = GetOrAdd<Animator>(mModel);
                mAnim.runtimeAnimatorController = controller;
                mAnim.applyRootMotion = false;
                GetOrAdd<CharacterAnimator>(mModel);
            }

            AttachRifleAndFirePoint(member.transform, $"FirePoint_{i + 1}", mAnim, out Transform fp, out _);

            member.SetActive(false);
            squadList[i] = member;
            extraPoints[i] = fp;
        }

        shooter.bulletPrefab = bulletPrefab;
        shooter.firePoint = firePoint;
        shooter.squadMembers = squadList;
        shooter.extraFirePoints = extraPoints;

        UpgradeHierarchyMaterials(root, "Hero", new Color(0.28f, 0.88f, 1.0f), 3.0f, 0.72f, new Color(0.42f, 0.48f, 0.66f));

        // 3D-купол энергетического щита на шейдере Custom/AutoShooter EnergyShield
        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "ShieldDome";
        dome.transform.SetParent(root.transform, false);
        dome.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        dome.transform.localScale = Vector3.one * 2.0f;
        Object.DestroyImmediate(dome.GetComponent<Collider>());
        var domeMat = CreateShaderMaterial("Mat_ShieldDome", "Custom/AutoShooter EnergyShield");
        var domeMr = dome.GetComponent<MeshRenderer>();
        if (domeMr != null)
        {
            domeMr.sharedMaterial = domeMat;
            domeMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            domeMr.receiveShadows = false;
        }
        dome.SetActive(false);
        GetOrAdd<PlayerHealth>(root).shieldDome = dome;

        string path = $"{PrefabPath}/Player.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateEnemyPrefab<T>(
        string name, AnimatorController controller, GameObject hpBarPrefab, float scale,
        string charModelPath, string weaponPath) where T : EnemyBase
    {
        var root = new GameObject(name);
        root.tag = "Enemy";

        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/{charModelPath}");
        if (modelAsset == null)
            modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/Animations/Mixamo/Idle.fbx");

        if (modelAsset != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * scale;

            var anim = GetOrAdd<Animator>(model);
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            GetOrAdd<CharacterAnimator>(model);

            AttachGearToBone(
                model, "RightHand", weaponPath,
                new Vector3(0.0140f, 0.1013f, -0.0356f),
                new Vector3(-0.1775f, 0.9680f, -0.1776f),
                new Vector3(0.9840f, 0.1777f, -0.0150f));
        }

        Color enemyRim = new Color(1.0f, 0.56f, 0.20f);
        if (name.Contains("Golem")) enemyRim = new Color(0.35f, 0.90f, 1.0f);
        else if (name.Contains("MiniBoss")) enemyRim = new Color(0.95f, 0.26f, 1.0f);
        else if (name.Contains("Boss")) enemyRim = new Color(1.0f, 0.25f, 0.12f);
        UpgradeHierarchyMaterials(root, name, enemyRim, 2.9f, 0.68f, new Color(0.42f, 0.40f, 0.54f));

        if (hpBarPrefab != null)
        {
            var bar = (GameObject)PrefabUtility.InstantiatePrefab(hpBarPrefab);
            bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0f, 3.95f * scale, 0f);
        }

        var col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, 1.8f * scale, 0f);
        col.height = 3.6f * scale;
        col.radius = 0.8f * scale;

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        root.AddComponent<T>();

        string path = $"{PrefabPath}/Enemies/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateBuffPrefab<T>(string name, string labelText, Color color, string modelFbx = null) where T : BuffBase
    {
        var root = new GameObject(name);

        // Используем уникальную 3D-модель бафа, если указана; иначе — ящик-крейт
        string fbxPath = !string.IsNullOrEmpty(modelFbx) ? $"{ModelsPath}/{modelFbx}" : $"{ModelsPath}/Buffs/BuffCrate.fbx";
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (modelAsset != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * 1.15f;
        }
        else
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(root.transform, false);
            cube.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            cube.GetComponent<Renderer>().sharedMaterial = CreateLitMaterial($"Mat_{name}", color);
            Object.DestroyImmediate(cube.GetComponent<Collider>());
        }

        UpgradeHierarchyMaterials(root, name, color, 2.4f, 0.88f, new Color(0.55f, 0.55f, 0.72f));

        // Подпись над моделью бафа (компактный размер, чтобы не обрезалась у краёв экрана)
        var labelObj = new GameObject("Label");
        labelObj.transform.SetParent(root.transform, false);
        labelObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        labelObj.AddComponent<Billboard>();
        var tmp = labelObj.AddComponent<TextMeshPro>();
        tmp.text = labelText;
        tmp.fontSize = 2.6f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;

        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, 0.55f, 0f);
        col.size = new Vector3(1.1f, 1.1f, 1.1f);

        root.AddComponent<T>();

        string path = $"{PrefabPath}/Buffs/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void BuildGameScene(
        GameObject playerPrefab,
        GameObject goblin, GameObject orc, GameObject golem, GameObject boss, GameObject miniBoss,
        GameObject bDmg, GameObject bFire, GameObject bExtra, GameObject bShield, GameObject bMag, GameObject bExp)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 11.4f, -12.6f);
            cam.transform.rotation = Quaternion.Euler(36f, 0f, 0f);
            cam.fieldOfView = 52f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.80f, 0.96f);
            cam.gameObject.AddComponent<CameraShake>();

            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
        }

        // Пост-процессинг (Neutral Tonemapping + тёплый ColorAdjustments + мягкий Bloom и лёгкая Vignette)
        var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (volProfile != null)
        {
            if (volProfile.TryGet(out Tonemapping tm))
            {
                tm.active = true;
                tm.mode.overrideState = true;
                tm.mode.value = TonemappingMode.Neutral;
            }
            if (volProfile.TryGet(out Bloom bl))
            {
                bl.active = true;
                bl.threshold.overrideState = true; bl.threshold.value = 1.15f;
                bl.intensity.overrideState = true; bl.intensity.value = 0.34f;
                bl.scatter.overrideState = true; bl.scatter.value = 0.62f;
            }
            if (volProfile.TryGet(out Vignette vg))
            {
                vg.active = true;
                vg.intensity.overrideState = true; vg.intensity.value = 0.14f;
            }
            volProfile.components.RemoveAll(c => c == null);
            if (!volProfile.TryGet(out ColorAdjustments ca))
            {
                ca = volProfile.Add<ColorAdjustments>(true);
            }
            if (!AssetDatabase.Contains(ca))
            {
                AssetDatabase.AddObjectToAsset(ca, volProfile);
            }
            ca.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            ca.active = true;
            ca.postExposure.overrideState = true; ca.postExposure.value = 0.0f;
            ca.contrast.overrideState = true; ca.contrast.value = 10f;
            ca.saturation.overrideState = true; ca.saturation.value = 11f;
            ca.colorFilter.overrideState = true; ca.colorFilter.value = new Color(1.0f, 0.985f, 0.955f);
            EditorUtility.SetDirty(ca);
            EditorUtility.SetDirty(volProfile);
            AssetDatabase.SaveAssets();

            var volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volProfile;
        }

        // Тёплое сбалансированное дневное освещение + дымка на горизонте
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.80f, 0.90f, 1.0f);
        RenderSettings.ambientEquatorColor = new Color(0.86f, 0.84f, 0.82f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.39f, 0.36f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.76f, 0.89f, 0.98f);
        RenderSettings.fogStartDistance = 36f;
        RenderSettings.fogEndDistance = 82f;

        var lightObj = Object.FindAnyObjectByType<Light>();
        if (lightObj != null)
        {
            lightObj.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            lightObj.intensity = 1.12f;
            lightObj.color = new Color(1.0f, 0.94f, 0.84f);
            lightObj.shadows = LightShadows.Soft;
            lightObj.shadowStrength = 0.52f;
            lightObj.shadowBias = 0.04f;
            lightObj.shadowNormalBias = 0.25f;
        }

        // Заполняющий тёпло-небесный свет с обратной стороны (убирает мрачные тени без пересвета)
        var fillGo = new GameObject("FillLight");
        var fillLight = fillGo.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.shadows = LightShadows.None;
        fillLight.transform.rotation = Quaternion.Euler(28f, 148f, 0f);
        fillLight.color = new Color(0.86f, 0.92f, 1.0f);
        fillLight.intensity = 0.30f;

        // Атмосферный купол неба на горизонте (градиент + солнце + плывущие облака)
        var skyMat = CreateShaderMaterial("Mat_SkyDome", "Custom/AutoShooter SkyDome");
        var skyDome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        skyDome.name = "SkyDome";
        skyDome.transform.position = new Vector3(0f, -6f, 28f);
        skyDome.transform.localScale = new Vector3(195f, 125f, 195f);
        Object.DestroyImmediate(skyDome.GetComponent<Collider>());
        var skyMr = skyDome.GetComponent<MeshRenderer>();
        if (skyMr != null)
        {
            skyMr.sharedMaterial = skyMat;
            skyMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skyMr.receiveShadows = false;
        }

        var biomes = BuildAllBiomes(lightObj);

        var playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        playerObj.transform.position = new Vector3(0f, 0f, -3.7f);

        new GameObject("GameManager").AddComponent<GameManager>();
        new GameObject("AudioManager").AddComponent<AudioManager>();
        new GameObject("YandexSDK").AddComponent<YandexSDK>();

        var weaponMgr = new GameObject("WeaponManager").AddComponent<WeaponManager>();

        var wmObj = new GameObject("WaveManager");
        var wm = wmObj.AddComponent<WaveManager>();
        var bs = wmObj.AddComponent<BuffSpawner>();
        var bm = wmObj.AddComponent<BiomeManager>();
        bm.biomes = biomes;
        bm.mainLight = lightObj;
        bm.fillLight = fillLight;
        bm.skyDomeMaterial = skyMat;

        wm.goblinPrefab = goblin;
        wm.orcPrefab = orc;
        wm.golemPrefab = golem;
        wm.bossPrefab = boss;
        wm.miniBossPrefab = miniBoss;
        wm.buffSpawner = bs;

        bs.buffDamagePrefab = bDmg;
        bs.buffFireRatePrefab = bFire;
        bs.buffExtraShooterPrefab = bExtra;
        bs.buffShieldPrefab = bShield;
        bs.buffMagnetPrefab = bMag;
        bs.buffExplosionPrefab = bExp;

        CreateUI(weaponMgr);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    private static void SpawnProp(string fbxRelPath, Transform parent, Vector3 pos, float rotY, float scale = 1f, float rotZ = 0f)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/{fbxRelPath}");
        if (asset == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, rotZ);
        go.transform.localScale = Vector3.one * scale;
        UpgradeHierarchyMaterials(go, "Env_" + Path.GetFileNameWithoutExtension(fbxRelPath), new Color(0.85f, 0.92f, 1f), 4.2f, 0.05f, new Color(0.58f, 0.60f, 0.70f));
    }

    private static GameObject CreateDecorCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        return go;
    }

    private static void BuildBiomeBaseTrack(Transform parent, Material matRoad, Material matSide, Material matCurb, Material matOuter = null, float sideWidth = 26f, float outerY = -0.02f)
    {
        CreateDecorCube(parent, "Road", new Vector3(0f, -0.05f, 35f), new Vector3(11.5f, 0.1f, 106f), matRoad, true);
        float sideCenterX = 5.75f + sideWidth * 0.5f;
        foreach (float side in new[] { -1f, 1f })
        {
            string sfx = side < 0 ? "L" : "R";
            CreateDecorCube(parent, $"Side_{sfx}", new Vector3(side * sideCenterX, 0.02f, 35f), new Vector3(sideWidth, 0.16f, 106f), matSide);
            CreateDecorCube(parent, $"Curb_{sfx}", new Vector3(side * 5.9f, 0.08f, 35f), new Vector3(0.35f, 0.22f, 106f), matCurb);
            if (matOuter != null)
            {
                float outerWidth = 30f;
                float outerCenterX = 5.75f + sideWidth + outerWidth * 0.5f;
                CreateDecorCube(parent, $"Outer_{sfx}", new Vector3(side * outerCenterX, outerY, 35f), new Vector3(outerWidth, 0.12f, 106f), matOuter);
            }
        }
    }

    private static void BuildRoadDashes(Transform parent, Material matDash, Material matGrate = null, float[] crosswalkZs = null)
    {
        int dashIdx = 0;
        for (float z = -10f; z <= 82f; z += 4.5f)
        {
            bool nearCrosswalk = false;
            bool nearCrosswalkGrate = false;
            if (crosswalkZs != null)
            {
                for (int i = 0; i < crosswalkZs.Length; i++)
                {
                    if (Mathf.Abs(z - crosswalkZs[i]) < 3.1f) nearCrosswalk = true;
                    if (Mathf.Abs((z + 1.5f) - crosswalkZs[i]) < 2.6f) nearCrosswalkGrate = true;
                }
            }

            if (!nearCrosswalk)
            {
                foreach (float lx in new[] { -1.9f, 1.9f })
                    CreateDecorCube(parent, "LaneDash", new Vector3(lx, 0.01f, z), new Vector3(0.18f, 0.02f, 2.0f), matDash);
            }

            if (matGrate != null && dashIdx % 3 == 1 && !nearCrosswalkGrate)
                CreateDecorCube(parent, "RoadGrate", new Vector3((dashIdx % 2 == 0) ? 3.2f : -3.4f, 0.01f, z + 1.5f), new Vector3(1.1f, 0.02f, 0.9f), matGrate);

            dashIdx++;
        }
    }

    private static BiomeData[] BuildAllBiomes(Light mainLight)
    {
        return new[]
        {
            BuildCityBiome(true),
            BuildForestBiome(false),
            BuildHighwayBiome(false),
            BuildCoastBiome(false),
            BuildVolcanoBiome(false)
        };
    }

    private static BiomeData BuildCityBiome(bool active)
    {
        var env = new GameObject("Biome_0_City");
        env.SetActive(active);

        var asphaltTex = CreateProceduralTexture("Tex_Asphalt", 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.14f;
            float laneShade = (Mathf.Abs(x - 42) < 8 || Mathf.Abs(x - 86) < 8) ? -0.05f : 0f;
            float v = Mathf.Clamp01(0.88f + n + laneShade);
            return new Color(v, v, v, 1f);
        });
        var sidewalkTex = CreateProceduralTexture("Tex_Sidewalk", 128, (x, y) =>
        {
            bool grout = (x % 32 < 2) || (y % 32 < 2);
            float n = Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.06f;
            float v = grout ? 0.80f : (0.94f + n);
            return new Color(v, v, v, 1f);
        });

        var matAsphalt = CreateLitMaterial("Mat_Asphalt", new Color(0.24f, 0.27f, 0.32f), 0.16f, asphaltTex, new Vector2(2f, 18f));
        var matSidewalk = CreateLitMaterial("Mat_Sidewalk", new Color(0.68f, 0.66f, 0.62f), 0.18f, sidewalkTex, new Vector2(6f, 36f));
        var matCurb = CreateLitMaterial("Mat_Curb", new Color(0.90f, 0.72f, 0.20f), 0.24f);
        var matLane = CreateLitMaterial("Mat_Lane", new Color(0.90f, 0.88f, 0.82f), 0.18f);
        var matManhole = CreateLitMaterial("Mat_Manhole", new Color(0.16f, 0.18f, 0.22f), 0.32f);

        float[] crosswalkZs = { 2.0f, 27.5f, 54.0f };
        BuildBiomeBaseTrack(env.transform, matAsphalt, matSidewalk, matCurb);
        BuildRoadDashes(env.transform, matLane, matManhole, crosswalkZs);

        foreach (float cz in crosswalkZs)
        {
            for (float cx = -4.2f; cx <= 4.3f; cx += 1.68f)
                CreateDecorCube(env.transform, "Crosswalk", new Vector3(cx, 0.012f, cz), new Vector3(0.85f, 0.02f, 2.2f), matLane);
        }

        // Здания с комфортным шагом без тесноты козырьков
        int bIdx = 0;
        for (float z = -5f; z <= 77f; z += 9.0f)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float rotToRoad = side < 0 ? 90f : -90f;
                string bldModel = ((bIdx + (side > 0 ? 1 : 0)) % 2 == 0) ? "Environment/Building_A.fbx" : "Environment/Building_B.fbx";
                SpawnProp(bldModel, env.transform, new Vector3(side * 11.6f, 0.1f, z), rotToRoad, 1.0f);
            }
            bIdx++;
        }

        // Светофоры строго у зебр + фургоны наполовину на дороге/тротуаре
        float[] tlZs = { 4.2f, 29.8f, 56.2f };
        foreach (float tz in tlZs)
        {
            SpawnProp("Environment/City_TrafficLight.fbx", env.transform, new Vector3(-6.35f, 0.1f, tz), 90f, 1.05f);
            SpawnProp("Environment/City_TrafficLight.fbx", env.transform, new Vector3(6.35f, 0.1f, tz), -90f, 1.05f);
        }

        const float rightVanZ = 15.2f;
        const float leftVanZ = 44.5f;
        SpawnProp("Environment/Car_Van.fbx", env.transform, new Vector3(5.75f, 0.05f, rightVanZ), 180f, 1.05f, -2.5f);
        SpawnProp("Environment/Car_Van.fbx", env.transform, new Vector3(-5.75f, 0.05f, leftVanZ), 0f, 1.05f, 2.5f);

        bool IsClearOfVansAndLights(float side, float z)
        {
            if (side > 0f && Mathf.Abs(z - rightVanZ) < 3.6f) return false;
            if (side < 0f && Mathf.Abs(z - leftVanZ) < 3.6f) return false;
            foreach (float tz in tlZs)
                if (Mathf.Abs(z - tz) < 2.6f) return false;
            foreach (float cz in crosswalkZs)
                if (Mathf.Abs(z - cz) < 2.0f) return false;
            return true;
        }

        // Фонари и деревья строго в свободных окнах (не протыкают фургоны и светофоры!)
        foreach (float lz in new[] { -2.5f, 9.5f, 21.5f, 36.5f, 49.5f, 64.0f })
        {
            foreach (float side in new[] { -1f, 1f })
            {
                if (IsClearOfVansAndLights(side, lz))
                    SpawnProp("Environment/StreetLamp.fbx", env.transform, new Vector3(side * 6.50f, 0.1f, lz), side < 0 ? 90f : -90f, 1.0f);
            }
        }
        foreach (float pz in new[] { -4.5f, 12.2f, 24.5f, 38.5f, 50.8f, 62.5f })
        {
            foreach (float side in new[] { -1f, 1f })
            {
                if (IsClearOfVansAndLights(side, pz))
                    SpawnProp("Environment/Tree_Planter.fbx", env.transform, new Vector3(side * 7.65f, 0.1f, pz), 0f, 0.92f);
            }
        }

        SpawnProp("Environment/City_Hydrant.fbx", env.transform, new Vector3(-6.45f, 0.1f, 7.6f), 90f, 0.95f);
        SpawnProp("Environment/City_Hydrant.fbx", env.transform, new Vector3(6.45f, 0.1f, 22.8f), -90f, 0.95f);
        SpawnProp("Environment/City_Hydrant.fbx", env.transform, new Vector3(-6.45f, 0.1f, 34.5f), 90f, 0.95f);
        SpawnProp("Environment/RoadBarrier.fbx", env.transform, new Vector3(-7.0f, 0.1f, 39.2f), -18f, 0.9f);

        return new BiomeData
        {
            biomeName = "ГОРОД",
            environmentRoot = env,
            skyColor = new Color(0.62f, 0.83f, 0.96f),
            skyTopColor = new Color(0.30f, 0.60f, 0.90f),
            horizonColor = new Color(0.84f, 0.92f, 0.98f),
            fogColor = new Color(0.72f, 0.86f, 0.95f),
            ambientSky = new Color(0.74f, 0.86f, 0.96f),
            ambientGround = new Color(0.38f, 0.35f, 0.32f),
            lightColor = new Color(1.0f, 0.94f, 0.84f),
            lightIntensity = 1.12f,
            fillColor = new Color(0.86f, 0.92f, 1.0f),
            fillIntensity = 0.30f
        };
    }

    private static BiomeData BuildForestBiome(bool active)
    {
        var env = new GameObject("Biome_1_Forest");
        env.SetActive(active);

        var dirtTex = CreateProceduralTexture("Tex_ForestDirt", 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.20f;
            float rut = (Mathf.Abs(x - 38) < 9 || Mathf.Abs(x - 90) < 9) ? -0.07f : 0f;
            float pebble = Mathf.PerlinNoise(x * 0.45f, y * 0.45f) > 0.78f ? 0.06f : 0f;
            float v = Mathf.Clamp01(0.74f + n + rut + pebble);
            return new Color(v, v * 0.92f, v * 0.82f, 1f);
        });
        var grassTex = CreateProceduralTexture("Tex_ForestGrass", 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.22f, y * 0.22f) * 0.18f;
            float v = Mathf.Clamp01(0.76f + n);
            return new Color(v * 0.86f, v, v * 0.84f, 1f);
        });

        var matDirt = CreateLitMaterial("Mat_ForestDirt", new Color(0.40f, 0.31f, 0.20f), 0.10f, dirtTex, new Vector2(2f, 18f));
        var matGrass = CreateLitMaterial("Mat_ForestGrass", new Color(0.19f, 0.44f, 0.17f), 0.12f, grassTex, new Vector2(5f, 30f));
        var matLogCurb = CreateLitMaterial("Mat_WoodLog", new Color(0.28f, 0.18f, 0.10f), 0.15f);

        BuildBiomeBaseTrack(env.transform, matDirt, matGrass, matLogCurb);

        // Избушки на расчищенных лесных полянах (свободный обзор от камеры по диагонали!)
        Vector3[] cabinSpots =
        {
            new Vector3(-11.8f, 0.08f, 15.0f),
            new Vector3( 11.8f, 0.08f, 40.0f),
            new Vector3(-11.8f, 0.08f, 63.0f),
        };
        foreach (var cs in cabinSpots)
            SpawnProp("Environment/Forest_Cabin.fbx", env.transform, cs, cs.x < 0 ? 115f : -115f, 1.0f);

        bool NearForestCabin(float side, float z, float backDist, float frontSightDist)
        {
            foreach (var cs in cabinSpots)
                if (Mathf.Sign(cs.x) == Mathf.Sign(side) && z > cs.z - frontSightDist && z < cs.z + backDist)
                    return true;
            return false;
        }

        // Ели без наложений и вне сектора обзора избушек; замшелые гранитные камни и грибы чередуются на обеих сторонах!
        int idx = 0;
        for (float z = -5f; z <= 78f; z += 7.2f)
        {
            int rowIdx = idx / 2;
            foreach (float side in new[] { -1f, 1f })
            {
                float zStagger = z + (side > 0 ? 2.4f : 0f);
                float rotY = (idx * 53) % 360;
                float pineScale = 0.88f + (idx % 3) * 0.12f;

                if (!NearForestCabin(side, zStagger, 4.8f, 8.2f))
                    SpawnProp("Environment/Forest_PineTree.fbx", env.transform, new Vector3(side * (8.5f + (idx % 2) * 0.7f), 0.08f, zStagger), rotY, pineScale);

                if (!NearForestCabin(side, zStagger + 1.5f, 4.2f, 4.6f))
                    SpawnProp("Environment/Forest_PineTree.fbx", env.transform, new Vector3(side * 14.2f, 0.08f, zStagger + 2.0f), rotY + 95f, pineScale * 1.12f);

                float decorZ = zStagger + 3.6f;
                if (!NearForestCabin(side, decorZ, 3.8f, 4.2f))
                {
                    if ((rowIdx + (side > 0 ? 1 : 0)) % 2 == 0)
                        SpawnProp("Environment/Forest_Mushroom.fbx", env.transform, new Vector3(side * 6.75f, 0.08f, decorZ), rotY + 25f, 0.78f);
                    else
                        SpawnProp("Environment/Forest_Rock.fbx", env.transform, new Vector3(side * 6.95f, 0.08f, decorZ), rotY + 110f, 0.86f);
                }
                idx++;
            }
        }

        return new BiomeData
        {
            biomeName = "ЛЕС",
            environmentRoot = env,
            skyColor = new Color(0.46f, 0.72f, 0.62f),
            skyTopColor = new Color(0.24f, 0.54f, 0.48f),
            horizonColor = new Color(0.74f, 0.86f, 0.76f),
            fogColor = new Color(0.50f, 0.70f, 0.56f),
            ambientSky = new Color(0.64f, 0.84f, 0.68f),
            ambientGround = new Color(0.24f, 0.30f, 0.18f),
            lightColor = new Color(0.98f, 0.96f, 0.84f),
            lightIntensity = 1.04f,
            fillColor = new Color(0.70f, 0.86f, 0.78f),
            fillIntensity = 0.28f
        };
    }

    private static BiomeData BuildHighwayBiome(bool active)
    {
        var env = new GameObject("Biome_2_Highway");
        env.SetActive(active);

        var hwRoadTex = CreateProceduralTexture("Tex_HighwayRoad", 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.14f;
            float track = (Mathf.Abs(x - 38) < 10 || Mathf.Abs(x - 90) < 10) ? -0.06f : 0f;
            float v = Mathf.Clamp01(0.84f + n + track);
            return new Color(v, v, v, 1f);
        });
        var desertTex = CreateProceduralTexture("Tex_DesertSand", 128, (x, y) =>
        {
            float dune = Mathf.Sin(y * 0.15f + Mathf.PerlinNoise(x * 0.1f, y * 0.1f) * 2.5f) * 0.08f;
            float n = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.10f;
            float v = Mathf.Clamp01(0.86f + dune + n);
            return new Color(v, v * 0.93f, v * 0.84f, 1f);
        });

        var matHwRoad = CreateLitMaterial("Mat_HighwayRoad", new Color(0.20f, 0.22f, 0.26f), 0.20f, hwRoadTex, new Vector2(2f, 22f));
        var matDesert = CreateLitMaterial("Mat_DesertSand", new Color(0.70f, 0.44f, 0.25f), 0.10f, desertTex, new Vector2(5f, 30f));
        var matBarrier = CreateLitMaterial("Mat_HighwayCurb", new Color(0.66f, 0.64f, 0.60f), 0.22f);
        var matAmberDash = CreateLitMaterial("Mat_HighwayDash", new Color(0.95f, 0.74f, 0.18f), 0.20f);

        BuildBiomeBaseTrack(env.transform, matHwRoad, matDesert, matBarrier);
        BuildRoadDashes(env.transform, matAmberDash);

        float[] archZs = { 11.5f, 42f, 70f };
        foreach (float az in archZs)
            SpawnProp("Environment/Highway_Arch.fbx", env.transform, new Vector3(0f, 0.05f, az), 0f, 1.0f);

        // Припаркованные на обочине фургоны + аккуратное ограждение конусами строго перед и за каждым фургоном
        SpawnProp("Environment/Car_Van.fbx", env.transform, new Vector3(5.75f, 0.05f, 20.5f), 180f, 1.05f, -2.5f);
        SpawnProp("Environment/Highway_Cone.fbx", env.transform, new Vector3(5.05f, 0.05f, 17.0f), 0f, 0.95f);
        SpawnProp("Environment/Highway_Cone.fbx", env.transform, new Vector3(5.25f, 0.05f, 24.0f), 0f, 0.95f);

        SpawnProp("Environment/Car_Van.fbx", env.transform, new Vector3(-5.75f, 0.05f, 49.0f), 0f, 1.05f, 2.5f);
        SpawnProp("Environment/Highway_Cone.fbx", env.transform, new Vector3(-5.05f, 0.05f, 45.5f), 0f, 0.95f);
        SpawnProp("Environment/Highway_Cone.fbx", env.transform, new Vector3(-5.25f, 0.05f, 52.4f), 0f, 0.95f);

        // Фонари симметрично в шахматном порядке на ОБЕИХ обочинах (вне арок и фургонов)
        foreach (float lz in new[] { 2f, 19f, 34f, 57f, 68f })
            SpawnProp("Environment/StreetLamp.fbx", env.transform, new Vector3(-6.60f, 0.08f, lz), 90f, 1.05f);
        foreach (float rz in new[] { 5f, 28f, 38f, 58f, 74f })
            SpawnProp("Environment/StreetLamp.fbx", env.transform, new Vector3(6.60f, 0.08f, rz), -90f, 1.05f);

        // Ступенчатые скалы-месы в глубине пустыни по бокам от трассы
        int rIdx = 0;
        for (float z = -1f; z <= 75f; z += 13.5f)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float rz = z + (side > 0 ? 6.0f : 0f);
                SpawnProp("Environment/Highway_CanyonRock.fbx", env.transform, new Vector3(side * (14.8f + (rIdx % 2) * 2.2f), 0.06f, rz), (rIdx * 47) % 360, 0.85f + (rIdx % 3) * 0.10f);
                rIdx++;
            }
        }

        return new BiomeData
        {
            biomeName = "ТРАССА",
            environmentRoot = env,
            skyColor = new Color(0.86f, 0.56f, 0.36f),
            skyTopColor = new Color(0.38f, 0.36f, 0.62f),
            horizonColor = new Color(0.94f, 0.68f, 0.44f),
            fogColor = new Color(0.84f, 0.60f, 0.40f),
            ambientSky = new Color(0.86f, 0.66f, 0.48f),
            ambientGround = new Color(0.40f, 0.25f, 0.16f),
            lightColor = new Color(1.0f, 0.82f, 0.60f),
            lightIntensity = 1.12f,
            fillColor = new Color(0.88f, 0.68f, 0.80f),
            fillIntensity = 0.30f
        };
    }

    private static BiomeData BuildCoastBiome(bool active)
    {
        var env = new GameObject("Biome_3_Coast");
        env.SetActive(active);

        var plankTex = CreateProceduralTexture("Tex_Boardwalk", 128, (x, y) =>
        {
            bool gap = (y % 16 < 2);
            float grain = Mathf.PerlinNoise(x * 0.12f, y * 0.45f) * 0.14f;
            float v = gap ? 0.46f : Mathf.Clamp01(0.86f + grain);
            return new Color(v, v * 0.94f, v * 0.84f, 1f);
        });
        var sandTex = CreateProceduralTexture("Tex_BeachSand", 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.10f;
            float v = Mathf.Clamp01(0.86f + n);
            return new Color(v, v * 0.96f, v * 0.86f, 1f);
        });

        var matBoardwalk = CreateLitMaterial("Mat_Boardwalk", new Color(0.58f, 0.43f, 0.27f), 0.16f, plankTex, new Vector2(2f, 20f));
        var matSand = CreateLitMaterial("Mat_BeachSand", new Color(0.76f, 0.65f, 0.42f), 0.08f, sandTex, new Vector2(3f, 25f));
        var matRail = CreateLitMaterial("Mat_CoastRail", new Color(0.14f, 0.62f, 0.74f), 0.25f);
        var matOcean = CreateShaderMaterial("Mat_OceanWater", "Custom/AutoShooter Water");

        // Деревянный пирс + золотой песок + океанский прибой (пена интегрирована прямо в шейдер воды)
        BuildBiomeBaseTrack(env.transform, matBoardwalk, matSand, matRail, matOcean, 8.2f, -0.14f);

        Vector3[] towerSpots =
        {
            new Vector3( 11.0f, 0.08f, 16.0f),
            new Vector3(-11.0f, 0.08f, 40.0f),
            new Vector3( 11.0f, 0.08f, 64.0f),
        };
        foreach (var ts in towerSpots)
            SpawnProp("Environment/Coast_LifeguardTower.fbx", env.transform, ts, ts.x < 0 ? 102f : -102f, 0.96f);

        bool ClearOfTowers(float side, float z, float radius)
        {
            foreach (var ts in towerSpots)
                if (Mathf.Sign(ts.x) == Mathf.Sign(side) && Mathf.Abs(z - ts.z) < radius)
                    return false;
            return true;
        }

        // Пальмы на обеих сторонах вне зоны вышек; пляжные зонтики с лежаками на ОБЕИХ сторонах строго на солнце между пальмами!
        float[] palmZs = { 0f, 11.5f, 23.0f, 34.5f, 46.0f, 57.5f, 69.0f };
        for (int i = 0; i < palmZs.Length; i++)
        {
            float pz = palmZs[i];
            foreach (float side in new[] { -1f, 1f })
            {
                float zOff = pz + (side > 0 ? 2.0f : 0f);
                if (ClearOfTowers(side, zOff, 5.2f))
                    SpawnProp("Environment/Coast_PalmTree.fbx", env.transform, new Vector3(side * 7.85f, 0.08f, zOff), (i * 47 + (side > 0 ? 180 : 0)) % 360, 0.98f);

                float uz = zOff + 5.75f;
                if (uz <= 73f && ClearOfTowers(side, uz, 4.8f))
                    SpawnProp("Environment/Coast_Umbrella.fbx", env.transform, new Vector3(side * 10.35f, 0.08f, uz), side < 0 ? 20f : -20f, 0.94f);
            }
        }

        return new BiomeData
        {
            biomeName = "ПОБЕРЕЖЬЕ",
            environmentRoot = env,
            skyColor = new Color(0.42f, 0.80f, 0.94f),
            skyTopColor = new Color(0.18f, 0.58f, 0.90f),
            horizonColor = new Color(0.78f, 0.92f, 0.98f),
            fogColor = new Color(0.56f, 0.84f, 0.94f),
            ambientSky = new Color(0.68f, 0.88f, 0.94f),
            ambientGround = new Color(0.48f, 0.42f, 0.30f),
            lightColor = new Color(1.0f, 0.95f, 0.86f),
            lightIntensity = 1.08f,
            fillColor = new Color(0.72f, 0.88f, 0.96f),
            fillIntensity = 0.28f
        };
    }

    private static BiomeData BuildVolcanoBiome(bool active)
    {
        var env = new GameObject("Biome_4_Volcano");
        env.SetActive(active);

        var obsTex = CreateProceduralTexture("Tex_Obsidian", 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
            bool crack = Mathf.Abs(Mathf.PerlinNoise(x * 0.14f, y * 0.14f) - 0.5f) < 0.03f;
            if (crack)
                return new Color(0.95f, 0.36f, 0.06f, 1f);
            float v = 0.72f + n * 0.24f;
            return new Color(v, v * 0.92f, v, 1f);
        });

        var matObsidian = CreateLitMaterial("Mat_Obsidian", new Color(0.20f, 0.16f, 0.21f), 0.22f, obsTex, new Vector2(2f, 18f));
        var matAsh = CreateLitMaterial("Mat_VolcanoAsh", new Color(0.18f, 0.15f, 0.17f), 0.12f);
        var matBasaltCurb = CreateLitMaterial("Mat_BasaltCurb", new Color(0.32f, 0.24f, 0.26f), 0.22f);
        var matLava = CreateShaderMaterial("Mat_Lava", "Custom/AutoShooter Lava");

        BuildBiomeBaseTrack(env.transform, matObsidian, matAsh, matBasaltCurb, matLava, 4.6f, -0.18f);

        foreach (float az in new[] { 13.5f, 44f })
            SpawnProp("Environment/Volcano_Arch.fbx", env.transform, new Vector3(0f, 0.05f, az), 0f, 1.0f);

        // Факелы-жаровни аккуратно на каменном мосту без наезда на опоры арок
        foreach (float bz in new[] { -1.0f, 7.5f, 20.5f, 32.5f, 52.0f, 64.0f })
        {
            foreach (float side in new[] { -1f, 1f })
                SpawnProp("Environment/Volcano_Brazier.fbx", env.transform, new Vector3(side * 6.30f, 0.08f, bz), 0f, 1.0f);
        }

        // Базальтовые пики с углублёнными трещинами магмы поднимаются прямо из лавового озера с обеих сторон
        float[] spireZs = { 2.0f, 13.0f, 24.0f, 35.0f, 46.0f, 57.0f, 68.0f };
        for (int i = 0; i < spireZs.Length; i++)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float sx = side * (12.8f + ((i + (side > 0 ? 1 : 0)) % 2) * 2.1f);
                float sz = spireZs[i] + (side > 0 ? 4.5f : 0f);
                SpawnProp("Environment/Volcano_Spire.fbx", env.transform, new Vector3(sx, -0.25f, sz), (i * 61 + (side > 0 ? 90 : 0)) % 360, 0.85f + (i % 3) * 0.14f);
            }
        }

        return new BiomeData
        {
            biomeName = "ВУЛКАН",
            environmentRoot = env,
            skyColor = new Color(0.24f, 0.10f, 0.11f),
            skyTopColor = new Color(0.15f, 0.06f, 0.10f),
            horizonColor = new Color(0.62f, 0.22f, 0.10f),
            fogColor = new Color(0.32f, 0.12f, 0.09f),
            ambientSky = new Color(0.58f, 0.26f, 0.18f),
            ambientGround = new Color(0.38f, 0.14f, 0.06f),
            lightColor = new Color(1.0f, 0.64f, 0.38f),
            lightIntensity = 1.14f,
            fillColor = new Color(0.95f, 0.44f, 0.18f),
            fillIntensity = 0.34f
        };
    }

    private static void DisableRaycasts(GameObject go)
    {
        foreach (var g in go.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = false;
    }

    private static void CreateUI(WeaponManager weaponMgr)
    {
        var esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();

        var canvasObj = new GameObject("Canvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        var ui = canvasObj.AddComponent<UIManager>();

        // Компактная верхняя панель HUD (не перекрывает дорогу и зону спавна мобов)
        var scoreBg = CreatePanel(canvasObj.transform, "ScoreBg", new Vector2(280, 88), new Vector2(150, -50), new Vector2(0, 1), new Color(0.07f, 0.11f, 0.20f, 0.84f));
        ui.scoreText = CreateTMP(scoreBg.transform, "ScoreText", "ОЧКИ: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 18), 26);
        ui.coinsText = CreateTMP(scoreBg.transform, "CoinsText", "МОНЕТЫ: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(16, -18), 24, new Color(1f, 0.85f, 0.2f));
        if (_uiCoinSprite != null)
        {
            var coinIcon = new GameObject("CoinIcon");
            coinIcon.transform.SetParent(scoreBg.transform, false);
            var cRt = coinIcon.AddComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0f, 0.5f);
            cRt.anchoredPosition = new Vector2(30, -18);
            cRt.sizeDelta = new Vector2(28, 28);
            var cImg = coinIcon.AddComponent<Image>();
            cImg.sprite = _uiCoinSprite;
            cImg.color = new Color(1f, 0.85f, 0.18f);
        }
        DisableRaycasts(scoreBg);

        var centerBg = CreatePanel(canvasObj.transform, "CenterHudBg", new Vector2(260, 88), new Vector2(0, -50), new Vector2(0.5f, 1), new Color(0.07f, 0.11f, 0.20f, 0.84f));
        ui.waveText = CreateTMP(centerBg.transform, "WaveText", "ВОЛНА 1", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -22), 26);
        ui.hpHearts = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var heartObj = new GameObject($"Heart_{i + 1}");
            heartObj.transform.SetParent(centerBg.transform, false);
            var rt = heartObj.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((i - 1) * 54f, 18f);
            rt.sizeDelta = new Vector2(38, 38);
            var img = heartObj.AddComponent<Image>();
            img.sprite = _uiHeartSprite;
            img.preserveAspect = true;
            img.color = new Color(1f, 0.24f, 0.30f);
            ui.hpHearts[i] = img;
        }
        DisableRaycasts(centerBg);

        var shieldObj = new GameObject("ShieldIcon");
        shieldObj.transform.SetParent(canvasObj.transform, false);
        var srt = shieldObj.AddComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(158, -50f);
        srt.sizeDelta = new Vector2(46, 46);
        var sImg = shieldObj.AddComponent<Image>();
        sImg.sprite = _uiShieldSprite;
        sImg.preserveAspect = true;
        sImg.color = new Color(0.2f, 0.92f, 1f);
        sImg.raycastTarget = false;
        shieldObj.SetActive(false);
        ui.shieldIcon = shieldObj;

        // Пауза справа сверху
        var pauseBtn = CreateButton(canvasObj.transform, "PauseButton", "ПАУЗА", new Vector2(0, 0), new Color(0.16f, 0.68f, 0.98f), new Vector2(164, 56), 24);
        var pRt = pauseBtn.GetComponent<RectTransform>();
        pRt.anchorMin = pRt.anchorMax = new Vector2(1, 1);
        pRt.anchoredPosition = new Vector2(-94, -38);
        UnityEventTools.AddPersistentListener(pauseBtn.onClick, ui.OnPauseButton);

        // Тонкая верхняя полоса Босса / Мини-Босса (без блокировки кликов)
        var bossPanel = CreatePanel(canvasObj.transform, "BossPanel", new Vector2(420, 44), new Vector2(0, -118), new Vector2(0.5f, 1f), new Color(0.15f, 0.08f, 0.1f, 0.88f));
        var bossSliderObj = new GameObject("BossSlider");
        bossSliderObj.transform.SetParent(bossPanel.transform, false);
        var bsRt = bossSliderObj.AddComponent<RectTransform>();
        bsRt.anchorMin = Vector2.zero;
        bsRt.anchorMax = Vector2.one;
        bsRt.offsetMin = new Vector2(7, 7);
        bsRt.offsetMax = new Vector2(-7, -7);
        var bossSlider = bossSliderObj.AddComponent<Slider>();
        bossSlider.interactable = false;
        var bFill = new GameObject("Fill");
        bFill.transform.SetParent(bossSliderObj.transform, false);
        var bfRt = bFill.AddComponent<RectTransform>();
        bfRt.anchorMin = Vector2.zero;
        bfRt.anchorMax = Vector2.one;
        bfRt.sizeDelta = Vector2.zero;
        var bFillImg = bFill.AddComponent<Image>();
        bFillImg.color = new Color(0.95f, 0.22f, 0.25f);
        bossSlider.fillRect = bfRt;
        ui.bossPanel = bossPanel;
        ui.bossHpSlider = bossSlider;
        ui.bossHpText = CreateTMP(bossPanel.transform, "BossText", "БОСС 100%", Vector2.zero, Vector2.one, Vector2.zero, 22);
        DisableRaycasts(bossPanel);
        bossPanel.SetActive(false);

        // Баннер волны — компактный сверху (не закрывает врагов по центру)
        var waveBanner = CreatePanel(canvasObj.transform, "WaveBanner", new Vector2(520, 62), new Vector2(0, -174), new Vector2(0.5f, 1f), new Color(0.05f, 0.08f, 0.14f, 0.76f));
        ui.waveBanner = waveBanner;
        ui.waveBannerText = CreateTMP(waveBanner.transform, "WaveBannerText", "ВОЛНА 1", Vector2.zero, Vector2.one, Vector2.zero, 30);
        DisableRaycasts(waveBanner);
        waveBanner.SetActive(false);

        // Уведомления о бафе — компактно слева сверху под счётом, не перекрывает отряд и дорогу!
        var buffPanel = CreatePanel(canvasObj.transform, "BuffNotifPanel", new Vector2(310, 50), new Vector2(165, -124), new Vector2(0f, 1f), new Color(0.06f, 0.10f, 0.18f, 0.88f));
        ui.buffNotifPanel = buffPanel;
        ui.buffNotifText = CreateTMP(buffPanel.transform, "BuffNotifText", "БАФ!", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), 18);
        ui.buffNotifText.GetComponent<RectTransform>().sizeDelta = new Vector2(290, 30);

        var sliderObj = new GameObject("BuffSlider");
        sliderObj.transform.SetParent(buffPanel.transform, false);
        var slRt = sliderObj.AddComponent<RectTransform>();
        slRt.anchorMin = slRt.anchorMax = new Vector2(0.5f, 0f);
        slRt.anchoredPosition = new Vector2(0, 9);
        slRt.sizeDelta = new Vector2(260, 8);
        var slider = sliderObj.AddComponent<Slider>();
        slider.interactable = false;
        var fillArea = new GameObject("Fill");
        fillArea.transform.SetParent(sliderObj.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.sizeDelta = Vector2.zero;
        var faImg = fillArea.AddComponent<Image>();
        faImg.color = new Color(0.22f, 0.92f, 0.45f);
        slider.fillRect = faRt;
        ui.buffTimerSlider = slider;
        DisableRaycasts(buffPanel);
        buffPanel.SetActive(false);

        // Панель выбора 4 видов оружия внизу над статами
        var weaponBar = new GameObject("WeaponBar");
        weaponBar.transform.SetParent(canvasObj.transform, false);
        var wbRt = weaponBar.AddComponent<RectTransform>();
        wbRt.anchorMin = wbRt.anchorMax = new Vector2(0.5f, 0f);
        wbRt.anchoredPosition = new Vector2(0, 86);
        wbRt.sizeDelta = new Vector2(660, 50);

        string[] weaponNames = { "АВТОМАТ", "ЛАЗЕР", "ПУЛЕМЁТ", "РАКЕТА" };
        var wImages = new Image[weaponNames.Length];
        for (int i = 0; i < weaponNames.Length; i++)
        {
            float wx = (i - 1.5f) * 164f;
            var wBtn = CreateButton(weaponBar.transform, $"WeaponBtn_{i}", weaponNames[i], new Vector2(wx, 0), new Color(0.14f, 0.22f, 0.36f), new Vector2(154, 46), 19);
            wImages[i] = wBtn.GetComponent<Image>();
            if (weaponMgr != null)
                UnityEventTools.AddIntPersistentListener(wBtn.onClick, weaponMgr.SwitchWeapon, i);
        }
        if (weaponMgr != null)
            weaponMgr.weaponButtonImages = wImages;

        // Нижняя панель статов оружия
        var statsPanel = CreatePanel(canvasObj.transform, "WeaponStatsPanel", new Vector2(660, 44), new Vector2(0, 30), new Vector2(0.5f, 0f), new Color(0.07f, 0.12f, 0.22f, 0.86f));
        ui.statsText = CreateTMP(statsPanel.transform, "StatsText", "АВТОМАТ | УРОН: 10 | 2.2/с | ОТРЯД: 1", Vector2.zero, Vector2.one, Vector2.zero, 22, new Color(0.72f, 0.94f, 1f));
        DisableRaycasts(statsPanel);

        // Магазин бафов слева + Временная Dev-панель справа
        CreateBuffShopUI(canvasObj.transform);
        CreateDebugPanelUI(canvasObj.transform);

        // Меню паузы
        var pausePanel = CreatePanel(canvasObj.transform, "PausePanel", new Vector2(650, 560), Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.1f, 0.14f, 0.2f, 0.94f));
        ui.pausePanel = pausePanel;
        CreateTMP(pausePanel.transform, "PauseTitle", "ПАУЗА", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70), 50);

        var resumeBtn = CreateButton(pausePanel.transform, "ResumeButton", "ПРОДОЛЖИТЬ", new Vector2(0, 60), new Color(0.2f, 0.78f, 0.35f));
        UnityEventTools.AddPersistentListener(resumeBtn.onClick, ui.OnResumeButton);

        var muteBtn = CreateButton(pausePanel.transform, "MuteButton", "ЗВУК: ВКЛ", new Vector2(0, -50), new Color(0.25f, 0.55f, 0.9f));
        ui.muteButtonText = muteBtn.GetComponentInChildren<TextMeshProUGUI>();
        UnityEventTools.AddPersistentListener(muteBtn.onClick, ui.OnToggleMuteButton);

        var pauseRestartBtn = CreateButton(pausePanel.transform, "PauseRestartButton", "ЗАНОВО", new Vector2(0, -160), new Color(0.85f, 0.35f, 0.25f));
        UnityEventTools.AddPersistentListener(pauseRestartBtn.onClick, ui.OnRestartButton);
        pausePanel.SetActive(false);

        // Экран Game Over
        var goPanel = CreatePanel(canvasObj.transform, "GameOverPanel", new Vector2(700, 600), Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.1f, 0.1f, 0.15f, 0.94f));
        ui.gameOverPanel = goPanel;
        CreateTMP(goPanel.transform, "Title", "ИГРА ОКОНЧЕНА", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -75), 50);
        ui.finalScoreText = CreateTMP(goPanel.transform, "FinalScore", "ОЧКИ: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), 40);
        ui.bestScoreText = CreateTMP(goPanel.transform, "BestScore", "РЕКОРД: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), 36, new Color(1f, 0.85f, 0.2f));

        var adBtn = CreateButton(goPanel.transform, "WatchAdButton", "ВОСКРЕСНУТЬ (РЕКЛАМА)", new Vector2(0, -90), new Color(0.95f, 0.65f, 0.1f));
        UnityEventTools.AddPersistentListener(adBtn.onClick, ui.OnWatchAdForRevive);

        var restartBtn = CreateButton(goPanel.transform, "RestartButton", "ЗАНОВО", new Vector2(0, -200), new Color(0.2f, 0.75f, 0.3f));
        UnityEventTools.AddPersistentListener(restartBtn.onClick, ui.OnRestartButton);

        goPanel.SetActive(false);

        // Экран победы после 50 волны
        var vicPanel = CreatePanel(canvasObj.transform, "VictoryPanel", new Vector2(700, 620), Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.08f, 0.13f, 0.2f, 0.95f));
        ui.victoryPanel = vicPanel;
        CreateTMP(vicPanel.transform, "VictoryTitle", "ПОБЕДА! 50 ВОЛН!", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70), 48, new Color(1f, 0.85f, 0.2f));
        CreateTMP(vicPanel.transform, "VictorySubtitle", "ВСЕ БИОМЫ И БОССЫ ПРОЙДЕНЫ", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -126), 24, new Color(0.7f, 0.92f, 1f));
        ui.victoryScoreText = CreateTMP(vicPanel.transform, "VictoryScore", "ОЧКИ: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 95), 38);
        ui.victoryBestText = CreateTMP(vicPanel.transform, "VictoryBest", "РЕКОРД: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), 34, new Color(1f, 0.85f, 0.2f));
        ui.victoryCoinsText = CreateTMP(vicPanel.transform, "VictoryCoins", "МОНЕТЫ: 0", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), 30, new Color(0.35f, 0.95f, 0.65f));

        var endlessBtn = CreateButton(vicPanel.transform, "EndlessButton", "БЕСКОНЕЧНЫЙ РЕЖИМ", new Vector2(0, -110), new Color(0.22f, 0.6f, 0.96f), new Vector2(480, 82), 28);
        UnityEventTools.AddPersistentListener(endlessBtn.onClick, ui.OnEndlessModeButton);

        var vRestartBtn = CreateButton(vicPanel.transform, "VictoryRestartButton", "ЗАНОВО", new Vector2(0, -215), new Color(0.22f, 0.78f, 0.36f), new Vector2(480, 82), 30);
        UnityEventTools.AddPersistentListener(vRestartBtn.onClick, ui.OnRestartButton);

        vicPanel.SetActive(false);
    }

    private static void CreateBuffShopUI(Transform canvasTransform)
    {
        var shopPanel = CreatePanel(canvasTransform, "BuffShopPanel", new Vector2(172, 392), new Vector2(96, -8), new Vector2(0f, 0.5f), new Color(0.06f, 0.09f, 0.17f, 0.88f));
        var shop = shopPanel.AddComponent<BuffShop>();
        shop.shopPanel = shopPanel;

        var title = CreateTMP(shopPanel.transform, "ShopTitle", "МАГАЗИН", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -22), 20, new Color(1f, 0.86f, 0.24f));
        title.GetComponent<RectTransform>().sizeDelta = new Vector2(160, 30);

        var specs = new (string label, int cost, string type, Color color)[]
        {
            ("УРОН x2\n15 МОН",   15, "damage", new Color(0.86f, 0.24f, 0.24f)),
            ("СКОР. x1.8\n15 МОН",15, "speed",  new Color(0.86f, 0.66f, 0.12f)),
            ("+1 БОЕЦ\n30 МОН",   30, "extra",  new Color(0.18f, 0.58f, 0.94f)),
            ("ЩИТ\n20 МОН",       20, "shield", new Color(0.14f, 0.76f, 0.74f)),
            ("ВЗРЫВ\n25 МОН",     25, "bomb",   new Color(0.92f, 0.42f, 0.12f)),
            ("МАГНИТ\n10 МОН",    10, "magnet", new Color(0.68f, 0.28f, 0.88f))
        };

        shop.items = new BuffShop.ShopItem[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            float y = 136f - i * 56f;
            var btn = CreateButton(shopPanel.transform, $"ShopBtn_{specs[i].type}", specs[i].label, new Vector2(0, y), specs[i].color, new Vector2(150, 48), 16);
            UnityEventTools.AddIntPersistentListener(btn.onClick, shop.OnBuyBuff, i);
            shop.items[i] = new BuffShop.ShopItem
            {
                label = specs[i].label,
                cost = specs[i].cost,
                buffType = specs[i].type,
                button = btn,
                buttonText = btn.GetComponentInChildren<TextMeshProUGUI>()
            };
        }
    }

    private static void CreateDebugPanelUI(Transform canvasTransform)
    {
        var devRoot = new GameObject("DebugSystem");
        devRoot.transform.SetParent(canvasTransform, false);
        var dbg = devRoot.AddComponent<DebugPanel>();

        var toggleBtn = CreateButton(canvasTransform, "DevToggleButton", "[DEV]", new Vector2(0, 0), new Color(0.75f, 0.38f, 0.10f), new Vector2(164, 40), 20);
        var tRt = toggleBtn.GetComponent<RectTransform>();
        tRt.anchorMin = tRt.anchorMax = new Vector2(1, 1);
        tRt.anchoredPosition = new Vector2(-94, -92);
        UnityEventTools.AddPersistentListener(toggleBtn.onClick, dbg.TogglePanel);
        dbg.toggleButton = toggleBtn;

        var panel = CreatePanel(canvasTransform, "DebugPanel", new Vector2(360, 560), new Vector2(-190, -10), new Vector2(1f, 0.5f), new Color(0.08f, 0.10f, 0.15f, 0.94f));
        dbg.panel = panel;

        var title = CreateTMP(panel.transform, "DevTitle", "DEV ПАНЕЛЬ", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -24), 24, new Color(1f, 0.72f, 0.22f));
        title.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 34);

        // 1. Биомы (5 карт)
        var lblMap = CreateTMP(panel.transform, "LblMap", "КАРТЫ (БИОМЫ):", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 214), 17, new Color(0.7f, 0.9f, 1f));
        lblMap.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 24);
        string[] biomeLabels = { "Город", "Лес", "Трасса", "Пляж", "Вулкан" };
        for (int i = 0; i < biomeLabels.Length; i++)
        {
            float bx = (i < 3) ? ((i - 1) * 108f) : ((i == 3) ? -54f : 54f);
            float by = (i < 3) ? 182f : 138f;
            var bBtn = CreateButton(panel.transform, $"DevBiome_{i}", biomeLabels[i], new Vector2(bx, by), new Color(0.20f, 0.45f, 0.70f), new Vector2(100, 38), 16);
            UnityEventTools.AddIntPersistentListener(bBtn.onClick, dbg.OnSwitchBiome, i);
        }

        // 2. Волны и Боссы
        var lblWave = CreateTMP(panel.transform, "LblWave", "ВОЛНЫ И БОССЫ:", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 96), 17, new Color(0.7f, 0.9f, 1f));
        lblWave.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 24);
        var nextWaveBtn = CreateButton(panel.transform, "DevNextWave", "+1 Волна", new Vector2(-108, 64), new Color(0.24f, 0.62f, 0.34f), new Vector2(100, 38), 15);
        UnityEventTools.AddPersistentListener(nextWaveBtn.onClick, dbg.OnNextWave);
        var w5Btn = CreateButton(panel.transform, "DevWave5", "В.5 МБосс", new Vector2(0, 64), new Color(0.52f, 0.22f, 0.60f), new Vector2(100, 38), 15);
        UnityEventTools.AddIntPersistentListener(w5Btn.onClick, dbg.OnSkipToWave, 5);
        var w9Btn = CreateButton(panel.transform, "DevWave9", "В.9 Голем", new Vector2(108, 64), new Color(0.45f, 0.52f, 0.62f), new Vector2(100, 38), 15);
        UnityEventTools.AddIntPersistentListener(w9Btn.onClick, dbg.OnSkipToWave, 9);
        var w10Btn = CreateButton(panel.transform, "DevWave10", "В.10 Босс", new Vector2(-54, 20), new Color(0.72f, 0.20f, 0.22f), new Vector2(100, 38), 15);
        UnityEventTools.AddIntPersistentListener(w10Btn.onClick, dbg.OnSkipToWave, 10);
        var w50Btn = CreateButton(panel.transform, "DevWave50", "В.50 Фин", new Vector2(54, 20), new Color(0.85f, 0.35f, 0.12f), new Vector2(100, 38), 15);
        UnityEventTools.AddIntPersistentListener(w50Btn.onClick, dbg.OnSkipToWave, 50);

        // 3. Деньги и Бафы
        var lblEco = CreateTMP(panel.transform, "LblEco", "ДЕНЬГИ И БАФЫ:", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -22), 17, new Color(1f, 0.88f, 0.35f));
        lblEco.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 24);
        var coinsBtn = CreateButton(panel.transform, "DevAddCoins", "+500 МОНЕТ", new Vector2(0, -54), new Color(0.82f, 0.60f, 0.10f), new Vector2(316, 38), 17);
        UnityEventTools.AddPersistentListener(coinsBtn.onClick, dbg.OnAddCoins);

        var buffSpecs = new (string label, string type, Color color)[]
        {
            ("Урон",   "damage", new Color(0.85f, 0.25f, 0.25f)),
            ("Скор.",  "speed",  new Color(0.85f, 0.65f, 0.12f)),
            ("+Боец",  "extra",  new Color(0.20f, 0.60f, 0.94f)),
            ("Щит",    "shield", new Color(0.14f, 0.76f, 0.74f)),
            ("Магнит", "magnet", new Color(0.68f, 0.28f, 0.88f)),
            ("Взрыв",  "bomb",   new Color(0.92f, 0.42f, 0.12f))
        };
        for (int i = 0; i < buffSpecs.Length; i++)
        {
            float fx = ((i % 3) - 1) * 108f;
            float fy = (i < 3) ? -98f : -140f;
            var fb = CreateButton(panel.transform, $"DevBuff_{buffSpecs[i].type}", buffSpecs[i].label, new Vector2(fx, fy), buffSpecs[i].color, new Vector2(100, 36), 15);
            UnityEventTools.AddStringPersistentListener(fb.onClick, dbg.OnGiveBuff, buffSpecs[i].type);
        }

        // 4. Оружие
        var lblWpn = CreateTMP(panel.transform, "LblWpn", "ОРУЖИЕ:", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -180), 17, new Color(0.7f, 0.9f, 1f));
        lblWpn.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 24);
        string[] wLabels = { "Авто", "Лазер", "Пулем.", "Ракета" };
        for (int i = 0; i < wLabels.Length; i++)
        {
            float wx = (i - 1.5f) * 80f;
            var wb = CreateButton(panel.transform, $"DevWpn_{i}", wLabels[i], new Vector2(wx, -212), new Color(0.22f, 0.34f, 0.52f), new Vector2(74, 36), 14);
            UnityEventTools.AddIntPersistentListener(wb.onClick, dbg.OnSelectWeapon, i);
        }

        var devVictoryBtn = CreateButton(panel.transform, "DevVictoryBtn", "Победа (50)", new Vector2(-86, -254), new Color(0.75f, 0.58f, 0.14f), new Vector2(150, 36), 14);
        UnityEventTools.AddPersistentListener(devVictoryBtn.onClick, dbg.OnTriggerVictory);

        var closeBtn = CreateButton(panel.transform, "DevClose", "ЗАКРЫТЬ", new Vector2(86, -254), new Color(0.45f, 0.22f, 0.22f), new Vector2(150, 36), 16);
        UnityEventTools.AddPersistentListener(closeBtn.onClick, dbg.TogglePanel);

        panel.SetActive(false);
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Vector2 pos, Vector2 anchor, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        if (_uiPanelSprite != null)
        {
            img.sprite = _uiPanelSprite;
            img.type = Image.Type.Sliced;
        }
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
        shadow.effectDistance = new Vector2(0f, -4f);
        return go;
    }

    private static TextMeshProUGUI CreateTMP(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, float fontSize, Color? color = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(640, 80);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color ?? Color.white;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Color bgColor, Vector2? size = null, float fontSize = 30)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size ?? new Vector2(460, 86);

        var img = go.AddComponent<Image>();
        img.color = bgColor;
        if (_uiButtonSprite != null)
        {
            img.sprite = _uiButtonSprite;
            img.type = Image.Type.Sliced;
        }
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -6f);

        var btn = go.AddComponent<Button>();

        var tmp = CreateTMP(go.transform, "Label", label, Vector2.zero, Vector2.one, Vector2.zero, fontSize);
        tmp.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        return btn;
    }
}
