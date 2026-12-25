using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Network;

namespace TheLastHouse.UI
{
    /// <summary>
    /// End-of-match screen shown when all 5 survivors escape together or the house claims the team.
    /// </summary>
    [DisallowMultipleComponent]
    public class ResultsUI : MonoBehaviour
    {
        private GameObject canvas;
        private Text headline;
        private Text details;

        private void Start()
        {
            Build();
            canvas.SetActive(false);
            GameEvents.OnEscapeSuccess += ShowWin;
            GameEvents.OnGameOver += ShowLoss;
        }

        private void OnDestroy()
        {
            GameEvents.OnEscapeSuccess -= ShowWin;
            GameEvents.OnGameOver -= ShowLoss;
        }

        private void Build()
        {
            canvas = UITheme.Canvas("ResultsCanvas", 180);
            RectTransform root = UITheme.Root(canvas);
            UITheme.FullBackground("Dim", root, UITheme.Concept("main_menu_concept"),
                new Color(0.10f, 0.08f, 0.09f, 0.85f));
            UITheme.Panel("ResultsPanel", root, UITheme.PanelSolid,
                new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.76f), Vector2.zero, Vector2.zero);
            headline = UITheme.Label("Headline", root, "", 72, UITheme.Text,
                new Vector2(0.14f, 0.60f), new Vector2(0.86f, 0.70f), Vector2.zero, Vector2.zero);
            details = UITheme.Label("Details", root, "", 32, UITheme.Text,
                new Vector2(0.16f, 0.34f), new Vector2(0.84f, 0.58f), Vector2.zero, Vector2.zero);

            Button menu = UITheme.Button("MainMenu", root, "RETURN TO MAIN MENU", UITheme.Red,
                new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.21f), Vector2.zero, Vector2.zero, 40);
            menu.onClick.AddListener(delegate
            {
                RoomSessionManager room = RoomSessionManager.Instance;
                if (room != null) room.LeaveRoom();
                GameBootstrap boot = GameBootstrap.Instance;
                if (boot != null) boot.LoadMainMenu();
            });
        }

        private void ShowWin()
        {
            canvas.SetActive(true);
            headline.text = "ALL FIVE ESCAPED";
            headline.color = UITheme.Green;
            GameSessionState s = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            details.text = "You restored the gate power and got everyone out of THE LAST HOUSE.\n\n" +
                           "Survivors escaped: " + (s != null ? s.EscapedCount.Value.ToString() : "5") + " / 5\n" +
                           "Ghosts faced: " + (s != null ? s.GhostCount.Value.ToString() : "3");
        }

        private void ShowLoss()
        {
            canvas.SetActive(true);
            headline.text = "THE HOUSE CLAIMED YOU";
            headline.color = UITheme.Red;
            GameSessionState s = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            details.text = "Not everyone made it through the gate. In THE LAST HOUSE, nobody escapes alone.\n\n" +
                           "Survivors escaped: " + (s != null ? s.EscapedCount.Value.ToString() : "0") + " / 5\n" +
                           "Players downed: " + (s != null ? s.DownedCount.Value.ToString() : "1");
        }
    }
}
