using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Data;
using Unity.Netcode;
using TheLastHouse.Network;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Dark cinematic private lobby: exactly 5 slots, host crown, ready badges, room code
    /// with copy/invite, READY for guests and host-only START GAME (enabled when all ready).
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyUI : MonoBehaviour
    {
        private GameSessionState session;
        private Text[] slotNames;
        private Text[] slotStates;
        private Text roomCodeText;
        private Text statusText;
        private Button readyButton;
        private Button startButton;
        private Text readyCaption;
        private Text startCaption;
        private InputField nameField;
        private bool subscribed;

        private void Start()
        {
            Build();
            TrySubscribe();
        }

        private void Update()
        {
            if (!subscribed) TrySubscribe();
        }

        private void TrySubscribe()
        {
            GameNetworkManager net = GameNetworkManager.Instance;
            if (net == null || net.SessionState == null) return;
            session = net.SessionState;
            session.OnSlotsChanged += Refresh;
            session.OnStateChanged += Refresh;
            subscribed = true;
            Refresh();
        }

        private void Build()
        {
            GameObject canvas = UITheme.Canvas("LobbyCanvas", 10);
            RectTransform root = UITheme.Root(canvas);
            UITheme.FullBackground("LobbyBackdrop", root, UITheme.Concept("lobby_concept"),
                new Color(0.28f, 0.28f, 0.31f, 1f));
            UITheme.FullBackground("Darken", root, null, new Color(0.02f, 0.02f, 0.03f, 0.52f));

            UITheme.Label("Header", root, "PRIVATE LOBBY", 72, UITheme.Text,
                new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.97f), Vector2.zero, Vector2.zero);

            // Room code bar
            GameObject codeBar = UITheme.Panel("RoomCodeBar", root, UITheme.PanelBg,
                new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.88f), Vector2.zero, Vector2.zero);
            roomCodeText = UITheme.Label("RoomCodeValue", codeBar.transform, "ROOM CODE: -----", 38, UITheme.Red,
                new Vector2(0.03f, 0f), new Vector2(0.50f, 1f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
            Button copy = UITheme.Button("CopyCode", codeBar.transform, "COPY", UITheme.PanelSolid,
                new Vector2(0.52f, 0.12f), new Vector2(0.74f, 0.88f), Vector2.zero, Vector2.zero, 30);
            copy.onClick.AddListener(CopyCode);
            Button invite = UITheme.Button("Invite", codeBar.transform, "INVITE", UITheme.PanelSolid,
                new Vector2(0.76f, 0.12f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero, 30);
            invite.onClick.AddListener(CopyCode);

            // 5 player slots
            slotNames = new Text[GameConfig.MaxPlayers];
            slotStates = new Text[GameConfig.MaxPlayers];
            float top = 0.76f;
            float step = 0.108f;
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                float yMax = top - i * step;
                float yMin = yMax - step + 0.012f;
                GameObject slot = UITheme.Panel("Slot_" + i, root, UITheme.PanelTransparent,
                    new Vector2(0.08f, yMin), new Vector2(0.92f, yMax), Vector2.zero, Vector2.zero);
                slotNames[i] = UITheme.Label("SlotName_" + i, slot.transform, "EMPTY SLOT", 34, UITheme.TextMuted,
                    new Vector2(0.03f, 0f), new Vector2(0.65f, 1f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
                slotStates[i] = UITheme.Label("SlotState_" + i, slot.transform, "WAITING", 28, UITheme.TextMuted,
                    new Vector2(0.66f, 0f), new Vector2(0.97f, 1f), Vector2.zero, Vector2.zero);
            }

            // Display name editor
            GameObject nameBar = UITheme.Panel("NameBar", root, UITheme.PanelSolid,
                new Vector2(0.10f, 0.17f), new Vector2(0.90f, 0.23f), Vector2.zero, Vector2.zero);
            GameObject fieldGo = UITheme.Panel("NameFieldBg", nameBar.transform, new Color(0.02f, 0.02f, 0.02f, 0.9f),
                new Vector2(0.02f, 0.10f), new Vector2(0.62f, 0.90f), Vector2.zero, Vector2.zero);
            nameField = fieldGo.AddComponent<InputField>();
            nameField.characterLimit = 18;
            nameField.text = GameBootstrap.Instance != null ? GameBootstrap.Instance.Session.DisplayName : "Survivor";
            nameField.textComponent = UITheme.Label("NameText", fieldGo.transform, nameField.text, 28, UITheme.Text,
                Vector2.zero, Vector2.one, new Vector2(14, 0), new Vector2(-14, 0));
            Button setName = UITheme.Button("ApplyName", nameBar.transform, "SET NAME", UITheme.RedDark,
                new Vector2(0.64f, 0.10f), new Vector2(0.98f, 0.90f), Vector2.zero, Vector2.zero, 28);
            setName.onClick.AddListener(ApplyName);

            // Bottom actions
            readyButton = UITheme.Button("ReadyButton", root, "READY", UITheme.PanelSolid,
                new Vector2(0.08f, 0.06f), new Vector2(0.47f, 0.14f), Vector2.zero, Vector2.zero, 38);
            readyCaption = readyButton.GetComponentInChildren<Text>();
            readyButton.onClick.AddListener(ToggleReady);

            startButton = UITheme.Button("StartButton", root, "START GAME", UITheme.Red,
                new Vector2(0.53f, 0.06f), new Vector2(0.92f, 0.14f), Vector2.zero, Vector2.zero, 38);
            startCaption = startButton.GetComponentInChildren<Text>();
            startButton.onClick.AddListener(StartGame);

            Button leave = UITheme.Button("LeaveButton", root, "LEAVE", UITheme.PanelSolid,
                new Vector2(0.08f, 0.005f), new Vector2(0.30f, 0.045f), Vector2.zero, Vector2.zero, 24);
            leave.onClick.AddListener(LeaveRoom);

            statusText = UITheme.Label("StatusText", root, "Waiting for players...", 24, UITheme.TextMuted,
                new Vector2(0.32f, 0.005f), new Vector2(0.92f, 0.045f), Vector2.zero, Vector2.zero);
        }

        private void Refresh()
        {
            if (session == null) return;
            roomCodeText.text = "ROOM CODE: " + session.RoomCode.Value.ToString();
            LobbySlot[] slots = session.GetSlots();
            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == 0;
            bool allReady = true;
            for (int i = 0; i < slots.Length; i++)
            {
                LobbySlot s = slots[i];
                string crown = s.IsHost ? "[HOST] " : "";
                if (s.IsConnected)
                {
                    slotNames[i].text = crown + s.Name;
                    slotNames[i].color = UITheme.Text;
                    slotStates[i].text = s.IsReady ? "READY" : "NOT READY";
                    slotStates[i].color = s.IsReady ? UITheme.Green : UITheme.TextMuted;
                    if (!s.IsReady) allReady = false;
                }
                else
                {
                    slotNames[i].text = (i == 0 ? "[HOST] " : "") + "EMPTY SLOT";
                    slotNames[i].color = UITheme.TextMuted;
                    slotStates[i].text = "WAITING";
                    slotStates[i].color = UITheme.TextMuted;
                    if (i == 0) allReady = false;
                }
            }

            readyButton.gameObject.SetActive(!isHost);
            startButton.gameObject.SetActive(isHost);
            startButton.interactable = allReady;
            startCaption.color = allReady ? UITheme.Text : UITheme.TextMuted;
            statusText.text = isHost
                ? (allReady ? "All players ready. Select your ghosts." : "Waiting for all players to ready up.")
                : "5 private slots | Global voice chat active";
        }

        private void ApplyName()
        {
            if (session == null || nameField == null) return;
            session.SetDisplayNameServerRpc(new Unity.Collections.FixedString32Bytes(nameField.text ?? "Survivor"));
        }

        private void ToggleReady()
        {
            if (session == null) return;
            session.ToggleReadyServerRpc();
        }

        private void StartGame()
        {
            if (session == null) return;
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Session.RoomCode = session.RoomCode.Value.ToString();
            }
            session.RequestOpenGhostSelectionServerRpc();
        }

        private void CopyCode()
        {
            if (session == null) return;
            string code = session.RoomCode.Value.ToString();
            GUIUtility.systemCopyBuffer = code;
            GameEvents.Toast("ROOM CODE " + code + " COPIED. SEND TO 4 FRIENDS.");
        }

        private void LeaveRoom()
        {
            RoomSessionManager room = RoomSessionManager.Instance;
            if (room != null) room.LeaveRoom();
            GameBootstrap boot = GameBootstrap.Instance;
            if (boot != null) boot.LoadMainMenu();
        }

        private void OnDestroy()
        {
            if (subscribed && session != null)
            {
                session.OnSlotsChanged -= Refresh;
                session.OnStateChanged -= Refresh;
            }
        }
    }
}
