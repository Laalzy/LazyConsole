using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace LazyConsole
{
    [BepInPlugin("com.laalzy.lazyconsole", "LazyConsole", "1.3.0")]
    public class MainMod : BaseUnityPlugin
    {
        public static MainMod Instance;

        private bool showMenu = true;
        private bool cursorUnlocked = false;
        private Rect windowRect = new Rect(20, 20, 420, 620);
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

        private string walkSpeedStr = "3.2";
        private string sprintSpeedStr = "6";
        private string crouchSpeedStr = "1.7";
        private string jumpMultiplierStr = "1";

        private bool overrideWalk = false;
        private bool overrideSprint = false;
        private bool overrideCrouch = false;
        private float customWalkSpeed = 3.2f;
        private float customSprintSpeed = 6f;
        private float customCrouchSpeed = 1.7f;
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
        private bool savedIsActivated = false;
        private TinkyWinkyAI.SlenderState savedAIState = TinkyWinkyAI.SlenderState.Dormant;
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

        private FPSController cachedFps;
        private BodycamController cachedBodycam;
        private TinkyWinkyAI cachedMainAI;
        private List<GameObject> spawnedClones = new List<GameObject>();

        private string collectedCustardsStr = "0";
        private string totalCustardsStr = "10";

        private void Awake()
        {
            Instance = this;
            gameObject.AddComponent<InfoConsole>();

            var harmony = new Harmony("com.laalzy.lazyconsole");
            harmony.PatchAll();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                showMenu = !showMenu;
            }

            if (Input.GetKeyDown(KeyCode.L))
            {
                cursorUnlocked = !cursorUnlocked;
                Cursor.visible = cursorUnlocked;
                Cursor.lockState = cursorUnlocked ? CursorLockMode.None : CursorLockMode.Locked;
            }

            if (Input.GetKeyDown(KeyCode.V))
            {
                noClip = !noClip;
                SetCharacterController(!noClip);
            }

            if (cachedMainAI == null && TinkyWinkyAI.Instance != null)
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
            if (cachedFps == null)
                cachedFps = FindFirstObjectByType<FPSController>();

            if (cachedFps != null)
            {
                if (!fpsDefaultsSaved)
                {
                    fpsWalk = cachedFps.walkSpeed;
                    fpsRun = cachedFps.runSpeed;
                    fpsJump = cachedFps.jumpHeight;
                    fpsDefaultsSaved = true;
                }

                cachedFps.walkSpeed = overrideWalk ? customWalkSpeed : fpsWalk;
                cachedFps.runSpeed = overrideSprint ? customSprintSpeed : fpsRun;
                cachedFps.jumpHeight = fpsJump * jumpMultiplier;

                if (overridePlayerFov && cachedFps.playerCamera != null)
                {
                    cachedFps.playerCamera.fieldOfView = customPlayerFov;
                }
            }

            if (cachedBodycam == null)
                cachedBodycam = FindFirstObjectByType<BodycamController>();

            if (cachedBodycam != null)
            {
                if (!bodyDefaultsSaved)
                {
                    bodyWalk = cachedBodycam.walkSpeed;
                    bodySprint = cachedBodycam.sprintSpeed;
                    bodyCrouch = cachedBodycam.crouchSpeed;
                    bodyJump = cachedBodycam.jumpHeight;
                    bodyDefaultsSaved = true;
                }

                cachedBodycam.walkSpeed = overrideWalk ? customWalkSpeed : bodyWalk;
                cachedBodycam.sprintSpeed = overrideSprint ? customSprintSpeed : bodySprint;
                cachedBodycam.crouchSpeed = overrideCrouch ? customCrouchSpeed : bodyCrouch;
                cachedBodycam.jumpHeight = bodyJump * jumpMultiplier;
            }

            if (overridePlayerFov && cachedFps == null && cachedBodycam == null && Camera.main != null)
            {
                Camera.main.fieldOfView = customPlayerFov;
            }
        }

        private void ApplyMonsterStats()
        {
            if (cachedMainAI != null)
            {
                ApplyStatsToAI(cachedMainAI);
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

        private void ToggleFreezeMonster(bool newFreeze)
        {
            freezeMonster = newFreeze;
            if (cachedMainAI == null) return;

            if (freezeMonster)
            {
                savedIsActivated = cachedMainAI.isActivated;
                savedAIState = cachedMainAI.currentState;
            }
            else
            {
                bool shouldBeActive = savedIsActivated || TubbyCustard.collectedCustardsCount > 0;
                TinkyWinkyAI.SlenderState restoredState = (shouldBeActive && savedAIState == TinkyWinkyAI.SlenderState.Dormant)
                    ? TinkyWinkyAI.SlenderState.StalkingFog
                    : savedAIState;

                RestoreAIState(cachedMainAI, shouldBeActive, restoredState);

                foreach (var clone in spawnedClones)
                {
                    if (clone != null)
                    {
                        var cloneAI = clone.GetComponent<TinkyWinkyAI>();
                        if (cloneAI != null)
                            RestoreAIState(cloneAI, shouldBeActive, restoredState);
                    }
                }
            }
        }

        private void RestoreAIState(TinkyWinkyAI ai, bool active, TinkyWinkyAI.SlenderState state)
        {
            ai.isActivated = active;
            ai.currentState = state;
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

            windowRect = GUI.Window(0, windowRect, DrawMenu, "LazyConsole");
        }

        private void DrawMenu(int id)
        {
            GUILayout.Space(5);
            scrollPos = GUILayout.BeginScrollView(scrollPos);

            if (GUILayout.Button("Player Settings", GUILayout.Height(28)))
                tabPlayer = !tabPlayer;

            if (tabPlayer)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Space(4);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Player Settings", GUILayout.Height(24)))
                {
                    subTabPlayer = true;
                    subTabBodycam = false;
                }
                if (GUILayout.Button("BodyCam Settings", GUILayout.Height(24)))
                {
                    subTabPlayer = false;
                    subTabBodycam = true;
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                if (subTabPlayer)
                {
                    godMode = GUILayout.Toggle(godMode, " God Mode");
                    GUILayout.Space(4);

                    bool newNoClip = GUILayout.Toggle(noClip, " NoClip [V]");
                    if (newNoClip != noClip)
                    {
                        noClip = newNoClip;
                        SetCharacterController(!noClip);
                    }

                    GUILayout.Space(8);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("NoClip Speed:", GUILayout.Width(120));
                    noClipSpeedStr = GUILayout.TextField(noClipSpeedStr, GUILayout.Width(90));
                    if (GUILayout.Button("Apply", GUILayout.Height(22)))
                    {
                        if (TryParseFloat(noClipSpeedStr, out float val))
                            noClipSpeed = Mathf.Max(0.1f, val);
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Space(6);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Walk Speed:", GUILayout.Width(120));
                    walkSpeedStr = GUILayout.TextField(walkSpeedStr, GUILayout.Width(90));
                    if (GUILayout.Button("Apply", GUILayout.Height(22)))
                    {
                        if (TryParseFloat(walkSpeedStr, out float val))
                        {
                            customWalkSpeed = Mathf.Max(0f, val);
                            overrideWalk = true;
                        }
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Space(6);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Sprint Speed:", GUILayout.Width(120));
                    sprintSpeedStr = GUILayout.TextField(sprintSpeedStr, GUILayout.Width(90));
                    if (GUILayout.Button("Apply", GUILayout.Height(22)))
                    {
                        if (TryParseFloat(sprintSpeedStr, out float val))
                        {
                            customSprintSpeed = Mathf.Max(0f, val);
                            overrideSprint = true;
                        }
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Space(6);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Crouch Speed:", GUILayout.Width(120));
                    crouchSpeedStr = GUILayout.TextField(crouchSpeedStr, GUILayout.Width(90));
                    if (GUILayout.Button("Apply", GUILayout.Height(22)))
                    {
                        if (TryParseFloat(crouchSpeedStr, out float val))
                        {
                            customCrouchSpeed = Mathf.Max(0f, val);
                            overrideCrouch = true;
                        }
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Space(6);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Jump Multiplier:", GUILayout.Width(120));
                    jumpMultiplierStr = GUILayout.TextField(jumpMultiplierStr, GUILayout.Width(90));
                    if (GUILayout.Button("Apply", GUILayout.Height(22)))
                    {
                        if (TryParseFloat(jumpMultiplierStr, out float val))
                            jumpMultiplier = Mathf.Max(0.1f, val);
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Space(6);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Player FOV:", GUILayout.Width(120));
                    playerFovStr = GUILayout.TextField(playerFovStr, GUILayout.Width(90));
                    if (GUILayout.Button("Apply", GUILayout.Height(22)))
                    {
                        if (TryParseFloat(playerFovStr, out float val))
                        {
                            customPlayerFov = Mathf.Clamp(val, 30f, 150f);
                            overridePlayerFov = true;
                        }
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Space(10);

                    if (GUILayout.Button("Reset Player Stats", GUILayout.Height(25)))
                    {
                        overrideWalk = false;
                        overrideSprint = false;
                        overrideCrouch = false;
                        jumpMultiplier = 1f;
                        jumpMultiplierStr = "1";
                        noClipSpeed = 15f;
                        noClipSpeedStr = "15";
                        overridePlayerFov = false;
                    }
                }

                if (subTabBodycam)
                {
                    if (cachedBodycam == null)
                    {
                        GUILayout.Label("BodycamController not found in scene.");
                    }
                    else
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Base FOV:", GUILayout.Width(120));
                        bodycamBaseFovStr = GUILayout.TextField(bodycamBaseFovStr, GUILayout.Width(90));
                        if (GUILayout.Button("Apply", GUILayout.Height(22)))
                        {
                            if (TryParseFloat(bodycamBaseFovStr, out float val))
                                cachedBodycam.baseFOV = Mathf.Clamp(val, 30f, 150f);
                        }
                        GUILayout.EndHorizontal();

                        GUILayout.Space(6);

                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Sprint FOV:", GUILayout.Width(120));
                        bodycamSprintFovStr = GUILayout.TextField(bodycamSprintFovStr, GUILayout.Width(90));
                        if (GUILayout.Button("Apply", GUILayout.Height(22)))
                        {
                            if (TryParseFloat(bodycamSprintFovStr, out float val))
                                cachedBodycam.sprintFOV = Mathf.Clamp(val, 30f, 150f);
                        }
                        GUILayout.EndHorizontal();

                        GUILayout.Space(6);

                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Zoom FOV:", GUILayout.Width(120));
                        bodycamZoomFovStr = GUILayout.TextField(bodycamZoomFovStr, GUILayout.Width(90));
                        if (GUILayout.Button("Apply", GUILayout.Height(22)))
                        {
                            if (TryParseFloat(bodycamZoomFovStr, out float val))
                                cachedBodycam.zoomFOV = Mathf.Clamp(val, 10f, 120f);
                        }
                        GUILayout.EndHorizontal();

                        GUILayout.Space(10);

                        if (GUILayout.Button("Toggle Flashlight", GUILayout.Height(25)))
                        {
                            cachedBodycam.ToggleFlashlight();
                        }
                    }
                }

                GUILayout.Space(4);
                GUILayout.EndVertical();
            }

            GUILayout.Space(6);

            if (GUILayout.Button("AI Settings", GUILayout.Height(28)))
                tabAI = !tabAI;

            if (tabAI)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Space(4);

                bool newFreeze = GUILayout.Toggle(freezeMonster, " Freeze AI");
                if (newFreeze != freezeMonster)
                {
                    ToggleFreezeMonster(newFreeze);
                }

                GUILayout.Space(4);
                showMonsterDistance = GUILayout.Toggle(showMonsterDistance, " Show Distance");
                GUILayout.Space(8);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Width (X/Z):", GUILayout.Width(120));
                aiWidthStr = GUILayout.TextField(aiWidthStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (TryParseFloat(aiWidthStr, out float val)) aiWidth = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Height (Y):", GUILayout.Width(120));
                aiHeightStr = GUILayout.TextField(aiHeightStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (TryParseFloat(aiHeightStr, out float val)) aiHeight = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Scale (All):", GUILayout.Width(120));
                aiUniformStr = GUILayout.TextField(aiUniformStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (TryParseFloat(aiUniformStr, out float val)) aiUniform = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                GUILayout.BeginHorizontal();
                GUILayout.Label("AI Speed (x):", GUILayout.Width(120));
                aiSpeedStr = GUILayout.TextField(aiSpeedStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (TryParseFloat(aiSpeedStr, out float val)) aiSpeedMult = Mathf.Max(0f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Kill Delay (s):", GUILayout.Width(120));
                aiKillSpeedStr = GUILayout.TextField(aiKillSpeedStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (TryParseFloat(aiKillSpeedStr, out float val)) aiKillDelay = Mathf.Max(0f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Kill Distance:", GUILayout.Width(120));
                aiKillDistStr = GUILayout.TextField(aiKillDistStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (TryParseFloat(aiKillDistStr, out float val)) aiKillDist = Mathf.Max(0.1f, val);
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Clone Count:", GUILayout.Width(120));
                aiCloneCountStr = GUILayout.TextField(aiCloneCountStr, GUILayout.Width(90));
                if (GUILayout.Button("Spawn", GUILayout.Height(22)))
                {
                    if (int.TryParse(aiCloneCountStr, out int count))
                        SpawnAIClones(Mathf.Clamp(count, 1, 50));
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(8);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Kill AI", GUILayout.Height(25)))
                {
                    if (cachedMainAI != null)
                        cachedMainAI.gameObject.SetActive(false);
                }
                if (GUILayout.Button("Restore AI", GUILayout.Height(25)))
                {
                    if (cachedMainAI != null)
                        cachedMainAI.gameObject.SetActive(true);
                }
                GUILayout.EndHorizontal();

                if (spawnedClones.Count > 0)
                {
                    GUILayout.Space(6);
                    if (GUILayout.Button($"Destroy Clones ({spawnedClones.Count})", GUILayout.Height(25)))
                    {
                        foreach (var c in spawnedClones)
                        {
                            if (c != null) Destroy(c);
                        }
                        spawnedClones.Clear();
                    }
                }

                GUILayout.Space(4);
                GUILayout.EndVertical();
            }

            GUILayout.Space(6);

            if (GUILayout.Button("Server Settings", GUILayout.Height(28)))
                tabServer = !tabServer;

            if (tabServer)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Space(4);

                if (GUILayout.Button("Collect All Custards", GUILayout.Height(25)))
                {
                    CollectAllCustards();
                }

                GUILayout.Space(10);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Set Collected:", GUILayout.Width(120));
                collectedCustardsStr = GUILayout.TextField(collectedCustardsStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (int.TryParse(collectedCustardsStr, out int val))
                    {
                        TubbyCustard.collectedCustardsCount = Mathf.Max(0, val);
                        CustardUIController.UpdateHUDCounter();
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Set Required:", GUILayout.Width(120));
                totalCustardsStr = GUILayout.TextField(totalCustardsStr, GUILayout.Width(90));
                if (GUILayout.Button("Apply", GUILayout.Height(22)))
                {
                    if (int.TryParse(totalCustardsStr, out int val))
                    {
                        TubbyCustard.totalCustardsCount = Mathf.Max(1, val);
                        CustardUIController.UpdateHUDCounter();
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
                GUILayout.EndVertical();
            }

            GUILayout.Space(6);

            if (GUILayout.Button("World Settings", GUILayout.Height(28)))
                tabWorld = !tabWorld;

            if (tabWorld)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Space(4);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Day", GUILayout.Height(25))) SetTimeOfDay(DayNightController.TimeOfDay.Day);
                if (GUILayout.Button("Dusk", GUILayout.Height(25))) SetTimeOfDay(DayNightController.TimeOfDay.Dusk);
                if (GUILayout.Button("Night", GUILayout.Height(25))) SetTimeOfDay(DayNightController.TimeOfDay.Night);
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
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
            if (cachedFps != null) return cachedFps.gameObject;
            if (cachedBodycam != null) return cachedBodycam.gameObject;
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
