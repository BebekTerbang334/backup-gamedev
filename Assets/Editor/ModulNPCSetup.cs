using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menyusun scene sesuai "Modul Tutorial Unity: Kamera, NPC Berjalan & Dialog".
// Jalankan lewat menu Tools > Modul NPC > Setup Scene, lalu simpan scene (Ctrl+S).
// Aman dijalankan berulang: objek yang sudah ada dipakai ulang, tidak dibuat dobel.
public static class ModulNPCSetup
{
    const string IdleFbx = "Assets/Karakter/idle/Meshy_AI_Open_Arms_in_Batik_biped/Meshy_AI_Open_Arms_in_Batik_biped_Animation_Idle_11_withSkin.fbx";
    const string WalkFbx = "Assets/Karakter/walk/Meshy_AI_Open_Arms_in_Batik_biped/Meshy_AI_Open_Arms_in_Batik_biped_Animation_Walking_withSkin.fbx";
    const string NpcFolder = "Assets/NPC2";
    const string ControllerPath = NpcFolder + "/NPC2Controller.controller";
    const string NpcFbx = NpcFolder + "/NPC2.fbx";                    // model NPC dari Google Drive modul
    const string NpcMaterialPath = NpcFolder + "/New Material.mat";
    const float NpcScale = 0.76135f;                                  // nilai dari scene modul
    const float NpcHeight = 0.142f;
    const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    static readonly Vector3 PosTitikA = new Vector3(2.7f, 0f, 5.5f);
    static readonly Vector3 PosTitikB = new Vector3(2.7f, 0f, 1.5f);

    static readonly string[] DefaultLines =
    {
        "Om Swastiastu! Kamu orang baru di desa ini, ya?",
        "Namaku Made. Setiap pagi aku berjalan ke pura di ujung jalan.",
        "Hati-hati kalau pergi ke hutan sendirian setelah gelap...",
    };

