using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Data;
using Unity.Netcode;
using TheLastHouse.Network;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Host-controlled ghost selection screen: 5 selectable ghost cards with concept portraits,
    /// 1-5 ghost count slider, difficulty selector, ghost info panel and START GAME.
    /// Guests see the host's live selection read-only.
    /// </summary>
    [DisallowMultipleComponent]
    public class GhostSelectionUI : MonoBehaviour
    {
        private GameSessionState session;
        private GhostDefinition[] library;
        private GameObject[] cards;
        private Image[] cardBorders;
        private Text[] cardLabels;
        private Text infoName;
        private Text infoDesc;
        private Text countLabel;
        private Text difficultyLabel;
        private Text statusText;
        private Slider countSlider;
        private Button[] difficultyButtons;
        private Button startButton;
        private bool isHost;
        private bool subscribed;
        private int ghostCount = 3;
        private Difficulty difficulty = Difficulty.Normal;
        private GhostType selectedPreview = GhostType.Stalker;

        private void Start()
        {
            library = Resources.LoadAll<GhostDefinition>("Data/Ghosts");
            if (library == null || library.Length == 0) library = GhostDefinition.CreateDefaults();
            isHost = NetworkManager.Singleton != null &&
                     NetworkManager.Singleton.LocalClientId == 0;
            Build();
            TrySubscribe();
            ShowGhostInfo(selectedPreview);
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
            session.OnStateChanged += RefreshFromNetwork;
            subscribed = true;
            ghostCount = session.GhostCount.Value;
            difficulty = (Difficulty)session.Difficulty.Value;
            if (countSlider != null) countSlider.value = ghostCount;
            UpdateDifficultyVisual();
            RefreshCardSelection();
            RefreshFromNetwork();
        }

        private void Build()
        {
            GameObject canvas = UITheme.Canvas("GhostSelectCanvas", 10);
            RectTransform root = UITheme.Root(canvas);
            UITheme.FullBackground("ConceptBackdrop", root, UITheme.Concept("ghost_selection_concept"),
                new Color(0.35f, 0.34f, 0.36f, 1f));
            UITheme.FullBackground("Darken", root, null, new Color(0.02f, 0.02f, 0.03f, 0.55f));

            UITheme.Label("Header", root, "CHOOSE YOUR HAUNTING", 66, UITheme.Text,
                new Vector2(0.05f, 0.92f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);
            UITheme.Label("SubHeader", root, isHost ? "HOST SELECTION" : "HOST IS CHOOSING THE GHOSTS",
                28, UITheme.Red, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);

            // 5 ghost cards in a horizontal strip (portrait + name + selected border)
            cards = new GameObject[5];
            cardBorders = new Image[5];
            cardLabels = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                GhostType type = (GhostType)i;
                GhostDefinition def = GhostDefinition.Find(type, library);
                float xMin = 0.035f + i * 0.19f;
                float xMax = xMin + 0.175f;
                GameObject card = UITheme.Panel("GhostCard_" + def.DisplayName, root, UITheme.PanelBg,
                    new Vector2(xMin, 0.50f), new Vector2(xMax, 0.84f), Vector2.zero, Vector2.zero);
                cards[i] = card;
                cardBorders[i] = card.GetComponent<Image>();

                Sprite portrait = UITheme.GhostPortrait(type);
                if (portrait != null)
                {
                    GameObject p = UITheme.FullBackground("Portrait", card.transform, portrait, Color.white);
                    p.GetComponent<Image>().raycastTarget = false;
                }
                cardLabels[i] = UITheme.Label("GhostName", card.transform, def.DisplayName, 26, UITheme.Text,
                    new Vector2(0f, 0.02f), new Vector2(1f, 0.14f), Vector2.zero, Vector2.zero);
                int idx = i;
                Button select = card.AddComponent<Button>();
                select.targetGraphic = cardBorders[i];
                select.onClick.AddListener(delegate { SelectGhost((GhostType)idx); });
            }

            // Info panel
            GameObject info = UITheme.Panel("GhostInfoPanel", root, UITheme.PanelSolid,
                new Vector2(0.07f, 0.31f), new Vector2(0.93f, 0.47f), Vector2.zero, Vector2.zero);
            infoName = UITheme.Label("InfoName", info.transform, "", 42, UITheme.Red,
                new Vector2(0.04f, 0.70f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero);
            infoDesc = UITheme.Label("InfoDesc", info.transform, "", 28, UITheme.Text,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.68f), Vector2.zero, Vector2.zero);

            // Ghost count slider (1-5)
            GameObject sliderBar = UITheme.Panel("GhostCountBar", root, UITheme.PanelTransparent,
                new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.28f), Vector2.zero, Vector2.zero);
            UITheme.Label("CountTitle", sliderBar.transform, "ACTIVE GHOSTS", 28, UITheme.Text,
                new Vector2(0.02f, 0f), new Vector2(0.34f, 1f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
            countLabel = UITheme.Label("CountValue", sliderBar.transform, "3 / 5", 34, UITheme.Red,
                new Vector2(0.76f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);
            GameObject sliderGo = UITheme.Panel("SliderTrack", sliderBar.transform, new Color(0.02f, 0.02f, 0.02f, 0.9f),
                new Vector2(0.35f, 0.35f), new Vector2(0.74f, 0.65f), Vector2.zero, Vector2.zero);
            countSlider = sliderGo.AddComponent<Slider>();
            countSlider.minValue = GameConfig.MinGhosts;
            countSlider.maxValue = GameConfig.MaxGhosts;
            countSlider.wholeNumbers = true;
            countSlider.value = ghostCount;
            countSlider.interactable = isHost;
            countSlider.onValueChanged.AddListener(delegate(float v) { OnCountChanged((int)v); });
            countLabel.text = ghostCount + " / 5";

            // Difficulty selector
            difficultyButtons = new Button[3];
            string[] labels = { "STORY", "NORMAL", "NIGHTMARE" };
            for (int i = 0; i < 3; i++)
            {
                float xMin = 0.08f + i * 0.285f;
                difficultyButtons[i] = UITheme.Button("Difficulty_" + labels[i], root, labels[i], UITheme.PanelSolid,
                    new Vector2(xMin, 0.12f), new Vector2(xMin + 0.265f, 0.19f), Vector2.zero, Vector2.zero, 30);
                int idx = i;
                difficultyButtons[i].onClick.AddListener(delegate { OnDifficultyChanged((Difficulty)idx); });
                difficultyButtons[i].interactable = isHost;
            }
            difficultyLabel = UITheme.Label("DifficultyText", root, "DIFFICULTY: " + GameConfig.DifficultyLabel(difficulty),
                24, UITheme.TextMuted, new Vector2(0.08f, 0.085f), new Vector2(0.92f, 0.12f), Vector2.zero, Vector2.zero);

            startButton = UITheme.Button("StartGame", root, "START GAME", UITheme.Red,
                new Vector2(0.22f, 0.02f), new Vector2(0.78f, 0.075f), Vector2.zero, Vector2.zero, 44);
            startButton.onClick.AddListener(StartGame);
            startButton.gameObject.SetActive(isHost);

            Button back = UITheme.Button("BackToLobby", root, "BACK", UITheme.PanelSolid,
                new Vector2(0.02f, 0.02f), new Vector2(0.18f, 0.075f), Vector2.zero, Vector2.zero, 28);
            back.onClick.AddListener(delegate
            {
                if (GameBootstrap.Instance != null) GameBootstrap.Instance.LoadLobby();
            });

            statusText = UITheme.Label("Status", root, isHost ? "Choose 1-5 ghosts and begin." : "Waiting for host to start.",
                22, UITheme.TextMuted, new Vector2(0.80f, 0.02f), new Vector2(0.98f, 0.075f), Vector2.zero, Vector2.zero);
        }

        private void SelectGhost(GhostType type)
        {
            selectedPreview = type;
            ShowGhostInfo(type);
        }

        private void ShowGhostInfo(GhostType type)
        {
            GhostDefinition def = GhostDefinition.Find(type, library);
            if (infoName != null) infoName.text = def.DisplayName;
            if (infoDesc != null) infoDesc.text = def.Description;
        }

        private void OnCountChanged(int value)
        {
            if (!isHost) return;
            ghostCount = Mathf.Clamp(value, GameConfig.MinGhosts, GameConfig.MaxGhosts);
            if (countLabel != null) countLabel.text = ghostCount + " / 5";
            RefreshCardSelection();
            PushToServer();
        }

        private void OnDifficultyChanged(Difficulty value)
        {
            if (!isHost) return;
            difficulty = value;
            UpdateDifficultyVisual();
            PushToServer();
        }

        private void UpdateDifficultyVisual()
        {
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                if (difficultyButtons[i] == null) continue;
                Image img = difficultyButtons[i].GetComponent<Image>();
                if (img != null) img.color = i == (int)difficulty ? UITheme.RedDark : UITheme.PanelSolid;
            }
            if (difficultyLabel != null) difficultyLabel.text = "DIFFICULTY: " + GameConfig.DifficultyLabel(difficulty);
        }

        private void RefreshCardSelection()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                bool active = isHost ? (i < ghostCount) : (session != null && session.IsGhostActive((GhostType)i));
                if (cardBorders[i] != null)
                {
                    cardBorders[i].color = active
                        ? new Color(0.42f, 0.09f, 0.10f, 0.95f)
                        : new Color(0.05f, 0.05f, 0.06f, 0.85f);
                }
                if (cardLabels[i] != null) cardLabels[i].color = active ? UITheme.Red : UITheme.TextMuted;
            }
        }

        private void RefreshFromNetwork()
        {
            if (session == null) return;
            if (!isHost)
            {
                ghostCount = session.GhostCount.Value;
                difficulty = (Difficulty)session.Difficulty.Value;
                if (countSlider != null) countSlider.value = ghostCount;
                if (countLabel != null) countLabel.text = ghostCount + " / 5";
                UpdateDifficultyVisual();
            }
            RefreshCardSelection();
        }

        private void PushToServer()
        {
            if (!isHost || session == null) return;
            int seed = GameBootstrap.Instance != null ? GameBootstrap.Instance.Session.LevelSeed : 1947;
            session.ConfigureGhostSelectionServerRpc(ghostCount, (int)difficulty, seed);
        }

        private void StartGame()
        {
            if (!isHost || session == null) return;
            PushToServer();
            if (statusText != null) statusText.text = "Entering the house...";
            session.StartGameServerRpc();
        }

        private void OnDestroy()
        {
            if (subscribed && session != null) session.OnStateChanged -= RefreshFromNetwork;
        }
    }
}
