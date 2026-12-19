using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace SlendytubbiesFunMod
{
    [BepInPlugin("com.yourname.slendytubbiesfun", "Slendytubbies Fun Mod", "1.2.0")]
    public class MainMod : BaseUnityPlugin
    {
        public static MainMod Instance;

        private bool showMenu = true;
        private Rect windowRect = new Rect(20, 20, 350, 540);
        private Vector2 scrollPos = Vector2.zero;

        private bool tabPlayer = true;
        private bool subTabPlayer = true;
        private bool subTabBodycam = false;

        private bool tabAI = false;
        private bool tabServer = false;
        private bool tabWorld = false;

        public static bool godMode = false;
        private bool noClip = false;
        private float noClipSpeed = 15f;
        private string noClipSpeedStr = "15";

        private float speedMultiplier = 1f;
        private float jumpMultiplier = 1f;
        private string playerFovStr = "82";
        private float customPlayerFov = 82f;
        private bool overridePlayerFov = false;

        private string bodycamBaseFovStr = "82";
        private string bodycamSprintFovStr = "90";
        private string bodycamZoomFovStr = "42";

        private bool fpsDefaultsSaved = false;
        private float fpsWalk = 4.5f, fpsRun = 8f, fpsJump = 1.2f;

        private bool bodyDefaultsSaved = false;
        private float bodyWalk = 3.2f, bodySprint = 6f, bodyCrouch = 1.7f, bodyJump = 0.9f;

        private bool freezeMonster = false;
        private bool showMonsterDistance = true;

        private string aiWidthStr = "1";
        private string aiHeightStr = "1";
        private string aiUniformStr = "1";
        private string aiSpeedStr = "1";
        private string aiKillSpeedStr = "1.1";
        private string aiKillDistStr = "1.9";
        private string aiCloneCountStr = "1";

        private float aiWidth = 1f;
        private float aiHeight = 1f;
        private float aiUniform = 1f;
        private float aiSpeedMult = 1f;
        private float aiKillDelay = 1.1f;
        private float aiKillDist = 1.9f;

        private bool monsterDefaultsSaved = false;
        private float defaultMonsterWalk = 2.8f, defaultMonsterChase = 4.8f;

        private TinkyWinkyAI cachedMainAI;
        private List<GameObject> spawnedClones = new List<GameObject>();

        private string collectedCustardsStr = "0";
        private string totalCustardsStr = "10";

        private void Awake()
        {
            Instance = this;
            gameObject.AddComponent<InfoConsole>();

            var harmony = new Harmony("com.yourname.slendytubbiesfun");
            harmony.PatchAll();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Insert))
            {
                showMenu = !showMenu;
                Cursor.visible = showMenu;
                Cursor.lockState = showMenu ? CursorLockMode.None : CursorLockMode.Locked;
            }

            if (TinkyWinkyAI.Instance != null)
            {
                cachedMainAI = TinkyWinkyAI.Instance;
            }

            ApplyPlayerStats();
            ApplyMonsterStats();

            if (noClip)
            {
                HandleNoClip();
            }
        }

        private void ApplyPlayerStats()
        {
            var fps = FindFirstObjectByType<FPSController>();
            if (fps != null)
            {
                if (!fpsDefaultsSaved)
                {
                    fpsWalk = fps.walkSpeed;
                    fpsRun = fps.runSpeed;
                    fpsJump = fps.jumpHeight;
                    fpsDefaultsSaved = true;
                }
                fps.walkSpeed = fpsWalk * speedMultiplier;
                fps.runSpeed = fpsRun * speedMultiplier;
                fps.jumpHeight = fpsJump * jumpMultiplier;

                if (overridePlayerFov && fps.playerCamera != null)
                {
                    fps.playerCamera.fieldOfView = customPlayerFov;
                }
            }

            var bodycam = FindFirstObjectByType<BodycamController>();
            if (bodycam != null)
            {
                if (!bodyDefaultsSaved)
                {
                    bodyWalk = bodycam.walkSpeed;
                    bodySprint = bodycam.sprintSpeed;
                    bodyCrouch = bodycam.crouchSpeed;
                    bodyJump = bodycam.jumpHeight;
                    bodyDefaultsSaved = true;
                }
                bodycam.walkSpeed = bodyWalk * speedMultiplier;
                bodycam.sprintSpeed = bodySprint * speedMultiplier;
                bodycam.crouchSpeed = bodyCrouch * speedMultiplier;
                bodycam.jumpHeight = bodyJump * jumpMultiplier;
            }

            if (overridePlayerFov && fps == null && Camera.main != null && bodycam == null)
            {
                Camera.main.fieldOfView = customPlayerFov;
            }
        }

        private void ApplyMonsterStats()
        {
            var tinky = cachedMainAI;
            if (tinky != null)
            {
                ApplyStatsToAI(tinky);
            }

            for (int i = spawnedClones.Count - 1; i >= 0; i--)
            {
                if (spawnedClones[i] == null)
                {
                    spawnedClones.RemoveAt(i);
                    continue;
                }
                var cloneAI = spawnedClones[i].GetComponent<TinkyWinkyAI>();
                if (cloneAI != null)
                {
                    ApplyStatsToAI(cloneAI);
                }
            }
        }

        private void ApplyStatsToAI(TinkyWinkyAI tinky)
        {
            if (!monsterDefaultsSaved)
            {
                defaultMonsterWalk = tinky.baseWalkSpeed;
                defaultMonsterChase = tinky.baseChaseSpeed;
                monsterDefaultsSaved = true;
            }

            tinky.baseWalkSpeed = defaultMonsterWalk * aiSpeedMult;
            tinky.baseChaseSpeed = defaultMonsterChase * aiSpeedMult;
            tinky.stareDelayBeforeJump = aiKillDelay;
            tinky.killDistance = aiKillDist;
            tinky.transform.localScale = new Vector3(aiWidth * aiUniform, aiHeight * aiUniform, aiWidth * aiUniform);

            if (freezeMonster)
            {
                tinky.isActivated = false;
                tinky.currentState = TinkyWinkyAI.SlenderState.Dormant;
            }
        }

        private void OnGUI()
        {
            if (showMonsterDistance && cachedMainAI != null && cachedMainAI.gameObject.activeInHierarchy)
            {
                float dist = cachedMainAI.distanceToPlayer;
                string status = cachedMainAI.isActivated ? $"{dist:F1}m" : "Dormant";
                GUI.Label(new Rect(15, Screen.height - 35, 300, 30), $"<b>Tinky Winky: {status}</b>");
            }

            if (!showMenu) return;

            windowRect = GUI.Window(0, windowRect, DrawMenu, "Slendytubbies Console");
        }

        private void DrawMenu(int id)
        {
            scrollPos = GUILayout.BeginScrollView(scrollPos);

            if (GUILayout.Button("Player Settings"))
                tabPlayer = !tabPlayer;

            if (tabPlayer)
            {
                GUILayout.BeginVertical("box");

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Player Settings"))
                {
                    subTabPlayer = true;
                    subTabBodycam = false;
                }
                if (GUILayout.Button("BodyCam Settings"))
                {
                    subTabPlayer = false;
                    subTabBodycam = true;
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(5);

                if (subTabPlayer)
                {
                    godMode = GUILayout.Toggle(godMode, " God Mode");

                    bool newNoClip = GUILayout.Toggle(noClip, " NoClip");
                    if (newNoClip != noClip)
                    {
                        noClip = newNoClip;
                        SetCharacterController(!noClip);
                    }

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("NoClip Speed:", GUILayout.Width(100));
                    noClipSpeedStr = GUILayout.TextField(noClipSpeedStr, GUILayout.Width(80));
                    if (GUILayout.Button("Apply"))
                    {
                        if (TryParseFloat(noClipSpeedStr, out float val))
                            noClipSpeed = Mathf.Max(0.1f, val);
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Player FOV:", GUILayout.Width(100));
                    playerFovStr = GUILayout.TextField(playerFovStr, GUILayout.Width(80));
                    if (GUILayout.Button("Apply"))
                    {
                        if (TryParseFloat(playerFovStr, out float val))
                        {
                            customPlayerFov = Mathf.Clamp(val, 30f, 150f);
                            overridePlayerFov = true;
                        }
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Label($"Player Speed: {speedMultiplier:F1}x");
                    speedMultiplier = GUILayout.HorizontalSlider(speedMultiplier, 0.5f, 5f);

                    GUILayout.Label($"Jump Height: {jumpMultiplier:F1}x");
                    jumpMultiplier = GUILayout.HorizontalSlider(jumpMultiplier, 0.5f, 5f);

                    if (GUILayout.Button("Reset Player Stats"))
                    {
                        speedMultiplier = 1f;
                        jumpMultiplier = 1f;
                        noClipSpeed = 15f;
                        noClipSpeedStr = "15";
                        overridePlayerFov = false;
                    }
                }

                if (subTabBodycam)
                {
                    var bodycam = FindFirstObjectByType<BodycamController>();
                    if (bodycam == null)
                    {
                        GUILayout.Label("BodycamController not found in scene.");
                    }
                    else
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Base FOV:", GUILayout.Width(100));
                        bodycamBaseFovStr = GUILayout.TextField(bodycamBaseFovStr, GUILayout.Width(80));
                        if (GUILayout.Button("Apply"))
                        {
                            if (TryParseFloat(bodycamBaseFovStr, out float val))
                                bodycam.baseFOV = Mathf.Clamp(val, 30f, 150f);
                        }
                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Sprint FOV:", GUILayout.Width(100));
                        bodycamSprintFovStr = GUILayout.TextField(bodycamSprintFovStr, GUILayout.Width(80));
                        if (GUILayout.Button("Apply"))
                        {
                            if (TryParseFloat(bodycamSprintFovStr, out float val))
                                bodycam.sprintFOV = Mathf.Clamp(val, 30f, 150f);
                        }
                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Zoom FOV:", GUILayout.Width(100));
                        bodycamZoomFovStr = GUILayout.TextField(bodycamZoomFovStr, GUILayout.Width(80));
                        if (GUILayout.Button("Apply"))
                        {
                            if (TryParseFloat(bodycamZoomFovStr, out float val))
                                bodycam.zoomFOV = Mathf.Clamp(val, 10f, 120f);
                        }
                        GUILayout.EndHorizontal();

                        if (GUILayout.Button("Toggle Flashlight"))
                        {
                            bodycam.ToggleFlashlight();
                        }
                    }
                }

                GUILayout.EndVertical();
            }

            if (GUILayout.Button("AI Settings"))
                tabAI = !tabAI;

            if (tabAI)
            {
                GUILayout.BeginVertical("box");

                freezeMonster = GUILayout.Toggle(freezeMonster, " Freeze AI");
                showMonsterDistance = GUILayout.Toggle(showMonsterDistance, " Show Distance");

                GUILayout.BeginHorizontal();
                GUILayout.Label("Width (X/Z):", GUILayout.Width(110));
                aiWidthStr = GUILayout.TextField(aiWidthStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (TryParseFloat(aiWidthStr, out float val)) aiWidth = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Height (Y):", GUILayout.Width(110));
                aiHeightStr = GUILayout.TextField(aiHeightStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (TryParseFloat(aiHeightStr, out float val)) aiHeight = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Scale (All):", GUILayout.Width(110));
                aiUniformStr = GUILayout.TextField(aiUniformStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (TryParseFloat(aiUniformStr, out float val)) aiUniform = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("AI Speed (x):", GUILayout.Width(110));
                aiSpeedStr = GUILayout.TextField(aiSpeedStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (TryParseFloat(aiSpeedStr, out float val)) aiSpeedMult = Mathf.Max(0f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Kill Delay (s):", GUILayout.Width(110));
                aiKillSpeedStr = GUILayout.TextField(aiKillSpeedStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (TryParseFloat(aiKillSpeedStr, out float val)) aiKillDelay = Mathf.Max(0f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Kill Distance:", GUILayout.Width(110));
                aiKillDistStr = GUILayout.TextField(aiKillDistStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (TryParseFloat(aiKillDistStr, out float val)) aiKillDist = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(5);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Clone Count:", GUILayout.Width(110));
                aiCloneCountStr = GUILayout.TextField(aiCloneCountStr, GUILayout.Width(70));
                if (GUILayout.Button("Spawn"))
                {
                    if (int.TryParse(aiCloneCountStr, out int count))
                        SpawnAIClones(Mathf.Clamp(count, 1, 50));
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Kill AI"))
                {
                    if (cachedMainAI != null)
                        cachedMainAI.gameObject.SetActive(false);
                }
                if (GUILayout.Button("Restore AI"))
                {
                    if (cachedMainAI != null)
                        cachedMainAI.gameObject.SetActive(true);
                }
                GUILayout.EndHorizontal();

                if (spawnedClones.Count > 0 && GUILayout.Button($"Destroy Clones ({spawnedClones.Count})"))
                {
                    foreach (var c in spawnedClones)
                    {
                        if (c != null) Destroy(c);
                    }
                    spawnedClones.Clear();
                }

                GUILayout.EndVertical();
            }

            if (GUILayout.Button("Server Settings"))
                tabServer = !tabServer;

            if (tabServer)
            {
                GUILayout.BeginVertical("box");

                if (GUILayout.Button("Collect All Custards"))
                {
                    CollectAllCustards();
                }

                GUILayout.Space(5);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Set Collected:", GUILayout.Width(110));
                collectedCustardsStr = GUILayout.TextField(collectedCustardsStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (int.TryParse(collectedCustardsStr, out int val))
                    {
                        TubbyCustard.collectedCustardsCount = Mathf.Max(0, val);
                        CustardUIController.UpdateHUDCounter();
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label("Set Required:", GUILayout.Width(110));
                totalCustardsStr = GUILayout.TextField(totalCustardsStr, GUILayout.Width(70));
                if (GUILayout.Button("Apply"))
                {
                    if (int.TryParse(totalCustardsStr, out int val))
                    {
                        TubbyCustard.totalCustardsCount = Mathf.Max(1, val);
                        CustardUIController.UpdateHUDCounter();
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.EndVertical();
            }

            if (GUILayout.Button("World Settings"))
                tabWorld = !tabWorld;

            if (tabWorld)
            {
                GUILayout.BeginVertical("box");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Day")) SetTimeOfDay(DayNightController.TimeOfDay.Day);
                if (GUILayout.Button("Dusk")) SetTimeOfDay(DayNightController.TimeOfDay.Dusk);
                if (GUILayout.Button("Night")) SetTimeOfDay(DayNightController.TimeOfDay.Night);
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        private void SpawnAIClones(int count)
        {
            if (cachedMainAI == null) return;

            var prop = AccessTools.Property(typeof(TinkyWinkyAI), "Instance");
            var originalInstance = cachedMainAI;

            for (int i = 0; i < count; i++)
            {
                prop?.SetValue(null, null, null);

                Vector3 offset = new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
                GameObject clone = Instantiate(originalInstance.gameObject, originalInstance.transform.position + offset, originalInstance.transform.rotation);
                clone.SetActive(true);

                var cloneAI = clone.GetComponent<TinkyWinkyAI>();
                if (cloneAI != null)
                {
                    cloneAI.isActivated = originalInstance.isActivated;
                    cloneAI.currentState = originalInstance.currentState;
                }

                spawnedClones.Add(clone);
            }

            prop?.SetValue(null, originalInstance, null);
        }

        private void CollectAllCustards()
        {
            var custards = TubbyCustard.allActiveCustards.ToArray();
            foreach (var custard in custards)
            {
                if (custard != null && !custard.isCollected)
                {
                    custard.Collect();
                }
            }
        }

        private void SetTimeOfDay(DayNightController.TimeOfDay mode)
        {
            var dnc = FindFirstObjectByType<DayNightController>();
            if (dnc != null) dnc.ApplyTimeOfDay(mode);
        }

        private GameObject GetLocalPlayer()
        {
            var fps = FindFirstObjectByType<FPSController>();
            if (fps != null) return fps.gameObject;

            var bodycam = FindFirstObjectByType<BodycamController>();
            if (bodycam != null) return bodycam.gameObject;

            return GameObject.FindGameObjectWithTag("Player");
        }

        private void SetCharacterController(bool enabledState)
        {
            var player = GetLocalPlayer();
            if (player == null) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = enabledState;
        }

        private void HandleNoClip()
        {
            var player = GetLocalPlayer();
            if (player == null || Camera.main == null) return;

            Transform cam = Camera.main.transform;
            Vector3 moveDir = Vector3.zero;

            if (Input.GetKey(KeyCode.W)) moveDir += cam.forward;
            if (Input.GetKey(KeyCode.S)) moveDir -= cam.forward;
            if (Input.GetKey(KeyCode.D)) moveDir += cam.right;
            if (Input.GetKey(KeyCode.A)) moveDir -= cam.right;
            if (Input.GetKey(KeyCode.Space)) moveDir += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl)) moveDir -= Vector3.up;

            float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? noClipSpeed * 2.5f : noClipSpeed;
            player.transform.position += moveDir.normalized * currentSpeed * Time.unscaledDeltaTime;
        }

        private bool TryParseFloat(string input, out float result)
        {
            return float.TryParse(input.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out result);
        }
    }
// Godmode patch by Laalzy
    [HarmonyPatch(typeof(TinkyWinkyAI), "TriggerJumpscareDeath")]
    public class Patch_BlockJumpscare
    {
        static bool Prefix() => !MainMod.godMode;
    }

    [HarmonyPatch(typeof(TinkyWinkyAI), "TriggerKillTarget")]
    public class Patch_BlockKill
    {
        static bool Prefix(TinkyWinkyAI __instance)
        {
            if (MainMod.godMode && __instance.currentTargetTransform == __instance.localPlayerTransform)
                return false;
            return true;
        }
    }
}
