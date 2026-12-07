using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class SurvivalIsland2DSetup
{
    private const string PlayScenePath = "Assets/Scenes/Play.unity";
    private const string EnemyDataJsonPath = "Assets/Scripts/EnemyData/enemydata.json";
    private const string IconSheetPath = "Assets/Import/Icon/64x64.png";
    private const string HitClipPath = "Assets/Import/Undead Survivor/Audio/Hit0.wav";
    private const string LevelUpClipPath = "Assets/Import/Undead Survivor/Audio/LevelUp.wav";
    private const string SelectClipPath = "Assets/Import/Undead Survivor/Audio/Select.wav";
    private const string MeleeClipPath = "Assets/Import/Undead Survivor/Audio/Melee1.wav";
    private const string RangeClipPath = "Assets/Import/Undead Survivor/Audio/Range.wav";

    private static TMP_FontAsset uiFont;
    private static Sprite solidWhiteSprite;
    private static Dictionary<string, Sprite> iconMap;

    [MenuItem("Tools/Survival Island 2D/Setup All Systems & Prefabs")]
    public static void SetupAll()
    {
        try
        {
            EnsureFolders();
            RefreshDeathSpriteImports();
            uiFont = EnsureVietnameseFont();
            solidWhiteSprite = CreateOrLoadSolidWhiteSprite();
            iconMap = LoadIconDictionary();

            // 1. Setup Blood Monster & Demon_A animations, controllers, and prefabs
            BuildBloodMonsterAssetsAndPrefab();
            BuildDemonAAssetsAndPrefab();
            TagExistingEnemyPrefabs();

            // 2. Setup Play.unity scene (SpawnEnemy, UI, Systems)
            SetupPlayScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SurvivalIsland2DSetup] SetupAll completed successfully!");
        }
        catch (Exception ex)
        {
            Debug.LogError("[SurvivalIsland2DSetup] FAILED: " + ex);
            throw;
        }
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets", "Fonts");
        CreateFolderIfMissing("Assets", "Prefabs");
        CreateFolderIfMissing("Assets", "GeneratedUI");
    }

    private static void CreateFolderIfMissing(string parent, string folder)
    {
        string full = $"{parent}/{folder}";
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

    private static void RefreshDeathSpriteImports()
    {
        string[] paths =
        {
            "Assets/Import/Blood Monster_A/Blood Monster_A_Death.png",
            "Assets/Import/Demon_A/Demon_A_Death.png"
        };
        foreach (string p in paths)
        {
            if (File.Exists(p))
            {
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            }
        }
    }

    private static TMP_FontAsset EnsureVietnameseFont()
    {
        const string ttfDest = "Assets/Fonts/segoeui.ttf";
        const string sdfPath = "Assets/Fonts/VietnameseFallback SDF.asset";

        if (!File.Exists(ttfDest))
        {
            string winFont = @"C:\Windows\Fonts\segoeui.ttf";
            if (!File.Exists(winFont)) winFont = @"C:\Windows\Fonts\arial.ttf";
            if (File.Exists(winFont))
            {
                File.Copy(winFont, ttfDest, true);
                AssetDatabase.ImportAsset(ttfDest, ImportAssetOptions.ForceUpdate);
            }
        }

        TMP_FontAsset dynamicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
        if (dynamicFont != null &&
            (dynamicFont.atlasTextures == null ||
             dynamicFont.atlasTextures.Length == 0 ||
             dynamicFont.atlasTextures[0] == null ||
             dynamicFont.material == null))
        {
            AssetDatabase.DeleteAsset(sdfPath);
            dynamicFont = null;
        }

        if (dynamicFont == null)
        {
            Font srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfDest);
            if (srcFont == null)
            {
                srcFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            }

            if (srcFont != null)
            {
                dynamicFont = TMP_FontAsset.CreateFontAsset(srcFont, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                if (dynamicFont != null)
                {
                    dynamicFont.name = "VietnameseFallback SDF";
                    AssetDatabase.CreateAsset(dynamicFont, sdfPath);

                    if (dynamicFont.atlasTextures != null)
                    {
                        for (int i = 0; i < dynamicFont.atlasTextures.Length; i++)
                        {
                            Texture2D atlasTex = dynamicFont.atlasTextures[i];
                            if (atlasTex != null)
                            {
                                atlasTex.name = i == 0 ? "VietnameseFallback Atlas" : $"VietnameseFallback Atlas {i}";
                                AssetDatabase.AddObjectToAsset(atlasTex, dynamicFont);
                            }
                        }
                    }
                    if (dynamicFont.material != null)
                    {
                        dynamicFont.material.name = "VietnameseFallback Material";
                        if (dynamicFont.atlasTexture != null)
                        {
                            dynamicFont.material.SetTexture(ShaderUtilities.ID_MainTex, dynamicFont.atlasTexture);
                        }
                        AssetDatabase.AddObjectToAsset(dynamicFont.material, dynamicFont);
                    }
                    EditorUtility.SetDirty(dynamicFont);
                    AssetDatabase.SaveAssets();
                    dynamicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
                }
            }
        }

        if (dynamicFont != null)
        {
            TMP_FontAsset fernando = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Import/FVF Fernando 08 SDF.asset");
            if (fernando != null)
            {
                if (fernando.fallbackFontAssetTable == null) fernando.fallbackFontAssetTable = new List<TMP_FontAsset>();
                fernando.fallbackFontAssetTable.RemoveAll(f => f == null);
                if (!fernando.fallbackFontAssetTable.Contains(dynamicFont))
                {
                    fernando.fallbackFontAssetTable.Add(dynamicFont);
                    EditorUtility.SetDirty(fernando);
                }
            }

            if (TMP_Settings.fallbackFontAssets == null)
            {
                // TMP_Settings exposes instance fallback list safely
                TMP_Settings.instance.GetType();
            }
            if (TMP_Settings.fallbackFontAssets != null)
            {
                TMP_Settings.fallbackFontAssets.RemoveAll(f => f == null);
                if (!TMP_Settings.fallbackFontAssets.Contains(dynamicFont))
                {
                    TMP_Settings.fallbackFontAssets.Add(dynamicFont);
                    EditorUtility.SetDirty(TMP_Settings.instance);
                }
            }
        }

        return dynamicFont != null ? dynamicFont : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Import/FVF Fernando 08 SDF.asset");
    }

    private static Sprite CreateOrLoadSolidWhiteSprite()
    {
        const string texPath = "Assets/GeneratedUI/WhitePixel.png";
        if (!File.Exists(texPath))
        {
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Color[] px = new Color[64];
            for (int i = 0; i < 64; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
    }

    private static Dictionary<string, Sprite> LoadIconDictionary()
    {
        Dictionary<string, Sprite> dict = new Dictionary<string, Sprite>();
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(IconSheetPath);
        foreach (UnityEngine.Object obj in assets)
        {
            if (obj is Sprite sp && !dict.ContainsKey(sp.name))
            {
                dict[sp.name] = sp;
            }
        }
        return dict;
    }

    private static Sprite GetIcon(string name)
    {
        if (iconMap != null && iconMap.TryGetValue(name, out Sprite sp)) return sp;
        return solidWhiteSprite;
    }

    private static List<Sprite> LoadSortedSprites(string texturePath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(texturePath)
            .OfType<Sprite>()
            .OrderBy(s =>
            {
                Match m = Regex.Match(s.name, @"(\d+)$");
                return m.Success ? int.Parse(m.Groups[1].Value) : 0;
            })
            .ToList();
    }

    private static AnimationClip CreateOrUpdateSpriteAnim(string clipPath, List<Sprite> sprites, float frameStep, bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = 60f;
        EditorCurveBinding binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i * frameStep,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController ConfigureSimpleEnemyAnimator(
        string controllerPath,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip atkClip,
        AnimationClip deadClip)
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        ctrl.AddParameter("x", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("y", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("run", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("atk", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle", new Vector3(260, 120, 0));
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState runState = sm.AddState("Run", new Vector3(260, 20, 0));
        runState.motion = walkClip;

        AnimatorState atkState = sm.AddState("Atk", new Vector3(260, 220, 0));
        atkState.motion = atkClip;

        AnimatorState deadState = sm.AddState("Dead", new Vector3(520, 120, 0));
        deadState.motion = deadClip;

        AnimatorStateTransition idleToRun = idleState.AddTransition(runState);
        idleToRun.AddCondition(AnimatorConditionMode.If, 0, "run");
        idleToRun.hasExitTime = false;
        idleToRun.duration = 0f;

        AnimatorStateTransition runToIdle = runState.AddTransition(idleState);
        runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "run");
        runToIdle.hasExitTime = false;
        runToIdle.duration = 0f;

        AnimatorStateTransition idleToAtk = idleState.AddTransition(atkState);
        idleToAtk.AddCondition(AnimatorConditionMode.If, 0, "atk");
        idleToAtk.hasExitTime = false;
        idleToAtk.duration = 0f;

        AnimatorStateTransition runToAtk = runState.AddTransition(atkState);
        runToAtk.AddCondition(AnimatorConditionMode.If, 0, "atk");
        runToAtk.hasExitTime = false;
        runToAtk.duration = 0f;

        AnimatorStateTransition atkToIdle = atkState.AddTransition(idleState);
        atkToIdle.hasExitTime = true;
        atkToIdle.exitTime = 0.95f;
        atkToIdle.duration = 0f;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static Material GetSkeletonSpriteMaterial()
    {
        GameObject skel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Skeleton.prefab");
        if (skel != null)
        {
            SpriteRenderer sr = skel.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sharedMaterial != null) return sr.sharedMaterial;
        }
        return null;
    }

    private static GameObject[] LoadDropItems()
    {
        return new[]
        {
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/water.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/health.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/energy.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/sword.prefab")
        };
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        return comp != null ? comp : go.AddComponent<T>();
    }

    private static void ConfigureEnemyPrefabCommon(
        GameObject go,
        Sprite defaultSprite,
        RuntimeAnimatorController controller,
        Vector2 colOffset,
        Vector2 colSize,
        Enemy.EnemyKind kind,
        float atkRange,
        float speedMove)
    {
        SpriteRenderer sr = GetOrAdd<SpriteRenderer>(go);
        sr.sprite = defaultSprite;
        Material mat = GetSkeletonSpriteMaterial();
        if (mat != null) sr.sharedMaterial = mat;

        Animator anim = GetOrAdd<Animator>(go);
        anim.runtimeAnimatorController = controller;

        BoxCollider2D col = GetOrAdd<BoxCollider2D>(go);
        col.isTrigger = true;
        col.offset = colOffset;
        col.size = colSize;

        Rigidbody2D rb = GetOrAdd<Rigidbody2D>(go);
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;

        AudioSource audio = GetOrAdd<AudioSource>(go);
        audio.playOnAwake = true;

        NavMeshAgent agent = GetOrAdd<NavMeshAgent>(go);
        agent.agentTypeID = -1372625422; // "Enemy" NavMesh agent type (khớp NavMeshSurface trong Play.unity)
        agent.radius = 0.1f;
        agent.speed = speedMove;
        agent.acceleration = 8f;
        agent.angularSpeed = 120f;
        agent.stoppingDistance = Mathf.Max(0.8f, atkRange * 0.9f);
        agent.autoTraverseOffMeshLink = true;
        agent.autoBraking = true;
        agent.autoRepath = true;
        agent.height = 0.1f;
        agent.baseOffset = 1f;

        Enemy enemy = GetOrAdd<Enemy>(go);
        SerializedObject so = new SerializedObject(enemy);
        so.FindProperty("hitClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(HitClipPath);
        so.FindProperty("enemyKind").enumValueIndex = (int)kind;
        so.FindProperty("useFlipX").boolValue = (kind == Enemy.EnemyKind.BloodMonster || kind == Enemy.EnemyKind.DemonA);
        so.FindProperty("level").intValue = 1;
        so.FindProperty("health").floatValue = 3f;
        so.FindProperty("atkDmg").floatValue = 2f;
        so.FindProperty("atkRange").floatValue = atkRange;
        so.FindProperty("atkInterval").floatValue = 2f;
        so.FindProperty("speedMove").floatValue = speedMove;

        SerializedProperty itemsProp = so.FindProperty("items");
        GameObject[] drops = LoadDropItems();
        itemsProp.arraySize = drops.Length;
        for (int i = 0; i < drops.Length; i++)
        {
            itemsProp.GetArrayElementAtIndex(i).objectReferenceValue = drops[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildBloodMonsterAssetsAndPrefab()
    {
        List<Sprite> deathSprites = LoadSortedSprites("Assets/Import/Blood Monster_A/Blood Monster_A_Death.png");
        AnimationClip deadClip = CreateOrUpdateSpriteAnim("Assets/Animation/BloodMonster/Dead.anim", deathSprites, 0.15f, false);
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/BloodMonster/idle.anim");
        AnimationClip walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/BloodMonster/walk.anim");
        AnimationClip atkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/BloodMonster/atk.anim");

        AnimatorController ctrl = ConfigureSimpleEnemyAnimator(
            "Assets/Animation/BloodMonster/Blood Monster.controller",
            idleClip,
            walkClip,
            atkClip,
            deadClip
        );

        Sprite idleSprite = LoadSortedSprites("Assets/Import/Blood Monster_A/Blood Monster_A_Idle.png").FirstOrDefault();
        GameObject temp = new GameObject("Blood Monster");
        ConfigureEnemyPrefabCommon(
            temp,
            idleSprite,
            ctrl,
            new Vector2(-0.024f, 0.476f),
            new Vector2(0.70f, 0.95f),
            Enemy.EnemyKind.BloodMonster,
            1.5f,
            1.65f
        );

        PrefabUtility.SaveAsPrefabAsset(temp, "Assets/Prefabs/Blood Monster.prefab");
        UnityEngine.Object.DestroyImmediate(temp);
    }

    private static void BuildDemonAAssetsAndPrefab()
    {
        List<Sprite> deathSprites = LoadSortedSprites("Assets/Import/Demon_A/Demon_A_Death.png");
        AnimationClip deadClip = CreateOrUpdateSpriteAnim("Assets/Animation/DemonA/Dead.anim", deathSprites, 0.12f, false);
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/DemonA/Idle.anim");
        AnimationClip walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/DemonA/walk.anim");
        AnimationClip atkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/DemonA/atk.anim");

        AnimatorController ctrl = ConfigureSimpleEnemyAnimator(
            "Assets/Animation/DemonA/Demon_A.controller",
            idleClip,
            walkClip,
            atkClip,
            deadClip
        );

        Sprite idleSprite = LoadSortedSprites("Assets/Import/Demon_A/Demon_A_Idle.png").FirstOrDefault();
        GameObject temp = new GameObject("Demon_A");
        ConfigureEnemyPrefabCommon(
            temp,
            idleSprite,
            ctrl,
            new Vector2(0f, 0.65f),
            new Vector2(0.85f, 1.15f),
            Enemy.EnemyKind.DemonA,
            1.6f,
            1.75f
        );

        PrefabUtility.SaveAsPrefabAsset(temp, "Assets/Prefabs/Demon_A.prefab");
        UnityEngine.Object.DestroyImmediate(temp);
    }

    private static void TagExistingEnemyPrefabs()
    {
        SetPrefabKind("Assets/Prefabs/Slime.prefab", Enemy.EnemyKind.Slime, false);
        SetPrefabKind("Assets/Prefabs/Skeleton.prefab", Enemy.EnemyKind.Skeleton, false);
    }

    private static void SetPrefabKind(string prefabPath, Enemy.EnemyKind kind, bool useFlipX)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root != null)
        {
            Enemy e = root.GetComponent<Enemy>();
            if (e != null)
            {
                SerializedObject so = new SerializedObject(e);
                so.FindProperty("enemyKind").enumValueIndex = (int)kind;
                so.FindProperty("useFlipX").boolValue = useFlipX;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void SetupPlayScene()
    {
        var scene = EditorSceneManager.OpenScene(PlayScenePath, OpenSceneMode.Single);

        // Xóa 2 object thử nghiệm cũ đặt rời trong scene (đã có Prefab chuẩn trong Assets/Prefabs)
        DestroyIfExists("Blood Monster");
        DestroyIfExists("Demon_A");

        // Cập nhật SpawnEnemy theo đúng vòng Slime -> Skeleton -> Blood Monster -> Demon_A
        GameObject spawnerGo = GameObject.Find("SpawnEnemy");
        if (spawnerGo != null)
        {
            SpawnEnemy spawner = spawnerGo.GetComponent<SpawnEnemy>();
            if (spawner != null)
            {
                SerializedObject so = new SerializedObject(spawner);
                SerializedProperty listProp = so.FindProperty("listEnemy");
                GameObject[] cycle =
                {
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Slime.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Skeleton.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Blood Monster.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Demon_A.prefab")
                };
                listProp.arraySize = cycle.Length;
                for (int i = 0; i < cycle.Length; i++)
                {
                    listProp.GetArrayElementAtIndex(i).objectReferenceValue = cycle[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            InfoManager infoMgr = spawnerGo.GetComponent<InfoManager>();
            if (infoMgr != null)
            {
                SerializedObject iso = new SerializedObject(infoMgr);
                iso.FindProperty("enemyDataJson").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(EnemyDataJsonPath);
                iso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Xây dựng lại toàn bộ UI mở rộng trên UI_Canvas
        GameObject canvasGo = GameObject.Find("UI_Canvas");
        GameObject gmGo = GameObject.Find("GameManager");
        if (canvasGo == null || gmGo == null)
        {
            throw new InvalidOperationException("Không tìm thấy UI_Canvas hoặc GameManager trong Play.unity");
        }

        GameManager gm = gmGo.GetComponent<GameManager>();
        Transform canvasTr = canvasGo.transform;

        // Dọn các UI sinh tự động cũ nếu chạy lại SetupAll
        string[] generatedNames =
        {
            "EXPBarBottom", "SkillHUD", "ShopButton", "AchievementButton",
            "StatsPopupPanel", "UpgradeCardPanel", "ShopPanel", "AchievementPanel",
            "AchievementToast", "AvatarHintLabel"
        };
        foreach (string n in generatedNames)
        {
            Transform existing = canvasTr.Find(n);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        Transform infoTr = canvasTr.Find("Info");
        if (infoTr != null)
        {
            Transform oldHint = infoTr.Find("AvatarHintLabel");
            if (oldHint != null) UnityEngine.Object.DestroyImmediate(oldHint.gameObject);
        }

        // 1. EXP Bar Full Bottom Screen
        BuildBottomExpBar(canvasTr, gm);

        // 2. Active Auto-Skill HUD + SkillManager
        SkillManager skillMgr = GetOrAdd<SkillManager>(gmGo);
        BuildSkillHUDAndConfigure(canvasTr, gmGo, skillMgr, gm.player);

        // 3. Avatar Right-Click Stats Popup
        BuildAvatarStatsPopup(canvasTr, infoTr, gm);

        // 4. Level 5/10/15... 3-Card Selection Panel
        UpgradeCardPanel cardPanel = GetOrAdd<UpgradeCardPanel>(gmGo);
        BuildUpgradeCardPanel(canvasTr, cardPanel, gm);

        // 5. Shop Button & Shop Panel
        ShopManager shopMgr = GetOrAdd<ShopManager>(gmGo);
        BuildShopUI(canvasTr, shopMgr, gm);

        // 6. Achievement Button, 100-Achievement Board & Unlock Toast
        AchievementManager achMgr = GetOrAdd<AchievementManager>(gmGo);
        BuildAchievementUI(canvasTr, achMgr, gm);

        // Gắn audio clips và refs vào GameManager
        gm.skillManager = skillMgr;
        gm.upgradeCardPanel = cardPanel;
        gm.shopManager = shopMgr;
        gm.achievementManager = achMgr;
        gm.levelUpClip = AssetDatabase.LoadAssetAtPath<AudioClip>(LevelUpClipPath);
        gm.selectClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SelectClipPath);

        // Đảm bảo DeadBoard và Quit luôn nằm trên cùng (cuối hierarchy UI_Canvas)
        MoveChildToEnd(canvasTr, "DeadBoard");
        MoveChildToEnd(canvasTr, "Quit");

        EditorUtility.SetDirty(gm);
        EditorUtility.SetDirty(skillMgr);
        EditorUtility.SetDirty(cardPanel);
        EditorUtility.SetDirty(shopMgr);
        EditorUtility.SetDirty(achMgr);
        if (gm.statsPopup != null) EditorUtility.SetDirty(gm.statsPopup);
        if (spawnerGo != null)
        {
            var sp = spawnerGo.GetComponent<SpawnEnemy>();
            var im = spawnerGo.GetComponent<InfoManager>();
            if (sp != null) EditorUtility.SetDirty(sp);
            if (im != null) EditorUtility.SetDirty(im);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void DestroyIfExists(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null) UnityEngine.Object.DestroyImmediate(go);
    }

    private static void MoveChildToEnd(Transform parent, string childName)
    {
        Transform tr = parent.Find(childName);
        if (tr != null) tr.SetAsLastSibling();
    }

    private static void BuildBottomExpBar(Transform canvasTr, GameManager gm)
    {
        GameObject barGo = CreateUIObject("EXPBarBottom", canvasTr);
        RectTransform rt = barGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 34f);

        Image bg = barGo.AddComponent<Image>();
        bg.sprite = solidWhiteSprite;
        bg.color = new Color(0.08f, 0.09f, 0.14f, 0.92f);
        bg.raycastTarget = false;

        Slider slider = barGo.AddComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.value = 0f;

        GameObject fillArea = CreateUIObject("Fill Area", barGo.transform);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        StretchFull(faRt, 4f, 4f);

        GameObject fill = CreateUIObject("Fill", fillArea.transform);
        RectTransform fRt = fill.GetComponent<RectTransform>();
        StretchFull(fRt, 0f, 0f);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.sprite = solidWhiteSprite;
        fillImg.color = new Color(0.20f, 0.72f, 0.98f, 1f);
        fillImg.raycastTarget = false;
        slider.fillRect = fRt;

        TextMeshProUGUI expTxt = CreateText("ExpText", barGo.transform, "CẤP 1   •   EXP: 0 / 80 (0%)", 19, TextAlignmentOptions.Center, Color.white);
        expTxt.fontStyle = FontStyles.Bold;
        StretchFull(expTxt.rectTransform, 10f, 0f);

        gm.slider_exp = slider;
        gm.text_exp = expTxt;
    }

    private static void BuildSkillHUDAndConfigure(Transform canvasTr, GameObject gmGo, SkillManager skillMgr, PlayerController player)
    {
        GameObject hud = CreateUIObject("SkillHUD", canvasTr);
        RectTransform rt = hud.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 46f);
        rt.sizeDelta = new Vector2(600f, 74f);

        HorizontalLayoutGroup hlg = hud.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        List<SkillManager.SkillSlotUI> slots = new List<SkillManager.SkillSlotUI>();
        for (int i = 0; i < 7; i++)
        {
            GameObject slotGo = CreateUIObject("SkillSlot_" + i, hud.transform);
            RectTransform srt = slotGo.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(72f, 72f);

            Image frame = slotGo.AddComponent<Image>();
            frame.sprite = solidWhiteSprite;
            frame.color = new Color(0.10f, 0.13f, 0.22f, 0.92f);

            GameObject iconGo = CreateUIObject("Icon", slotGo.transform);
            RectTransform irt = iconGo.GetComponent<RectTransform>();
            StretchFull(irt, 6f, 6f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            GameObject overlayGo = CreateUIObject("CooldownOverlay", slotGo.transform);
            RectTransform ort = overlayGo.GetComponent<RectTransform>();
            StretchFull(ort, 4f, 4f);
            Image cdImg = overlayGo.AddComponent<Image>();
            cdImg.sprite = solidWhiteSprite;
            cdImg.color = new Color(0f, 0f, 0f, 0.68f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Radial360;
            cdImg.fillOrigin = (int)Image.Origin360.Top;
            cdImg.fillClockwise = false;
            cdImg.raycastTarget = false;

            TextMeshProUGUI cdTxt = CreateText("CooldownText", slotGo.transform, "", 20, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.45f));
            cdTxt.fontStyle = FontStyles.Bold;
            StretchFull(cdTxt.rectTransform, 0f, 0f);

            TextMeshProUGUI lvTxt = CreateText("LevelText", slotGo.transform, "Lv.1", 13, TextAlignmentOptions.BottomRight, Color.white);
            lvTxt.fontStyle = FontStyles.Bold;
            StretchFull(lvTxt.rectTransform, 4f, 2f);

            slots.Add(new SkillManager.SkillSlotUI
            {
                root = slotGo,
                iconImage = iconImg,
                cooldownOverlay = cdImg,
                cooldownText = cdTxt,
                levelText = lvTxt
            });
        }

        Sprite[] skillIcons =
        {
            GetIcon("64x64_636"), // Lightning
            GetIcon("64x64_645"), // Fireball
            GetIcon("64x64_625"), // Orbiting Blades
            GetIcon("64x64_652"), // Shockwave
            GetIcon("64x64_668"), // Frost Nova
            GetIcon("64x64_572"), // Healing Sanctuary
            GetIcon("64x64_691")  // Whirlwind Slash
        };

        Sprite[] statIcons =
        {
            GetIcon("64x64_562"), // Vitality
            GetIcon("64x64_574"), // Might
            GetIcon("64x64_561"), // Swiftness
            GetIcon("64x64_567"), // IronSkin
            GetIcon("64x64_587"), // Crit
            GetIcon("64x64_158"), // CDR
            GetIcon("64x64_569")  // Survival
        };

        SerializedObject sso = new SerializedObject(skillMgr);
        sso.FindProperty("player").objectReferenceValue = player;
        AudioSource sfx = GetOrAdd<AudioSource>(gmGo);
        sso.FindProperty("sfxSource").objectReferenceValue = sfx;
        sso.ApplyModifiedPropertiesWithoutUndo();

        skillMgr.ConfigureVisuals(
            slots,
            skillIcons,
            statIcons,
            AssetDatabase.LoadAssetAtPath<AudioClip>(MeleeClipPath),
            AssetDatabase.LoadAssetAtPath<AudioClip>(RangeClipPath)
        );
    }

    private static void BuildAvatarStatsPopup(Transform canvasTr, Transform infoTr, GameManager gm)
    {
        Transform avatarTr = infoTr != null ? infoTr.Find("Avatar") : null;
        if (avatarTr == null) return;

        // Nhãn nhỏ gợi ý bấm chuột phải
        TextMeshProUGUI hint = CreateText("AvatarHintLabel", infoTr, "[Chuột phải: Chỉ số]", 15, TextAlignmentOptions.Center, new Color(1f, 0.94f, 0.65f));
        RectTransform hrt = hint.rectTransform;
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(0f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(150f, -252f);
        hrt.sizeDelta = new Vector2(210f, 26f);

        // Stats Popup Panel
        GameObject panel = CreatePanel("StatsPopupPanel", canvasTr, new Vector2(580f, 600f), new Color(0.09f, 0.11f, 0.17f, 0.96f));

        TextMeshProUGUI title = CreateText("Title", panel.transform, "THÔNG SỐ NHÂN VẬT", 28, TextAlignmentOptions.Center, new Color(1f, 0.86f, 0.35f));
        title.fontStyle = FontStyles.Bold;
        RectTransform trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -14f);
        trt.sizeDelta = new Vector2(-80f, 44f);

        Button closeBtn = CreateButton("CloseButton", panel.transform, "X", new Vector2(44f, 44f), new Color(0.75f, 0.22f, 0.25f));
        RectTransform crt = closeBtn.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-12f, -12f);

        TextMeshProUGUI bodyTxt = CreateText("StatsBody", panel.transform, "", 20, TextAlignmentOptions.TopLeft, Color.white);
        RectTransform brt = bodyTxt.rectTransform;
        brt.anchorMin = new Vector2(0f, 0.38f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = new Vector2(26f, 10f);
        brt.offsetMax = new Vector2(-26f, -68f);

        TextMeshProUGUI skillsHeader = CreateText("SkillsHeader", panel.transform, "KỸ NĂNG TỰ ĐỘNG ĐÃ HỌC:", 20, TextAlignmentOptions.Left, new Color(0.45f, 0.90f, 1f));
        skillsHeader.fontStyle = FontStyles.Bold;
        RectTransform shrt = skillsHeader.rectTransform;
        shrt.anchorMin = new Vector2(0f, 0.31f);
        shrt.anchorMax = new Vector2(1f, 0.38f);
        shrt.offsetMin = new Vector2(26f, 0f);
        shrt.offsetMax = new Vector2(-26f, 0f);

        TextMeshProUGUI skillsTxt = CreateText("SkillsBody", panel.transform, "", 18, TextAlignmentOptions.TopLeft, new Color(0.90f, 0.95f, 1f));
        RectTransform skrt = skillsTxt.rectTransform;
        skrt.anchorMin = new Vector2(0f, 0f);
        skrt.anchorMax = new Vector2(1f, 0.31f);
        skrt.offsetMin = new Vector2(26f, 18f);
        skrt.offsetMax = new Vector2(-26f, -4f);

        AvatarStatsPopup popup = GetOrAdd<AvatarStatsPopup>(avatarTr.gameObject);
        popup.Configure(panel, bodyTxt, skillsTxt, closeBtn);
        panel.SetActive(false);
        gm.statsPopup = popup;
    }

    private static void BuildUpgradeCardPanel(Transform canvasTr, UpgradeCardPanel panelComp, GameManager gm)
    {
        GameObject root = CreateUIObject("UpgradeCardPanel", canvasTr);
        StretchFull(root.GetComponent<RectTransform>(), 0f, 0f);
        Image dim = root.AddComponent<Image>();
        dim.sprite = solidWhiteSprite;
        dim.color = new Color(0.02f, 0.03f, 0.06f, 0.80f);

        TextMeshProUGUI header = CreateText("Header", root.transform, "ĐẠT CẤP 5! CHỌN 1 NÂNG CẤP", 36, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.35f));
        header.fontStyle = FontStyles.Bold;
        RectTransform hrt = header.rectTransform;
        hrt.anchorMin = new Vector2(0.5f, 1f);
        hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(0f, -70f);
        hrt.sizeDelta = new Vector2(1200f, 64f);

        GameObject row = CreateUIObject("CardsRow", root.transform);
        RectTransform rrt = row.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0.5f);
        rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.anchoredPosition = new Vector2(0f, -20f);
        rrt.sizeDelta = new Vector2(1260f, 520f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 36f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Import/Freeui/ZOSMA/Stage/Card.png");
        List<UpgradeCardPanel.CardSlot> slots = new List<UpgradeCardPanel.CardSlot>();

        for (int i = 0; i < 3; i++)
        {
            GameObject cardGo = CreateUIObject("Card_" + i, row.transform);
            RectTransform crt = cardGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(360f, 500f);

            Image border = cardGo.AddComponent<Image>();
            border.sprite = solidWhiteSprite;
            border.color = new Color(0.45f, 0.85f, 1f, 1f);

            Button btn = cardGo.AddComponent<Button>();

            GameObject inner = CreateUIObject("Inner", cardGo.transform);
            StretchFull(inner.GetComponent<RectTransform>(), 5f, 5f);
            Image innerBg = inner.AddComponent<Image>();
            innerBg.sprite = cardSprite != null ? cardSprite : solidWhiteSprite;
            innerBg.color = cardSprite != null ? Color.white : new Color(0.11f, 0.13f, 0.22f, 0.98f);
            innerBg.raycastTarget = false;

            TextMeshProUGUI subTxt = CreateText("Subtitle", inner.transform, "KỸ NĂNG MỚI", 18, TextAlignmentOptions.Center, new Color(0.5f, 0.9f, 1f));
            subTxt.fontStyle = FontStyles.Bold;
            RectTransform srt = subTxt.rectTransform;
            srt.anchorMin = new Vector2(0.5f, 1f);
            srt.anchorMax = new Vector2(0.5f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.anchoredPosition = new Vector2(0f, -24f);
            srt.sizeDelta = new Vector2(310f, 34f);

            GameObject iconBox = CreateUIObject("IconBox", inner.transform);
            RectTransform ibRt = iconBox.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.5f, 1f);
            ibRt.anchorMax = new Vector2(0.5f, 1f);
            ibRt.pivot = new Vector2(0.5f, 1f);
            ibRt.anchoredPosition = new Vector2(0f, -74f);
            ibRt.sizeDelta = new Vector2(128f, 128f);
            Image ibBg = iconBox.AddComponent<Image>();
            ibBg.sprite = solidWhiteSprite;
            ibBg.color = new Color(0.18f, 0.22f, 0.34f, 0.9f);
            ibBg.raycastTarget = false;

            GameObject iconGo = CreateUIObject("Icon", iconBox.transform);
            StretchFull(iconGo.GetComponent<RectTransform>(), 12f, 12f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TextMeshProUGUI titleTxt = CreateText("Title", inner.transform, "Tên thẻ", 26, TextAlignmentOptions.Center, new Color(1f, 0.93f, 0.65f));
            titleTxt.fontStyle = FontStyles.Bold;
            RectTransform trt = titleTxt.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -220f);
            trt.sizeDelta = new Vector2(320f, 54f);

            TextMeshProUGUI descTxt = CreateText("Desc", inner.transform, "Mô tả thẻ", 19, TextAlignmentOptions.Top, new Color(0.92f, 0.94f, 0.98f));
            RectTransform drt = descTxt.rectTransform;
            drt.anchorMin = new Vector2(0.5f, 0f);
            drt.anchorMax = new Vector2(0.5f, 1f);
            drt.pivot = new Vector2(0.5f, 0.5f);
            drt.offsetMin = new Vector2(-150f, 64f);
            drt.offsetMax = new Vector2(150f, -282f);

            TextMeshProUGUI pickHint = CreateText("PickHint", inner.transform, "[ BẤM ĐỂ CHỌN ]", 18, TextAlignmentOptions.Center, new Color(0.45f, 1f, 0.55f));
            pickHint.fontStyle = FontStyles.Bold;
            RectTransform prt = pickHint.rectTransform;
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 18f);
            prt.sizeDelta = new Vector2(280f, 34f);

            slots.Add(new UpgradeCardPanel.CardSlot
            {
                button = btn,
                iconImage = iconImg,
                borderImage = border,
                titleText = titleTxt,
                subtitleText = subTxt,
                descriptionText = descTxt
            });
        }

        panelComp.Configure(root, header, slots);
        root.SetActive(false);
    }

    private static void BuildShopUI(Transform canvasTr, ShopManager shopMgr, GameManager gm)
    {
        // Nút mở Shop dưới phần Score bên góc phải trên
        Sprite shopSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Import/Freeui/ZOSMA/Main/Shopbotton.png");
        Button openShopBtn = CreateIconButton("ShopButton", canvasTr, "Cửa hàng", shopSprite, new Vector2(185f, 64f), new Color(0.18f, 0.22f, 0.33f, 0.94f));
        RectTransform obRt = openShopBtn.GetComponent<RectTransform>();
        obRt.anchorMin = new Vector2(1f, 1f);
        obRt.anchorMax = new Vector2(1f, 1f);
        obRt.pivot = new Vector2(1f, 1f);
        obRt.anchoredPosition = new Vector2(-42f, -168f);

        // Panel Shop
        GameObject panel = CreatePanel("ShopPanel", canvasTr, new Vector2(960f, 760f), new Color(0.09f, 0.11f, 0.17f, 0.97f));

        TextMeshProUGUI title = CreateText("Title", panel.transform, "CỬA HÀNG SINH TỒN", 32, TextAlignmentOptions.Center, new Color(1f, 0.86f, 0.35f));
        title.fontStyle = FontStyles.Bold;
        RectTransform trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -16f);
        trt.sizeDelta = new Vector2(-100f, 44f);

        Button closeBtn = CreateButton("CloseButton", panel.transform, "X", new Vector2(46f, 46f), new Color(0.75f, 0.22f, 0.25f));
        RectTransform crt = closeBtn.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-14f, -14f);

        TextMeshProUGUI scoreTxt = CreateText("ShopScoreText", panel.transform, "Điểm hiện có: 0", 24, TextAlignmentOptions.Left, new Color(1f, 0.90f, 0.40f));
        scoreTxt.fontStyle = FontStyles.Bold;
        RectTransform scRt = scoreTxt.rectTransform;
        scRt.anchorMin = new Vector2(0f, 1f);
        scRt.anchorMax = new Vector2(0.6f, 1f);
        scRt.pivot = new Vector2(0f, 1f);
        scRt.anchoredPosition = new Vector2(30f, -68f);
        scRt.sizeDelta = new Vector2(0f, 36f);

        TextMeshProUGUI feedbackTxt = CreateText("FeedbackText", panel.transform, "", 20, TextAlignmentOptions.Right, Color.white);
        feedbackTxt.fontStyle = FontStyles.Bold;
        RectTransform fbRt = feedbackTxt.rectTransform;
        fbRt.anchorMin = new Vector2(0.45f, 1f);
        fbRt.anchorMax = new Vector2(1f, 1f);
        fbRt.pivot = new Vector2(1f, 1f);
        fbRt.anchoredPosition = new Vector2(-30f, -68f);
        fbRt.sizeDelta = new Vector2(0f, 36f);

        GameObject gridGo = CreateUIObject("ShopGrid", panel.transform);
        RectTransform gRt = gridGo.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0f, 0f);
        gRt.anchorMax = new Vector2(1f, 1f);
        gRt.offsetMin = new Vector2(26f, 24f);
        gRt.offsetMax = new Vector2(-26f, -118f);

        GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(440f, 138f);
        grid.spacing = new Vector2(24f, 16f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;

        var definitions = new (ShopManager.ShopItemId id, string title, string desc, string iconName)[]
        {
            (ShopManager.ShopItemId.SmallHealth, "Bình Máu Nhỏ", "Hồi ngay +45 HP (hoặc 30% MaxHP).", "64x64_248"),
            (ShopManager.ShopItemId.FullHealth, "Đại Dược Hoàn", "Hồi phục 100% thanh Máu.", "64x64_249"),
            (ShopManager.ShopItemId.Water, "Nước Tinh Khiết", "Giải khát tức thì (+260 Khát).", "64x64_254"),
            (ShopManager.ShopItemId.Meat, "Thịt Nướng", "Ăn no nê (+260 Đói).", "64x64_461"),
            (ShopManager.ShopItemId.SurvivalCombo, "Combo Sinh Tồn", "+350 Đói, +350 Khát & +30% HP.", "64x64_479"),
            (ShopManager.ShopItemId.WeaponUpgrade, "Đá Mài Kiếm", "Tăng vĩnh viễn +2 Sát thương.", "64x64_632"),
            (ShopManager.ShopItemId.ArmorUpgrade, "Giáp Da Cứng", "+25 Máu tối đa & +1.5 Giáp.", "64x64_566"),
            (ShopManager.ShopItemId.SpeedUpgrade, "Giày Gió", "Tăng vĩnh viễn +0.25 Tốc độ chạy.", "64x64_561")
        };

        List<ShopManager.ShopRowUI> rows = new List<ShopManager.ShopRowUI>();
        foreach (var def in definitions)
        {
            GameObject card = CreateUIObject("Item_" + def.id, gridGo.transform);
            Image cbg = card.AddComponent<Image>();
            cbg.sprite = solidWhiteSprite;
            cbg.color = new Color(0.14f, 0.17f, 0.26f, 0.95f);

            GameObject iconObj = CreateUIObject("Icon", card.transform);
            RectTransform iRt = iconObj.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0.5f);
            iRt.anchorMax = new Vector2(0f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(14f, 0f);
            iRt.sizeDelta = new Vector2(76f, 76f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = GetIcon(def.iconName);
            iconImg.preserveAspect = true;

            TextMeshProUGUI itemTitle = CreateText("Title", card.transform, def.title, 21, TextAlignmentOptions.Left, new Color(1f, 0.93f, 0.65f));
            itemTitle.fontStyle = FontStyles.Bold;
            RectTransform itRt = itemTitle.rectTransform;
            itRt.anchorMin = new Vector2(0f, 1f);
            itRt.anchorMax = new Vector2(1f, 1f);
            itRt.pivot = new Vector2(0f, 1f);
            itRt.anchoredPosition = new Vector2(102f, -14f);
            itRt.sizeDelta = new Vector2(-225f, 34f);

            TextMeshProUGUI itemDesc = CreateText("Desc", card.transform, def.desc, 16, TextAlignmentOptions.TopLeft, new Color(0.86f, 0.90f, 0.95f));
            RectTransform idRt = itemDesc.rectTransform;
            idRt.anchorMin = new Vector2(0f, 0f);
            idRt.anchorMax = new Vector2(1f, 1f);
            idRt.offsetMin = new Vector2(102f, 12f);
            idRt.offsetMax = new Vector2(-126f, -48f);

            Button buyBtn = CreateButton("BuyBtn", card.transform, "MUA", new Vector2(106f, 50f), new Color(0.18f, 0.58f, 0.30f));
            RectTransform bbRt = buyBtn.GetComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(1f, 0.5f);
            bbRt.anchorMax = new Vector2(1f, 0.5f);
            bbRt.pivot = new Vector2(1f, 0.5f);
            bbRt.anchoredPosition = new Vector2(-12f, -14f);

            TextMeshProUGUI priceTxt = CreateText("PriceText", card.transform, "50 đ", 18, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.35f));
            priceTxt.fontStyle = FontStyles.Bold;
            RectTransform pRt = priceTxt.rectTransform;
            pRt.anchorMin = new Vector2(1f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-12f, -12f);
            pRt.sizeDelta = new Vector2(106f, 30f);

            rows.Add(new ShopManager.ShopRowUI
            {
                id = def.id,
                buyButton = buyBtn,
                titleText = itemTitle,
                descText = itemDesc,
                priceText = priceTxt,
                iconImage = iconImg
            });
        }

        shopMgr.Configure(panel, openShopBtn, closeBtn, scoreTxt, feedbackTxt, rows);
        panel.SetActive(false);
    }

    private static void BuildAchievementUI(Transform canvasTr, AchievementManager achMgr, GameManager gm)
    {
        // Nút mở Thành tựu nằm cạnh nút Cửa hàng ở góc phải trên
        Sprite achSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Import/Freeui/ZOSMA/Main/Questbotton.png");
        Button openAchBtn = CreateIconButton("AchievementButton", canvasTr, "Thành tựu (0/100)", achSprite, new Vector2(235f, 64f), new Color(0.22f, 0.19f, 0.32f, 0.94f));
        RectTransform oaRt = openAchBtn.GetComponent<RectTransform>();
        oaRt.anchorMin = new Vector2(1f, 1f);
        oaRt.anchorMax = new Vector2(1f, 1f);
        oaRt.pivot = new Vector2(1f, 1f);
        oaRt.anchoredPosition = new Vector2(-240f, -168f);

        TextMeshProUGUI openBtnLabel = openAchBtn.GetComponentInChildren<TextMeshProUGUI>();

        // Panel Thành tựu
        GameObject panel = CreatePanel("AchievementPanel", canvasTr, new Vector2(1060f, 800f), new Color(0.08f, 0.10f, 0.16f, 0.97f));

        TextMeshProUGUI summaryTxt = CreateText("SummaryText", panel.transform, "BẢNG THÀNH TỰU SINH TỒN   —   Đã hoàn thành: 0 / 100", 26, TextAlignmentOptions.Left, new Color(1f, 0.86f, 0.35f));
        summaryTxt.fontStyle = FontStyles.Bold;
        RectTransform sRt = summaryTxt.rectTransform;
        sRt.anchorMin = new Vector2(0f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(0f, 1f);
        sRt.anchoredPosition = new Vector2(26f, -16f);
        sRt.sizeDelta = new Vector2(-100f, 44f);

        Button closeBtn = CreateButton("CloseButton", panel.transform, "X", new Vector2(46f, 46f), new Color(0.75f, 0.22f, 0.25f));
        RectTransform crt = closeBtn.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-14f, -14f);

        // Nút lọc
        Button allBtn = CreateButton("FilterAll", panel.transform, "Tất cả (100)", new Vector2(170f, 40f), new Color(0.24f, 0.35f, 0.55f));
        RectTransform abRt = allBtn.GetComponent<RectTransform>();
        abRt.anchorMin = new Vector2(0f, 1f);
        abRt.anchorMax = new Vector2(0f, 1f);
        abRt.pivot = new Vector2(0f, 1f);
        abRt.anchoredPosition = new Vector2(26f, -68f);

        Button unlockedBtn = CreateButton("FilterUnlocked", panel.transform, "Đã mở", new Vector2(150f, 40f), new Color(0.18f, 0.48f, 0.30f));
        RectTransform ubRt = unlockedBtn.GetComponent<RectTransform>();
        ubRt.anchorMin = new Vector2(0f, 1f);
        ubRt.anchorMax = new Vector2(0f, 1f);
        ubRt.pivot = new Vector2(0f, 1f);
        ubRt.anchoredPosition = new Vector2(210f, -68f);

        Button lockedBtn = CreateButton("FilterLocked", panel.transform, "Chưa mở", new Vector2(150f, 40f), new Color(0.35f, 0.26f, 0.28f));
        RectTransform lbRt = lockedBtn.GetComponent<RectTransform>();
        lbRt.anchorMin = new Vector2(0f, 1f);
        lbRt.anchorMax = new Vector2(0f, 1f);
        lbRt.pivot = new Vector2(0f, 1f);
        lbRt.anchoredPosition = new Vector2(374f, -68f);

        // ScrollView
        GameObject scrollGo = CreateUIObject("ScrollView", panel.transform);
        RectTransform svRt = scrollGo.GetComponent<RectTransform>();
        svRt.anchorMin = new Vector2(0f, 0f);
        svRt.anchorMax = new Vector2(1f, 1f);
        svRt.offsetMin = new Vector2(24f, 24f);
        svRt.offsetMax = new Vector2(-24f, -120f);

        Image svBg = scrollGo.AddComponent<Image>();
        svBg.sprite = solidWhiteSprite;
        svBg.color = new Color(0.05f, 0.07f, 0.11f, 0.90f);

        ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 35f;

        GameObject viewport = CreateUIObject("Viewport", scrollGo.transform);
        StretchFull(viewport.GetComponent<RectTransform>(), 6f, 6f);
        viewport.AddComponent<RectMask2D>();
        Image vpImg = viewport.AddComponent<Image>();
        vpImg.sprite = solidWhiteSprite;
        vpImg.color = new Color(1f, 1f, 1f, 0.01f);
        sr.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = CreateUIObject("Content", viewport.transform);
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = cRt;

        // Row Template
        GameObject rowTemplate = CreateUIObject("AchRowTemplate", content.transform);
        RectTransform rtRow = rowTemplate.GetComponent<RectTransform>();
        rtRow.sizeDelta = new Vector2(0f, 84f);
        Image rowBg = rowTemplate.AddComponent<Image>();
        rowBg.sprite = solidWhiteSprite;
        rowBg.color = new Color(0.12f, 0.14f, 0.20f, 0.90f);

        GameObject iconGo = CreateUIObject("Icon", rowTemplate.transform);
        RectTransform iRt = iconGo.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(0f, 0.5f);
        iRt.pivot = new Vector2(0f, 0.5f);
        iRt.anchoredPosition = new Vector2(14f, 0f);
        iRt.sizeDelta = new Vector2(56f, 56f);
        Image iconImg = iconGo.AddComponent<Image>();
        iconImg.preserveAspect = true;

        TextMeshProUGUI rTitle = CreateText("Title", rowTemplate.transform, "1. Tên thành tựu", 20, TextAlignmentOptions.Left, new Color(1f, 0.92f, 0.65f));
        rTitle.fontStyle = FontStyles.Bold;
        RectTransform rtTitle = rTitle.rectTransform;
        rtTitle.anchorMin = new Vector2(0f, 1f);
        rtTitle.anchorMax = new Vector2(0.68f, 1f);
        rtTitle.pivot = new Vector2(0f, 1f);
        rtTitle.anchoredPosition = new Vector2(84f, -10f);
        rtTitle.sizeDelta = new Vector2(-84f, 30f);

        TextMeshProUGUI rDesc = CreateText("Desc", rowTemplate.transform, "Mô tả thành tựu", 16, TextAlignmentOptions.Left, new Color(0.84f, 0.88f, 0.94f));
        RectTransform rtDesc = rDesc.rectTransform;
        rtDesc.anchorMin = new Vector2(0f, 0f);
        rtDesc.anchorMax = new Vector2(0.68f, 0.58f);
        rtDesc.offsetMin = new Vector2(84f, 10f);
        rtDesc.offsetMax = new Vector2(-8f, 0f);

        GameObject pBarGo = CreateUIObject("ProgressBar", rowTemplate.transform);
        RectTransform pbRt = pBarGo.GetComponent<RectTransform>();
        pbRt.anchorMin = new Vector2(0.70f, 0.5f);
        pbRt.anchorMax = new Vector2(0.88f, 0.5f);
        pbRt.pivot = new Vector2(0.5f, 0.5f);
        pbRt.anchoredPosition = new Vector2(0f, -10f);
        pbRt.sizeDelta = new Vector2(0f, 18f);
        Image pbBg = pBarGo.AddComponent<Image>();
        pbBg.sprite = solidWhiteSprite;
        pbBg.color = new Color(0.06f, 0.08f, 0.12f, 1f);

        Slider pbSlider = pBarGo.AddComponent<Slider>();
        pbSlider.interactable = false;
        pbSlider.transition = Selectable.Transition.None;

        GameObject pbFillArea = CreateUIObject("Fill Area", pBarGo.transform);
        StretchFull(pbFillArea.GetComponent<RectTransform>(), 2f, 2f);
        GameObject pbFill = CreateUIObject("Fill", pbFillArea.transform);
        RectTransform pbFillRt = pbFill.GetComponent<RectTransform>();
        StretchFull(pbFillRt, 0f, 0f);
        Image pbFillImg = pbFill.AddComponent<Image>();
        pbFillImg.sprite = solidWhiteSprite;
        pbFillImg.color = new Color(0.28f, 0.80f, 0.45f, 1f);
        pbSlider.fillRect = pbFillRt;

        TextMeshProUGUI rProgTxt = CreateText("ProgressText", rowTemplate.transform, "0 / 10", 16, TextAlignmentOptions.Center, Color.white);
        RectTransform rtProg = rProgTxt.rectTransform;
        rtProg.anchorMin = new Vector2(0.70f, 0.55f);
        rtProg.anchorMax = new Vector2(0.88f, 0.95f);
        rtProg.offsetMin = Vector2.zero;
        rtProg.offsetMax = Vector2.zero;

        TextMeshProUGUI rBadge = CreateText("StatusBadge", rowTemplate.transform, "CHƯA XONG", 15, TextAlignmentOptions.Center, Color.white);
        rBadge.fontStyle = FontStyles.Bold;
        RectTransform rtBadge = rBadge.rectTransform;
        rtBadge.anchorMin = new Vector2(0.89f, 0.1f);
        rtBadge.anchorMax = new Vector2(0.99f, 0.9f);
        rtBadge.offsetMin = Vector2.zero;
        rtBadge.offsetMax = Vector2.zero;

        rowTemplate.SetActive(false);

        // Toast notification banner at top-center
        GameObject toast = CreateUIObject("AchievementToast", canvasTr);
        RectTransform tRt = toast.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.5f, 1f);
        tRt.anchorMax = new Vector2(0.5f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -24f);
        tRt.sizeDelta = new Vector2(620f, 78f);

        Image toastBg = toast.AddComponent<Image>();
        toastBg.sprite = solidWhiteSprite;
        toastBg.color = new Color(0.11f, 0.19f, 0.14f, 0.95f);
        toastBg.raycastTarget = false;

        TextMeshProUGUI toastTitle = CreateText("ToastTitle", toast.transform, "THÀNH TỰU MỞ KHÓA!", 20, TextAlignmentOptions.Left, new Color(1f, 0.88f, 0.30f));
        toastTitle.fontStyle = FontStyles.Bold;
        toastTitle.raycastTarget = false;
        RectTransform ttRt = toastTitle.rectTransform;
        ttRt.anchorMin = new Vector2(0f, 0.5f);
        ttRt.anchorMax = new Vector2(1f, 1f);
        ttRt.offsetMin = new Vector2(18f, 0f);
        ttRt.offsetMax = new Vector2(-18f, -6f);

        TextMeshProUGUI toastDesc = CreateText("ToastDesc", toast.transform, "", 16, TextAlignmentOptions.Left, Color.white);
        toastDesc.raycastTarget = false;
        RectTransform tdRt = toastDesc.rectTransform;
        tdRt.anchorMin = new Vector2(0f, 0f);
        tdRt.anchorMax = new Vector2(1f, 0.5f);
        tdRt.offsetMin = new Vector2(18f, 6f);
        tdRt.offsetMax = new Vector2(-18f, 0f);

        toast.SetActive(false);

        Sprite[] catIcons =
        {
            GetIcon("64x64_632"), // Slayer
            GetIcon("64x64_577"), // Species
            GetIcon("64x64_562"), // Survival
            GetIcon("64x64_8"),   // Level
            GetIcon("64x64_127"), // Score
            GetIcon("64x64_214"), // Scavenger
            GetIcon("64x64_120"), // Shop
            GetIcon("64x64_11")   // Mastery Trophy
        };

        achMgr.Configure(
            panel, openAchBtn, closeBtn, openBtnLabel, summaryTxt,
            content.transform, rowTemplate, allBtn, unlockedBtn, lockedBtn,
            toast, toastTitle, toastDesc, catIcons
        );
        panel.SetActive(false);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI layer
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 size, Color color)
    {
        GameObject panel = CreateUIObject(name, parent);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image img = panel.AddComponent<Image>();
        img.sprite = solidWhiteSprite;
        img.color = color;
        return panel;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, TextAlignmentOptions align, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        if (uiFont != null) tmp.font = uiFont;
        return tmp;
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 size, Color bgColor)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.sprite = solidWhiteSprite;
        img.color = bgColor;

        Button btn = go.AddComponent<Button>();
        TextMeshProUGUI txt = CreateText("Label", go.transform, label, 20, TextAlignmentOptions.Center, Color.white);
        txt.fontStyle = FontStyles.Bold;
        StretchFull(txt.rectTransform, 4f, 4f);
        return btn;
    }

    private static Button CreateIconButton(string name, Transform parent, string label, Sprite iconSprite, Vector2 size, Color bgColor)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        Image bg = go.AddComponent<Image>();
        bg.sprite = solidWhiteSprite;
        bg.color = bgColor;

        Button btn = go.AddComponent<Button>();

        GameObject iconGo = CreateUIObject("Icon", go.transform);
        RectTransform irt = iconGo.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 0.5f);
        irt.anchorMax = new Vector2(0f, 0.5f);
        irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(10f, 0f);
        irt.sizeDelta = new Vector2(46f, 46f);
        Image iconImg = iconGo.AddComponent<Image>();
        iconImg.sprite = iconSprite != null ? iconSprite : solidWhiteSprite;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TextMeshProUGUI txt = CreateText("Label", go.transform, label, 18, TextAlignmentOptions.Center, Color.white);
        txt.fontStyle = FontStyles.Bold;
        RectTransform trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(60f, 4f);
        trt.offsetMax = new Vector2(-8f, -4f);

        return btn;
    }

    private static void StretchFull(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }
}
