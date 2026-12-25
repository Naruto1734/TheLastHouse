using UnityEngine;
using TheLastHouse.Data;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Network;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Main menu matching the attached concept art: moonlit mansion background,
    /// scratched metal panel, "THE LAST HOUSE" title, red PLAY button, SETTINGS,
    /// FRIENDS, join-by-code field and version footer.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Optional Art Overrides")]
        public Sprite BackgroundArt;
        public Sprite PanelArt;

        private GameObject roomPanel;
        private InputField codeField;
        private Text statusText;
        private GameObject friendsPanel;

        private void Start()
        {
            RoomSessionManager room = RoomSessionManager.Instance;
            if (room != null) room.LeaveRoom();
            Build();
        }

        private void Build()
        {
            GameObject canvas = UITheme.Canvas("MainMenuCanvas", 10);
            RectTransform root = UITheme.Root(canvas);

            Sprite bg = BackgroundArt != null ? BackgroundArt : UITheme.Concept("main_menu_concept");
            UITheme.FullBackground("MansionBackdrop", root, bg, new Color(0.35f, 0.36f, 0.40f, 1f));
            UITheme.FullBackground("Vignette", root, null, new Color(0.02f, 0.02f, 0.03f, 0.42f));

            // Title
            UITheme.Label("Title", root, "THE LAST HOUSE", 96, UITheme.Text,
                new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);
            UITheme.Label("Subtitle", root, "5 SURVIVORS | 1 NIGHT | ESCAPE TOGETHER", 30, UITheme.Red,
                new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.86f), Vector2.zero, Vector2.zero);

            // Scratched metal panel
            GameObject panel = UITheme.Panel("MenuPanel", root, UITheme.PanelBg,
                new Vector2(0.18f, 0.22f), new Vector2(0.82f, 0.74f), Vector2.zero, Vector2.zero);
            if (PanelArt != null || UITheme.Ui("menu_panel") != null)
            {
                GameObject art = UITheme.FullBackground("PanelScratches", panel.transform,
                    PanelArt != null ? PanelArt : UITheme.Ui("menu_panel"), new Color(0.6f, 0.6f, 0.6f, 0.45f));
                art.GetComponent<Image>().raycastTarget = false;
            }

            Button play = UITheme.Button("PlayButton", panel.transform, "PLAY", UITheme.Red,
                new Vector2(0.16f, 0.62f), new Vector2(0.84f, 0.78f), Vector2.zero, Vector2.zero, 54);
            play.onClick.AddListener(OpenRoomPanel);

            Button settings = UITheme.Button("SettingsButton", panel.transform, "SETTINGS", UITheme.PanelSolid,
                new Vector2(0.16f, 0.42f), new Vector2(0.84f, 0.56f), Vector2.zero, Vector2.zero);
            settings.onClick.AddListener(delegate { SettingsUI.Open(canvas); });

            Button friends = UITheme.Button("FriendsButton", panel.transform, "FRIENDS", UITheme.PanelSolid,
                new Vector2(0.16f, 0.22f), new Vector2(0.84f, 0.36f), Vector2.zero, Vector2.zero);
            friends.onClick.AddListener(OpenFriends);

            UITheme.Label("Version", root, "v1.0.0 | PRIVATE 5-PLAYER ROOMS | GLOBAL VOICE", 24, UITheme.TextMuted,
                new Vector2(0f, 0.02f), new Vector2(1f, 0.07f), Vector2.zero, Vector2.zero);

            BuildRoomPanel(canvas);
            BuildFriendsPanel(canvas);
        }

        private void BuildRoomPanel(GameObject canvas)
        {
            roomPanel = UITheme.Panel("RoomPanel", UITheme.Root(canvas), UITheme.PanelSolid,
                new Vector2(0.14f, 0.24f), new Vector2(0.86f, 0.74f), Vector2.zero, Vector2.zero);
            roomPanel.SetActive(false);

            UITheme.Label("RoomHeader", roomPanel.transform, "PRIVATE ROOM", 54, UITheme.Text,
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.97f), Vector2.zero, Vector2.zero);
            UITheme.Label("RoomHelp", roomPanel.transform, "Host creates a 6-character code. Share it with 4 friends.",
                26, UITheme.TextMuted, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.86f), Vector2.zero, Vector2.zero);

            Button host = UITheme.Button("CreateRoom", roomPanel.transform, "CREATE PRIVATE ROOM", UITheme.Red,
                new Vector2(0.12f, 0.56f), new Vector2(0.88f, 0.70f), Vector2.zero, Vector2.zero, 42);
            host.onClick.AddListener(CreateRoom);

            GameObject fieldGo = UITheme.Panel("CodeFieldBg", roomPanel.transform, new Color(0.02f, 0.02f, 0.02f, 0.9f),
                new Vector2(0.18f, 0.37f), new Vector2(0.82f, 0.49f), Vector2.zero, Vector2.zero);
            codeField = fieldGo.AddComponent<InputField>();
            codeField.characterLimit = GameConfig.RoomCodeLength;
            codeField.text = "";
            Text fieldText = UITheme.Label("CodePlaceholder", fieldGo.transform, "ROOM CODE", 34, UITheme.Text,
                Vector2.zero, Vector2.one, new Vector2(20, 0), new Vector2(-20, 0));
            codeField.textComponent = fieldText;

            Button join = UITheme.Button("JoinRoom", roomPanel.transform, "JOIN ROOM", UITheme.PanelSolid,
                new Vector2(0.12f, 0.20f), new Vector2(0.88f, 0.33f), Vector2.zero, Vector2.zero, 40);
            join.onClick.AddListener(JoinRoom);

            Button back = UITheme.Button("Back", roomPanel.transform, "BACK", UITheme.PanelSolid,
                new Vector2(0.30f, 0.05f), new Vector2(0.70f, 0.14f), Vector2.zero, Vector2.zero, 30);
            back.onClick.AddListener(delegate { roomPanel.SetActive(false); });

            statusText = UITheme.Label("Status", roomPanel.transform, "", 26, new Color(0.95f, 0.35f, 0.32f, 1f),
                new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.09f), Vector2.zero, Vector2.zero);
        }

        private void BuildFriendsPanel(GameObject canvas)
        {
            friendsPanel = UITheme.Panel("FriendsPanel", UITheme.Root(canvas), UITheme.PanelSolid,
                new Vector2(0.14f, 0.30f), new Vector2(0.86f, 0.68f), Vector2.zero, Vector2.zero);
            friendsPanel.SetActive(false);
            UITheme.Label("FriendsHeader", friendsPanel.transform, "PLAY WITH FRIENDS", 48, UITheme.Text,
                new Vector2(0.05f, 0.83f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);
            UITheme.Label("FriendsBody", friendsPanel.transform,
                "Private rooms hold exactly 5 players.\n\n" +
                "1. Tap CREATE PRIVATE ROOM.\n" +
                "2. Copy the 6-character room code.\n" +
                "3. Send it to your 4 friends.\n" +
                "4. Friends enter the code on this screen.\n\n" +
                "Global voice chat works for everyone in the room.",
                28, UITheme.Text, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero);
            Button close = UITheme.Button("CloseFriends", friendsPanel.transform, "CLOSE", UITheme.Red,
                new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.16f), Vector2.zero, Vector2.zero, 34);
            close.onClick.AddListener(delegate { friendsPanel.SetActive(false); });
        }

        private void OpenRoomPanel()
        {
            if (friendsPanel != null) friendsPanel.SetActive(false);
            if (roomPanel != null) roomPanel.SetActive(true);
            if (statusText != null) statusText.text = "";
        }

        private void OpenFriends()
        {
            if (roomPanel != null) roomPanel.SetActive(false);
            if (friendsPanel != null) friendsPanel.SetActive(true);
        }

        private void CreateRoom()
        {
            RoomSessionManager room = RoomSessionManager.Instance;
            if (room == null) { SetStatus("Room manager missing."); return; }
            SetStatus("Creating private room...");
            room.CreatePrivateRoom(delegate(string code)
            {
                GameBootstrap boot = GameBootstrap.Instance;
                if (boot != null) boot.LoadLobby();
            }, SetStatus);
        }

        private void JoinRoom()
        {
            string code = codeField != null ? (codeField.text ?? "").Trim().ToUpperInvariant() : "";
            RoomSessionManager room = RoomSessionManager.Instance;
            if (room == null) { SetStatus("Room manager missing."); return; }
            SetStatus("Joining room " + code + "...");
            room.JoinPrivateRoom(code, delegate
            {
                GameBootstrap boot = GameBootstrap.Instance;
                if (boot != null) boot.LoadLobby();
            }, SetStatus);
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        private void OnDestroy()
        {
            GameEvents.Clear();
        }
    }
}
