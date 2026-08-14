using System.IO;
using System.Text;
using UdonSharp;
using UdonSharp.Compiler;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.Udon;

public static class EscalatorTestSceneSetup
{
    private const string ScenePath = "Assets/Scenes/VRCDefaultWorldScene.unity";
    private const string RootName = "EscalatorSystem";
    private const string BasePath = "Assets/EscalatorTestSystem";
    private const int StepCount = 28;

    [MenuItem("Tools/Escalator Test/Setup Basic Escalator")]
    public static void Setup()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!EnsureProgramAssets())
        {
            return;
        }

        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        EnsureFolders();
        Material stepMaterial = CreateMaterial(BasePath + "/Materials/Escalator_Steps.mat", new Color(0.18f, 0.22f, 0.28f));
        Material floorMaterial = CreateMaterial(BasePath + "/Materials/Escalator_StaticFloor.mat", new Color(0.28f, 0.31f, 0.34f));
        Material triggerMaterial = CreateMaterial(BasePath + "/Materials/Escalator_TriggerGuide.mat", new Color(0.1f, 0.75f, 0.45f, 0.2f));

        GameObject root = new GameObject(RootName);
        root.transform.position = new Vector3(7f, 0f, 8f);

        GameObject controllerObject = CreateChild(root.transform, "EscalatorController");
        GameObject staticCollision = CreateChild(root.transform, "StaticCollision");
        GameObject visualSteps = CreateChild(root.transform, "VisualSteps");
        GameObject passengerVolumeObject = CreateChild(root.transform, "PassengerVolume");
        GameObject debugCanvasObject = CreateRectChild(root.transform, "DebugCanvas");

        Transform lowerEntry = CreatePoint(controllerObject.transform, "LowerEntryPoint", new Vector3(0f, 0.18f, -2.2f));
        Transform slopeStart = CreatePoint(controllerObject.transform, "SlopeStartPoint", new Vector3(0f, 0.18f, -1.25f));
        Transform slopeEnd = CreatePoint(controllerObject.transform, "SlopeEndPoint", new Vector3(0f, 2.35f, 1.25f));
        Transform upperExit = CreatePoint(controllerObject.transform, "UpperExitPoint", new Vector3(0f, 2.35f, 2.2f));

        CreateStaticBox(staticCollision.transform, "LowerLanding", new Vector3(0f, -0.08f, -2.05f), Quaternion.identity, new Vector3(3.2f, 0.25f, 1.2f), floorMaterial);
        CreateStaticBox(staticCollision.transform, "UpperLanding", new Vector3(0f, 2.09f, 2.05f), Quaternion.identity, new Vector3(3.2f, 0.25f, 1.2f), floorMaterial);
        CreateInclineBox(staticCollision.transform, "InclineFloor", slopeStart.position, slopeEnd.position, 3.2f, 0.22f, floorMaterial);

        BoxCollider passengerVolume = passengerVolumeObject.AddComponent<BoxCollider>();
        passengerVolume.isTrigger = true;
        passengerVolume.size = new Vector3(3.4f, 3.0f, 5.2f);
        passengerVolumeObject.transform.localPosition = new Vector3(0f, 1.25f, 0f);

        GameObject triggerGuide = GameObject.CreatePrimitive(PrimitiveType.Cube);
        triggerGuide.name = "TriggerGuide_VisualOnly";
        triggerGuide.transform.SetParent(passengerVolumeObject.transform, false);
        triggerGuide.transform.localPosition = Vector3.zero;
        triggerGuide.transform.localScale = passengerVolume.size;
        triggerGuide.GetComponent<Renderer>().sharedMaterial = triggerMaterial;
        Object.DestroyImmediate(triggerGuide.GetComponent<Collider>());

        Transform[] steps = new Transform[StepCount];
        for (int i = 0; i < StepCount; i++)
        {
            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "Step_" + i.ToString("00");
            step.transform.SetParent(visualSteps.transform, false);
            step.transform.localScale = new Vector3(3.0f, 0.12f, 0.34f);
            step.GetComponent<Renderer>().sharedMaterial = stepMaterial;
            Object.DestroyImmediate(step.GetComponent<Collider>());
            steps[i] = step.transform;
        }

        EscalatorVisualController visualController = GetOrAddUdonSharp<EscalatorVisualController>(controllerObject);
        visualController.steps = steps;
        visualController.lowerEntryPoint = lowerEntry;
        visualController.slopeStartPoint = slopeStart;
        visualController.slopeEndPoint = slopeEnd;
        visualController.upperExitPoint = upperExit;
        visualController.escalatorSpeed = 0.55f;
        visualController.reverseDirection = false;
        visualController.movingWalkwayMode = false;
        visualController.hiddenReturnDepth = 0.8f;
        visualController.hideStepsOnReturn = true;
        visualController.visualEnabled = true;

        EscalatorPassengerCarrier carrier = GetOrAddUdonSharp<EscalatorPassengerCarrier>(passengerVolumeObject);
        carrier.escalator = visualController;
        carrier.passengerVolume = passengerVolume;
        carrier.carrierEnabled = true;
        carrier.carrySpeedOverride = 0f;
        carrier.carryWhileAirborne = false;
        carrier.triggerGraceSeconds = 0.18f;
        carrier.exitVelocityFadeSeconds = 0.12f;
        carrier.jumpDetachSeconds = 0.18f;
        carrier.maximumCarrySpeed = 1.25f;
        carrier.includeVerticalCarry = true;

        Text debugText = CreateDebugCanvas(debugCanvasObject.transform);
        EscalatorDebugPanel debugPanel = GetOrAddUdonSharp<EscalatorDebugPanel>(debugCanvasObject);
        debugPanel.visualController = visualController;
        debugPanel.carrier = carrier;
        debugPanel.debugText = debugText;
        debugPanel.refreshSeconds = 0.25f;

        SetBackingSyncMethod(visualController, VRC.SDKBase.Networking.SyncType.None);
        SetBackingSyncMethod(carrier, VRC.SDKBase.Networking.SyncType.None);
        SetBackingSyncMethod(debugPanel, VRC.SDKBase.Networking.SyncType.None);
        CopyProxyToUdon(visualController);
        CopyProxyToUdon(carrier);
        CopyProxyToUdon(debugPanel);

        WriteDocumentation();

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[EscalatorTest] Basic escalator setup completed.");
    }

    private static bool EnsureProgramAssets()
    {
        EnsureFolders();
        bool created = false;
        created |= CreateProgramAssetIfMissing<EscalatorVisualController>(
            BasePath + "/Scripts/EscalatorVisualController.cs",
            BasePath + "/Scripts/EscalatorVisualController.asset");
        created |= CreateProgramAssetIfMissing<EscalatorPassengerCarrier>(
            BasePath + "/Scripts/EscalatorPassengerCarrier.cs",
            BasePath + "/Scripts/EscalatorPassengerCarrier.asset");
        created |= CreateProgramAssetIfMissing<EscalatorDebugPanel>(
            BasePath + "/Scripts/EscalatorDebugPanel.cs",
            BasePath + "/Scripts/EscalatorDebugPanel.asset");

        if (created)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EscalatorTest] Program assets were created. Run setup again after Unity imports them.");
            return false;
        }

        UdonSharpCompilerV1.CompileSync(new UdonSharpCompileOptions { IsEditorBuild = true });
        if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
        {
            Debug.LogError("[EscalatorTest] UdonSharp compile failed. Check Console.");
            return false;
        }

        return true;
    }

    private static bool CreateProgramAssetIfMissing<T>(string sourcePath, string assetPath) where T : UdonSharpBehaviour
    {
        if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath) != null)
        {
            return false;
        }

        MonoScript sourceScript = AssetDatabase.LoadAssetAtPath<MonoScript>(sourcePath);
        if (sourceScript == null)
        {
            Debug.LogError("[EscalatorTest] Source script missing: " + sourcePath);
            return false;
        }

        UdonSharpProgramAsset programAsset = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        programAsset.sourceCsScript = sourceScript;
        AssetDatabase.CreateAsset(programAsset, assetPath);
        return true;
    }

    private static T GetOrAddUdonSharp<T>(GameObject gameObject) where T : UdonSharpBehaviour
    {
        T existing = gameObject.GetComponent<T>();
        if (existing != null && HasValidUdonSharpProgram(existing))
        {
            return existing;
        }

        if (existing != null)
        {
            UdonSharpEditorUtility.DestroyImmediate(existing);
        }

        return gameObject.AddUdonSharpComponent<T>();
    }

    private static bool HasValidUdonSharpProgram(UdonSharpBehaviour behaviour)
    {
        if (UdonSharpEditorUtility.GetUdonSharpProgramAsset(behaviour) == null)
        {
            return false;
        }

        UdonBehaviour backingBehaviour = UdonSharpEditorUtility.GetBackingUdonBehaviour(behaviour);
        return backingBehaviour != null && backingBehaviour.programSource != null;
    }

    private static void SetBackingSyncMethod(UdonSharpBehaviour behaviour, VRC.SDKBase.Networking.SyncType syncType)
    {
        UdonBehaviour backingBehaviour = UdonSharpEditorUtility.GetBackingUdonBehaviour(behaviour);
        if (backingBehaviour == null)
        {
            return;
        }

        backingBehaviour.SyncMethod = syncType;
        EditorUtility.SetDirty(backingBehaviour);
    }

    private static void CopyProxyToUdon(UdonSharpBehaviour behaviour)
    {
        try
        {
            UdonSharpEditorUtility.CopyProxyToUdon(behaviour);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[EscalatorTest] Proxy copy deferred: " + exception.Message);
        }
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets", "EscalatorTestSystem");
        CreateFolderIfMissing(BasePath, "Scripts");
        CreateFolderIfMissing(BasePath, "Editor");
        CreateFolderIfMissing(BasePath, "Materials");
        CreateFolderIfMissing(BasePath, "Documentation");
        CreateFolderIfMissing(BasePath, "Legacy");
        CreateFolderIfMissing(BasePath + "/Legacy", "MovingElevatorFailedTest");
    }

    private static void CreateFolderIfMissing(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static GameObject CreateChild(Transform parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = Vector3.zero;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;
        return child;
    }

    private static GameObject CreateRectChild(Transform parent, string name)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        child.transform.localPosition = Vector3.zero;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;
        return child;
    }

    private static Transform CreatePoint(Transform parent, string name, Vector3 localPosition)
    {
        GameObject point = CreateChild(parent, name);
        point.transform.localPosition = localPosition;
        return point.transform;
    }

    private static void CreateStaticBox(Transform parent, string name, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localRotation = localRotation;
        box.transform.localScale = localScale;
        box.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void CreateInclineBox(Transform parent, string name, Vector3 start, Vector3 end, float width, float thickness, Material material)
    {
        Vector3 center = (start + end) * 0.5f;
        Vector3 direction = end - start;
        float length = Mathf.Max(0.1f, direction.magnitude);
        Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        Vector3 localCenter = parent.InverseTransformPoint(center + new Vector3(0f, -0.16f, 0f));
        CreateStaticBox(parent, name, localCenter, rotation, new Vector3(width, thickness, length), material);
    }

    private static Text CreateDebugCanvas(Transform parent)
    {
        parent.localPosition = new Vector3(2.3f, 1.8f, -1.5f);
        parent.localRotation = Quaternion.Euler(0f, -35f, 0f);
        parent.localScale = Vector3.one * 0.003f;

        Canvas canvas = parent.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        parent.gameObject.AddComponent<CanvasScaler>();
        parent.gameObject.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = parent.gameObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(760f, 520f);

        GameObject textObject = new GameObject("DebugText", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(720f, 480f);
        textRect.anchoredPosition = Vector2.zero;

        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.alignment = TextAnchor.UpperLeft;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static Material CreateMaterial(string path, Color color)
    {
        string directory = Path.GetDirectoryName(path);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void WriteDocumentation()
    {
        Encoding utf8 = new UTF8Encoding(false);

        File.WriteAllText(BasePath + "/Documentation/SETUP_KR.md",
            "# VRChat 자연스러운 에스컬레이터 테스트 시스템 작업지시서\n\n" +
            "## 목적\n\n" +
            "움직이는 Collider에 플레이어가 밀리며 위로 튀는 문제를 피하기 위해, 실제 충돌 바닥은 고정하고 보이는 계단만 움직이는 구조로 에스컬레이터를 테스트한다.\n\n" +
            "## 핵심 원칙\n\n" +
            "- StaticCollision의 바닥 Collider만 실제로 밟는다.\n" +
            "- VisualSteps의 계단에는 Collider를 두지 않는다.\n" +
            "- PassengerVolume 안에 있는 로컬 플레이어에게만 이동 방향 속도를 보정한다.\n" +
            "- TeleportTo, Station, VRCObjectSync는 사용하지 않는다.\n" +
            "- 보이는 계단 위치는 Networking.GetServerTimeInSeconds() 기준으로 계산한다.\n\n" +
            "## 주요 인스펙터 항목\n\n" +
            "- Escalator Speed: 계단 이동 속도\n" +
            "- Reverse Direction: 상행/하행 방향 전환\n" +
            "- Moving Walkway Mode: 무빙워크 모드 비교\n" +
            "- Carrier Enabled: 플레이어 운반 켜기/끄기\n" +
            "- Carry Speed Override: 0이면 시각 계단 속도 사용\n" +
            "- Maximum Carry Speed: 운반 속도 상한\n" +
            "- Include Vertical Carry: 경사 방향 위/아래 성분 포함 여부\n", utf8);

        File.WriteAllText(BasePath + "/Documentation/TEST_CHECKLIST_KR.md",
            "# VRChat 에스컬레이터 테스트 체크리스트\n\n" +
            "## Unity 확인\n\n" +
            "- Console에 C# 컴파일 에러가 없는지 확인한다.\n" +
            "- EscalatorSystem이 씬에 1개만 있는지 확인한다.\n" +
            "- VisualSteps 하위 계단에 Collider가 붙어 있지 않은지 확인한다.\n" +
            "- StaticCollision 하위 바닥에는 Collider가 있고 Trigger가 꺼져 있는지 확인한다.\n" +
            "- PassengerVolume Collider는 Trigger가 켜져 있는지 확인한다.\n\n" +
            "## 플레이 테스트\n\n" +
            "- 에스컬레이터에 올라섰을 때 위로 툭툭 튀지 않는지 확인한다.\n" +
            "- 이동 중 좌우로 걸어도 입력이 먹히는지 확인한다.\n" +
            "- 점프했을 때 강제로 끌려가지 않는지 확인한다.\n" +
            "- 2명 이상이 동시에 탑승했을 때 각자 자연스럽게 이동하는지 확인한다.\n" +
            "- 늦게 들어온 플레이어도 계단 위치가 현재 주기에 맞춰 보이는지 확인한다.\n", utf8);

        File.WriteAllText(BasePath + "/Documentation/IMPLEMENTATION_NOTES_KR.md",
            "# 구현 메모\n\n" +
            "실제 충돌면은 고정하고, 에스컬레이터 계단은 시각 요소로만 반복 이동시킨다. 이렇게 하면 움직이는 물리 Collider가 플레이어 캡슐을 밀어 올리는 문제를 피할 수 있다.\n\n" +
            "계단 Transform을 네트워크로 보내지 않는다. 모든 클라이언트가 같은 경로와 같은 속도를 가지고 서버 시간 기준으로 현재 계단 위치를 계산한다.\n\n" +
            "플레이어 운반은 반복 TeleportTo 대신 SetVelocity로 처리한다. 이전 프레임에 넣었던 운반 속도를 먼저 빼고 새 운반 속도를 다시 더해서 속도 누적을 줄였다.\n\n" +
            "매우 빠른 속도에서는 VRChat 이동/접지 판정 때문에 어색할 수 있으므로, 기본 속도 0.55에서 시작해 0.35~0.75 범위로 조정한다.\n", utf8);
    }

    private static void WriteDocumentationLegacy()
    {
        File.WriteAllText(BasePath + "/Documentation/SETUP_KR.md",
            "# Escalator Test System\n\n" +
            "- 실제 충돌면은 StaticCollision 아래 고정 Collider입니다.\n" +
            "- VisualSteps는 Collider 없이 서버 시간 기반으로만 움직입니다.\n" +
            "- PassengerVolume 안의 로컬 플레이어에게만 SetVelocity 기반 carry를 적용합니다.\n" +
            "- TeleportTo, Station, VRCObjectSync는 사용하지 않습니다.\n");

        File.WriteAllText(BasePath + "/Documentation/TEST_CHECKLIST_KR.md",
            "# Test Checklist\n\n" +
            "- Desktop 1인: 가만히 서서 상승\n" +
            "- Desktop 1인: 위/아래 방향 걷기\n" +
            "- VR 1인: 고개/몸 회전 자유 확인\n" +
            "- 2인 이상: 동시 탑승 확인\n" +
            "- Late Joiner: 계단 위치 일치 확인\n" +
            "- Console Error 0 확인\n");

        File.WriteAllText(BasePath + "/Documentation/IMPLEMENTATION_NOTES_KR.md",
            "# Implementation Notes\n\n" +
            "- 고정 경사 Collider와 시각 계단을 분리했습니다.\n" +
            "- 계단 Transform은 네트워크 동기화하지 않고 서버 시간으로 재계산합니다.\n" +
            "- 플레이어 운반은 이전 carry velocity를 제거한 뒤 새 carry velocity를 더해 누적 가속을 방지합니다.\n" +
            "- 움직이는 Collider와 반복 TeleportTo는 사용하지 않습니다.\n");
    }
}
