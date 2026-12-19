using Steamworks;
using UnityEngine;

namespace LazyConsole
{
    public class InfoConsole : MonoBehaviour
    {
        private bool showInfo = true;
        private Rect infoRect = new Rect(385, 20, 290, 210);

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                showInfo = !showInfo;
            }
        }

        private void OnGUI()
        {
            if (!showInfo) return;

            infoRect = GUI.Window(1, infoRect, DrawInfoWindow, "Info Console");
        }

        private void DrawInfoWindow(int id)
        {
            GUILayout.BeginVertical("box");

            string roomCode = "Singleplayer";
            string hostName = "Local";
            string playersInfo = "1 / 1";
            string mapModeRaw = DayNightController.ActiveModeName;

            var net = SteamNetworkManager.Instance;
            if (net != null && net.isInLobby)
            {
                roomCode = string.IsNullOrEmpty(net.currentRoomCode) ? "Unknown" : net.currentRoomCode;
                mapModeRaw = string.IsNullOrEmpty(net.currentMapMode) ? DayNightController.ActiveModeName : net.currentMapMode;

                int currentPlayers = net.lobbyMembers != null ? net.lobbyMembers.Count : 1;
                int maxPlayers = net.maxPlayers;

                if (SteamManager.Initialized && net.currentLobbyID != CSteamID.Nil)
                {
                    string lobbyHost = SteamMatchmaking.GetLobbyData(net.currentLobbyID, "host");
                    if (!string.IsNullOrEmpty(lobbyHost))
                    {
                        hostName = lobbyHost;
                    }
                    else
                    {
                        CSteamID owner = SteamMatchmaking.GetLobbyOwner(net.currentLobbyID);
                        hostName = SteamFriends.GetFriendPersonaName(owner);
                    }

                    int lobbyLimit = SteamMatchmaking.GetLobbyMemberLimit(net.currentLobbyID);
                    if (lobbyLimit > 0) maxPlayers = lobbyLimit;
                }
                else
                {
                    hostName = net.isHost ? "You" : "Host";
                }

                playersInfo = $"{currentPlayers} / {maxPlayers}";
            }
            else if (SteamManager.Initialized)
            {
                hostName = SteamHelper.GetPlayerNickname();
            }

            GUILayout.Label($"Server Code: {roomCode}");
            GUILayout.Label($"Host: {hostName}");
            GUILayout.Label($"Map Mode: {FormatMapMode(mapModeRaw)}");
            GUILayout.Label($"Max Players: {playersInfo}");
            GUILayout.Space(4);
            GUILayout.Label($"Custards Collected: {TubbyCustard.collectedCustardsCount}");
            GUILayout.Label($"Custards Required: {TubbyCustard.totalCustardsCount}");

            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        private string FormatMapMode(string mode)
        {
            if (string.IsNullOrEmpty(mode)) return "Unknown";

            if (mode.Equals("Day", System.StringComparison.OrdinalIgnoreCase))
                return "Day (Scary)";
            if (mode.Equals("Dusk", System.StringComparison.OrdinalIgnoreCase) || mode.Equals("Evening", System.StringComparison.OrdinalIgnoreCase))
                return "Dusk (Scarier)";
            if (mode.Equals("Night", System.StringComparison.OrdinalIgnoreCase))
                return "Night (Scariest)";

            return mode;
        }
    }
}