    [MenuItem("Tools/Modul NPC/Setup Scene")]
    static void SetupMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Modul NPC", "Hentikan Play dulu sebelum menjalankan setup.", "OK");
            return;
        }

        if (!File.Exists(TmpSettingsPath))
        {
            ImportTmpEssentials();
            return;
        }

        Setup();
    }

    // ---------------------------------------------------------------- TMP Essentials (Bab 4.3 langkah 4)

    static void ImportTmpEssentials()
    {
        string pkg = Path.GetFullPath("Packages/com.unity.ugui") + "/Package Resources/TMP Essential Resources.unitypackage";
        if (!File.Exists(pkg))
        {
            EditorUtility.DisplayDialog("Modul NPC",
                "TMP Essential Resources tidak ditemukan. Import manual lewat Window > TextMeshPro > Import TMP Essential Resources, lalu jalankan menu ini lagi.", "OK");
            return;
        }

        AssetDatabase.importPackageCompleted += OnTmpImported;
        AssetDatabase.importPackageFailed += OnTmpFailed;
        Debug.Log("[Modul NPC] Mengimpor TMP Essential Resources... Setup lanjut otomatis setelah selesai. " +
                  "Kalau tidak lanjut, jalankan Tools > Modul NPC > Setup Scene sekali lagi.");
        UnityEditor.AssetPackage.Package.Import(pkg, false);
    }

    static void OnTmpImported(string packageName)
    {
        UnsubscribeTmp();
        EditorApplication.delayCall += Setup;
    }

    static void OnTmpFailed(string packageName, string error)
    {
        UnsubscribeTmp();
        Debug.LogError("[Modul NPC] Gagal mengimpor TMP Essential Resources: " + error);
    }

    static void UnsubscribeTmp()
    {
        AssetDatabase.importPackageCompleted -= OnTmpImported;
        AssetDatabase.importPackageFailed -= OnTmpFailed;
    }

    // ---------------------------------------------------------------- Setup utama

    static void Setup()
    {
        var log = new StringBuilder();

        AnimatorController controller = GetOrCreateController(log);
        if (controller == null) return;

        Undo.SetCurrentGroupName("Setup Modul NPC");
        int undoGroup = Undo.GetCurrentGroup();

        // Bab 2.2: Titik A dan Titik B
        Transform titikA = GetOrCreateEmpty("Titik A", PosTitikA, log);
        Transform titikB = GetOrCreateEmpty("Titik B", PosTitikB, log);

        // NPC2 (model Assets/NPC2/NPC2.fbx dari modul)
        GameObject npc = GetOrCreateNpc(titikA.position, log);
        if (npc == null) return;

        // Bab 2.4 + 3.4: controller terpasang, Apply Root Motion mati
        Animator animator = GetOrAdd<Animator>(npc);
        Undo.RecordObject(animator, "Atur Animator NPC2");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        // Bab 2.3: NPCPatrol
        NPCPatrol patrol = GetOrAdd<NPCPatrol>(npc);
        Undo.RecordObject(patrol, "Atur NPCPatrol");
        patrol.waypoints = new[] { titikA, titikB };

        // Bab 4.4 langkah 3: NPCDialogue
        NPCDialogue dialogue = GetOrAdd<NPCDialogue>(npc);
        Undo.RecordObject(dialogue, "Atur NPCDialogue");
        if (string.IsNullOrEmpty(dialogue.npcName)) dialogue.npcName = "Made";
        if (dialogue.lines == null || dialogue.lines.Length == 0) dialogue.lines = (string[])DefaultLines.Clone();

        // Bab 1: kamera mengikuti NPC2
        SetupCamera(npc.transform, log);

        // Bab 4.4 langkah 2: Tag Player di MC
        TagPlayer(log);

        // Bab 4.3, 4.4, 5: Canvas + kotak dialog
        SetupDialogUI(log);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = npc;

        Debug.Log("[Modul NPC] Setup selesai:\n" + log);
        EditorUtility.DisplayDialog("Modul NPC",
            "Setup selesai.\n\n" + log + "\nSimpan scene dengan Ctrl+S, lalu tekan Play.", "OK");
    }

    // ---------------------------------------------------------------- Bab 3: Animator Controller

    static AnimatorController GetOrCreateController(StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (existing != null)
        {
            log.AppendLine("- NPC2Controller sudah ada, dipakai ulang.");
            return existing;
        }

        AnimationClip idle = LoadClip(IdleFbx);
        AnimationClip walk = LoadClip(WalkFbx);
        if (idle == null || walk == null)
        {
            EditorUtility.DisplayDialog("Modul NPC", "Klip animasi idle/walk tidak ditemukan di Assets/Karakter.", "OK");
            return null;
        }

        if (!AssetDatabase.IsValidFolder(NpcFolder)) AssetDatabase.CreateFolder("Assets", "NPC2");

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("isWalking", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle_11", new Vector3(300f, 100f, 0f));
        idleState.motion = idle;
        AnimatorState walkState = sm.AddState("Walking", new Vector3(300f, 220f, 0f));
        walkState.motion = walk;
        sm.defaultState = idleState;

        // Bab 3.3: transisi tanpa Has Exit Time
        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "isWalking");

        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isWalking");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        log.AppendLine("- Dibuat " + ControllerPath + " (Idle_11 <-> Walking, parameter isWalking).");
        return controller;
    }

    static AnimationClip LoadClip(string fbxPath)
    {
        return AssetDatabase.LoadAllAssetRepresentationsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    // ---------------------------------------------------------------- Bab 2: NPC & titik

    static GameObject GetOrCreateNpc(Vector3 position, StringBuilder log)
    {
        GameObject npc = FindInScene("NPC2");
        if (npc != null)
        {
            log.AppendLine("- NPC2 sudah ada di scene, dipakai ulang.");
            return npc;
        }

        // Utamakan model NPC2 (Balinese Boy) dari modul; kalau tidak ada, pakai model karakter pemain
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(NpcFbx);
        bool modelModul = model != null;
        if (!modelModul) model = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        if (model == null)
        {
            EditorUtility.DisplayDialog("Modul NPC", "Model karakter tidak ditemukan:\n" + NpcFbx + "\n" + IdleFbx, "OK");
            return null;
        }

        npc = (GameObject)PrefabUtility.InstantiatePrefab(model, SceneManager.GetActiveScene());
        npc.name = "NPC2";
        Undo.RegisterCreatedObjectUndo(npc, "Buat NPC2");

        if (modelModul)
        {
            position.y = NpcHeight;
            npc.transform.localScale = Vector3.one * NpcScale;

            var material = AssetDatabase.LoadAssetAtPath<Material>(NpcMaterialPath);
            if (material != null)
            {
                foreach (var r in npc.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    if (mats.Length == 0) continue;
                    mats[0] = material;
                    r.sharedMaterials = mats;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            }
        }

        npc.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));
        PrefabUtility.RecordPrefabInstancePropertyModifications(npc.transform);
        log.AppendLine("- Dibuat NPC2 (" + (modelModul ? "model NPC2.fbx dari modul" : "model karakter pemain") + ") di Titik A.");
        return npc;
    }

    static Transform GetOrCreateEmpty(string name, Vector3 position, StringBuilder log)
    {
        GameObject go = FindInScene(name);
        if (go != null)
        {
            log.AppendLine("- " + name + " sudah ada, posisinya tidak diubah.");
            return go.transform;
        }

        go = new GameObject(name);
        go.transform.position = position;
        Undo.RegisterCreatedObjectUndo(go, "Buat " + name);
        log.AppendLine("- Dibuat " + name + " di " + position + ".");
        return go.transform;
    }

    // ---------------------------------------------------------------- Bab 1: kamera

    static void SetupCamera(Transform target, StringBuilder log)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            log.AppendLine("- PERHATIAN: tidak ada kamera ber-Tag MainCamera, CameraFollow tidak dipasang.");
            return;
        }

        CameraFollow follow = GetOrAdd<CameraFollow>(cam.gameObject);
        Undo.RecordObject(follow, "Atur CameraFollow");
        follow.target = target;
        follow.offset = new Vector3(0f, 2f, -4f);
        follow.smoothTime = 0.25f;
        follow.lookAtTarget = true;
        follow.lookOffset = new Vector3(0f, 1.5f, 0f);
        follow.rotateWithTarget = false;
        log.AppendLine("- CameraFollow di " + cam.name + ", Target = " + target.name + ".");
    }

    // ---------------------------------------------------------------- Bab 4.4: Tag Player

    static void TagPlayer(StringBuilder log)
    {
        GameObject tagged = AllInScene<Transform>().Select(t => t.gameObject).FirstOrDefault(g => g.CompareTag("Player"));
        if (tagged != null)
        {
            log.AppendLine("- MC ber-Tag Player: " + tagged.name + " (sudah ada).");
            return;
        }

        // MC = objek ber-PlayerMovement; utamakan yang punya Animator (badan karakter yang terlihat)
        List<PlayerMovement> movers = AllInScene<PlayerMovement>().ToList();
        PlayerMovement mc = movers.FirstOrDefault(m => m.GetComponent<Animator>() != null) ?? movers.FirstOrDefault();
        if (mc == null)
        {
            log.AppendLine("- PERHATIAN: tidak ada objek dengan PlayerMovement. Beri Tag Player ke MC secara manual.");
            return;
        }

        Undo.RecordObject(mc.gameObject, "Tag Player");
        mc.gameObject.tag = "Player";
        PrefabUtility.RecordPrefabInstancePropertyModifications(mc.gameObject);
        log.AppendLine("- Tag Player dipasang di MC: " + mc.gameObject.name + ".");
    }

    // ---------------------------------------------------------------- Bab 4.3 + Bab 5: UI dialog

    static void SetupDialogUI(StringBuilder log)
    {
        // Canvas
        DialogueManager manager = AllInScene<DialogueManager>().FirstOrDefault();
        GameObject canvasGO = manager != null ? manager.gameObject : FindInScene("Canvas");
        if (canvasGO == null || canvasGO.GetComponent<Canvas>() == null)
        {
            canvasGO = new GameObject("Canvas", typeof(RectTransform));
            canvasGO.layer = LayerMask.NameToLayer("UI");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Buat Canvas");
            log.AppendLine("- Dibuat Canvas.");
        }

        Canvas canvas = GetOrAdd<Canvas>(canvasGO);
        Undo.RecordObject(canvas, "Atur Canvas");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvasGO);
        Undo.RecordObject(scaler, "Atur Canvas Scaler");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GetOrAdd<GraphicRaycaster>(canvasGO);

        // EventSystem (project memakai Input System, jadi pakai InputSystemUIInputModule)
        if (!AllInScene<EventSystem>().Any())
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Buat EventSystem");
            log.AppendLine("- Dibuat EventSystem.");
        }

        // DialogPanel: top-stretch, Left 60, Right 60, Pos Y -30, Height 220, hitam A=200
        RectTransform panel = GetOrCreateUIChild(canvasGO.transform, "DialogPanel");
        SetRect(panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(-120f, 220f));
        Image image = GetOrAdd<Image>(panel.gameObject);
        Undo.RecordObject(image, "Atur DialogPanel");
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        image.type = Image.Type.Sliced;
        image.color = new Color32(0, 0, 0, 200);

        // NamaText: top-stretch, Left 30, Right 30, Pos Y -15, Height 50
        RectTransform nameRT = GetOrCreateUIChild(panel, "NamaText");
        SetRect(nameRT, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -15f), new Vector2(-60f, 50f));
        TextMeshProUGUI nameText = SetupText(nameRT.gameObject, "Made", 36f, new Color32(0xFF, 0xD5, 0x4F, 0xFF),
                                             TextAlignmentOptions.Left, TextWrappingModes.NoWrap);
        nameText.fontStyle = FontStyles.Bold;

        // DialogText: stretch-stretch, Left 30, Top 70, Right 30, Bottom 20
        RectTransform dialogRT = GetOrCreateUIChild(panel, "DialogText");
        Undo.RecordObject(dialogRT, "Atur DialogText");
        dialogRT.anchorMin = Vector2.zero;
        dialogRT.anchorMax = Vector2.one;
        dialogRT.pivot = new Vector2(0.5f, 0.5f);
        dialogRT.offsetMin = new Vector2(30f, 20f);    // Left, Bottom
        dialogRT.offsetMax = new Vector2(-30f, -70f);  // -Right, -Top
        TextMeshProUGUI dialogText = SetupText(dialogRT.gameObject, DefaultLines[0], 30f, Color.white,
                                               TextAlignmentOptions.TopLeft, TextWrappingModes.Normal);

        // DialogueManager di Canvas
        manager = GetOrAdd<DialogueManager>(canvasGO);
        Undo.RecordObject(manager, "Atur DialogueManager");
        manager.dialogPanel = panel.gameObject;
        manager.nameText = nameText;
        manager.dialogText = dialogText;
        log.AppendLine("- Canvas > DialogPanel > NamaText + DialogText siap, DialogueManager terhubung.");
    }

    static TextMeshProUGUI SetupText(GameObject go, string text, float size, Color color,
                                     TextAlignmentOptions alignment, TextWrappingModes wrapping)
    {
        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(go);
        Undo.RecordObject(tmp, "Atur " + go.name);
        if (tmp.font == null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = wrapping;
        return tmp;
    }

    static RectTransform GetOrCreateUIChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null && existing is RectTransform rt) return rt;

        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Buat " + name);
        return (RectTransform)go.transform;
    }

    static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        Undo.RecordObject(rt, "Atur " + rt.name);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;
    }

    // ---------------------------------------------------------------- helper

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c != null) return c;
        return Undo.AddComponent<T>(go);
    }

    static IEnumerable<T> AllInScene<T>() where T : Component
    {
        return SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true));
    }

    static GameObject FindInScene(string name)
    {
        return AllInScene<Transform>().Select(t => t.gameObject).FirstOrDefault(g => g.name == name);
    }
}
