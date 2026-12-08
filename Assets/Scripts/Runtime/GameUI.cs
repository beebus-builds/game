using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Screen-space layout shared by touch input and drawing.</summary>
    public static class TouchLayout
    {
        public static float Scale = 1f;
        public static float VW = 1920f;
        public static float VH = 1080f;
        public static bool Enabled;

        public static Rect Left, Right, Gas, Brake, Pause, Cam;
        public static bool PausePressed;
        public static bool CameraPressed;

        public static void Update(int width, int height, bool enabled)
        {
            Enabled = enabled;
            Scale = Mathf.Max(0.2f, height / 1080f);
            VW = width / Scale;
            VH = 1080f;
            PausePressed = false;
            CameraPressed = false;

            Left = new Rect(20f, VH - 300f, 210f, 250f);
            Right = new Rect(250f, VH - 300f, 210f, 250f);
            Gas = new Rect(VW - 300f, VH - 330f, 260f, 300f);
            Brake = new Rect(VW - 540f, VH - 270f, 220f, 240f);
            Pause = new Rect(VW - 90f, 18f, 72f, 72f);
            Cam = new Rect(VW - 174f, 18f, 72f, 72f);
        }

        private static Vector2 ToVirtual(Vector2 screen)
        {
            return new Vector2(screen.x / Scale, (Screen.height - screen.y) / Scale);
        }

        public static void HandleTouches(ref float steer, ref float throttle, ref float brake, out bool handbrake)
        {
            handbrake = false;
            PausePressed = false;
            CameraPressed = false;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                Vector2 p = ToVirtual(t.position);
                if (t.phase == TouchPhase.Began)
                {
                    if (Pause.Contains(p)) { PausePressed = true; continue; }
                    if (Cam.Contains(p)) { CameraPressed = true; continue; }
                }
                if (Left.Contains(p)) steer -= 1f;
                if (Right.Contains(p)) steer += 1f;
                if (Gas.Contains(p)) throttle = 1f;
                if (Brake.Contains(p)) brake = 1f;
            }

            if (Input.touchCount == 0 && Input.GetMouseButton(0))
            {
                Vector2 p = ToVirtual(Input.mousePosition);
                if (Input.GetMouseButtonDown(0))
                {
                    if (Pause.Contains(p)) PausePressed = true;
                    if (Cam.Contains(p)) CameraPressed = true;
                }
                if (Left.Contains(p)) steer -= 1f;
                if (Right.Contains(p)) steer += 1f;
                if (Gas.Contains(p)) throttle = 1f;
                if (Brake.Contains(p)) brake = 1f;
            }
        }
    }

    public static class GameUI
    {
        private static readonly Color Yellow = new Color(1f, 0.78f, 0.12f);
        private static readonly Color Red = new Color(0.92f, 0.16f, 0.16f);
        private static readonly Color Cyan = new Color(0.24f, 0.82f, 0.98f);
        private static readonly Color Green = new Color(0.32f, 0.96f, 0.52f);
        private static readonly Color White = new Color(0.96f, 0.97f, 0.99f);
        private static readonly Color Grey = new Color(0.64f, 0.69f, 0.76f);
        private static readonly Color DarkPanel = new Color(0.025f, 0.035f, 0.055f, 0.86f);
        private static GUIStyle _label = new GUIStyle();
        private static GUIStyle _hit = new GUIStyle();
        private static float _lastButtonClick = -1f;
        private static string _onlineJoinCode = "";
        private static bool _bluetoothTab;
        private static int _selectedBluetoothDevice = -1;

        private static readonly string[] ModeNames = { "QUICK RACE", "SINGLE RACE", "CHAMPIONSHIP", "ONLINE DUELS" };
        private static readonly string[] ModeInfo =
        {
            "JUMP STRAIGHT IN  \u2022  10 CARS",
            "CHOOSE YOUR CIRCUIT",
            "3 ROUNDS  \u2022  POINTS TITLE",
            "ONLINE + BLUETOOTH DUELS"
        };
        private static readonly string[] ModeBadges = { "01", "02", "03", "04" };
        private static Color ModeAccent(int i)
        {
            return i == 0 ? Yellow : i == 1 ? Cyan : i == 2 ? Red : Green;
        }

        private static void EnsureStyles()
        {
            if (_label.font == null)
            {
                _label = new GUIStyle(GUI.skin.label);
                _hit = new GUIStyle(GUI.skin.button);
                _hit.normal.background = null;
                _hit.hover.background = null;
                _hit.active.background = null;
                _hit.focused.background = null;
                _hit.normal.textColor = new Color(0f, 0f, 0f, 0f);
                _hit.hover.textColor = new Color(0f, 0f, 0f, 0f);
                _hit.active.textColor = new Color(0f, 0f, 0f, 0f);
            }
        }

        public static void Draw(GameBootstrap game)
        {
            if (game == null) return;
            EnsureStyles();
            TouchLayout.Update(Screen.width, Screen.height, game.TouchControlsEnabled);
            GUI.matrix = Matrix4x4.Scale(new Vector3(TouchLayout.Scale, TouchLayout.Scale, 1f));
            float vw = TouchLayout.VW;
            float vh = TouchLayout.VH;

            if (game.State == GameState.Loading)
            {
                DrawLoading(game, vw, vh);
            }
            else if (game.State == GameState.Menu)
            {
                DrawMenu(game, vw, vh);
            }
            else
            {
                DrawHud(game, vw, vh);
                if (game.State == GameState.Countdown) DrawCountdown(game, vw, vh);
                if (game.LapPopupTimer > 0f) DrawPopup(game, vw, vh);
                if (game.State == GameState.Paused) DrawPause(game, vw, vh);
                if (game.State == GameState.Finished)
                {
                    if (game.ShowStandings) DrawStandings(game, vw, vh);
                    else DrawResults(game, vw, vh);
                }
                if (game.TouchControlsEnabled) DrawTouchControls(game, vw, vh);
                if (game.ShowHelp) DrawHelp(vw, vh);
            }

            if (game.FadeAlpha > 0.001f)
                Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, game.FadeAlpha));

            if (game.TrailerCard > 0.001f)
                DrawTrailerCard(game, vw, vh);

            GUI.matrix = Matrix4x4.identity;
        }

        // ------------------------------------------------------------------ loading

        private static void DrawLoading(GameBootstrap game, float vw, float vh)
        {
            Panel(new Rect(0f, 0f, vw, vh), new Color(0.006f, 0.009f, 0.017f, 1f));
            Panel(new Rect(0f, 0f, vw, 4f), Yellow);
            Panel(new Rect(0f, vh * 0.5f, vw, 1f), new Color(0.18f, 0.22f, 0.3f, 0.5f));

            Label(new Rect(0f, vh * 0.30f, vw, 44f), "ARCADE GRAND PRIX", 20,
                new Color(0.5f, 0.58f, 0.7f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0f, vh * 0.35f, vw, 130f), "FORMULA RACER", 104,
                White, TextAnchor.MiddleCenter, FontStyle.Bold);
            Panel(new Rect(vw * 0.5f - 110f, vh * 0.35f + 128f, 220f, 5f), Red);

            float bw = 780f;
            float bx = vw * 0.5f - bw * 0.5f;
            float by = vh * 0.55f;

            string track = TrackCatalog.SelectedName.ToUpperInvariant();
            string info = TrackCatalog.Selected != null
                ? track + "   \u2022   " + (TrackCatalog.Selected.Length / 1000f).ToString("0.0") + " KM"
                : track;
            Label(new Rect(bx, by - 36f, bw, 24f), info, 15,
                new Color(0.45f, 0.52f, 0.64f), TextAnchor.MiddleCenter, FontStyle.Bold);

            Panel(new Rect(bx, by, bw, 8f), new Color(0.10f, 0.13f, 0.19f, 1f));
            float fill = bw * Mathf.Clamp01(game.LoadingProgress);
            Panel(new Rect(bx, by, fill, 8f), Yellow);
            Panel(new Rect(bx + fill - 6f, by - 4f, 6f, 16f), White);

            int pct = Mathf.RoundToInt(Mathf.Clamp01(game.LoadingProgress) * 100f);
            Label(new Rect(bx, by + 22f, bw, 26f), game.LoadingStage, 15,
                new Color(0.62f, 0.68f, 0.78f), TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(bx, by + 22f, bw, 26f), pct + "%", 15,
                Yellow, TextAnchor.MiddleRight, FontStyle.Bold);

            float pulse = 0.35f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.4f)) * 0.65f;
            Label(new Rect(0f, vh - 92f, vw, 24f),
                "10 TEAMS  \u2022  10 DRIVERS  \u2022  23 CIRCUITS  \u2022  1 TITLE", 14,
                new Color(0.42f, 0.48f, 0.58f, pulse), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ menu

        private static void DrawMenu(GameBootstrap game, float vw, float vh)
        {
            Panel(new Rect(0f, 0f, vw, vh), new Color(0.004f, 0.008f, 0.016f, 0.12f));
            Panel(new Rect(0f, 0f, vw, 112f), new Color(0.008f, 0.014f, 0.026f, 0.82f));
            Panel(new Rect(0f, 110f, vw, 3f), new Color(1f, 0.78f, 0.12f, 0.72f));
            Panel(new Rect(0f, vh - 330f, vw, 330f), new Color(0.006f, 0.011f, 0.022f, 0.92f));
            Panel(new Rect(0f, vh - 332f, vw, 2f), new Color(1f, 0.78f, 0.12f, 0.35f));

            Label(new Rect(52f, 16f, 700f, 56f), "FORMULA RACER", 44, White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(54f, 70f, 700f, 26f),
                "ARCADE GRAND PRIX  \u2022  " + TrackCatalog.SelectedName.ToUpperInvariant(), 15,
                new Color(0.55f, 0.62f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Bold);

            Panel(new Rect(vw - 402f, 18f, 350f, 74f), new Color(0.02f, 0.03f, 0.05f, 0.82f));
            Panel(new Rect(vw - 402f, 18f, 5f, 74f), Yellow);
            Label(new Rect(vw - 386f, 26f, 320f, 20f), "PERSONAL BEST LAP", 13, Grey,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(vw - 386f, 44f, 320f, 42f), GameBootstrap.FormatTime(game.SavedBestLap), 32,
                Yellow, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (game.MenuPage == 1)
            {
                DrawTrackSelect(game, vw, vh);
                return;
            }
            if (game.MenuPage == 2)
            {
                DrawLobby(game, vw, vh);
                return;
            }

            float cardW = 372f, cardH = 168f, gap = 24f;
            float total = 4f * cardW + 3f * gap;
            float x0 = (vw - total) * 0.5f;
            float y0 = vh - 300f;

            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x0 + i * (cardW + gap), y0, cardW, cardH);
                DrawModeCard(r, i, game.MenuFocus == i);
            }

            float sy = vh - 112f;
            if (SmallButton(new Rect(x0, sy, 208f, 46f), "HOW TO PLAY")) game.ShowHelp = true;
            if (SmallButton(new Rect(x0 + 224f, sy, 300f, 46f),
                    game.TouchControlsEnabled ? "TOUCH CONTROLS: ON" : "TOUCH CONTROLS: OFF"))
            {
                game.ToggleTouchControls();
                TouchLayout.Update(Screen.width, Screen.height, game.TouchControlsEnabled);
            }
            if (SmallButton(new Rect(x0 + 540f, sy, 150f, 46f), "QUIT")) game.QuitGame();

            Label(new Rect(vw - 640f, sy + 10f, 590f, 26f),
                "ENTER TO RACE  \u2022  ESC FOR MENU", 13,
                new Color(0.5f, 0.56f, 0.66f), TextAnchor.MiddleRight, FontStyle.Bold);

            if (game.ShowHelp) DrawHelp(vw, vh, true);
        }

        private static void DrawModeCard(Rect r, int index, bool focused)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Color accent = ModeAccent(index);
            Color bg = focused ? new Color(0.06f, 0.09f, 0.14f, 0.98f)
                     : hover ? new Color(0.045f, 0.065f, 0.10f, 0.96f)
                             : new Color(0.018f, 0.028f, 0.046f, 0.94f);

            Panel(r, bg);
            Panel(new Rect(r.x, r.y, r.width, focused ? 7f : 5f), accent);
            Panel(new Rect(r.x, r.y, 6f, r.height), new Color(accent.r, accent.g, accent.b, 0.55f));

            if (focused) Outline(r, accent, 2f);

            Label(new Rect(r.x + 26f, r.y + 22f, 90f, 30f), ModeBadges[index], 22,
                new Color(accent.r, accent.g, accent.b, 0.9f), TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(r.x + 26f, r.y + 58f, r.width - 52f, 44f), ModeNames[index], 30,
                White, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(r.x + 26f, r.y + 106f, r.width - 52f, 24f), ModeInfo[index], 13,
                new Color(0.58f, 0.64f, 0.74f), TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(r.x, r.y + r.height - 42f, r.width - 24f, 30f), "\u203A", 32,
                accent, TextAnchor.MiddleRight, FontStyle.Bold);

            if (GUI.Button(r, GUIContent.none, _hit) && Time.unscaledTime - _lastButtonClick > 0.25f)
            {
                _lastButtonClick = Time.unscaledTime;
                GameBootstrap g = GameBootstrap.Instance;
                if (g == null) return;
                if (index == 0) g.StartQuickRace();
                else if (index == 1) g.MenuPage = 1;
                else if (index == 2) g.StartChampionship();
                else
                {
                    g.LobbyOpenedAt = Time.unscaledTime;
                    g.MenuPage = 2;
                }
            }
        }

        // ------------------------------------------------------------------ track select

        private static void DrawTrackSelect(GameBootstrap game, float vw, float vh)
        {
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.62f));
            float w = 1290f, h = 812f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.014f, 0.022f, 0.038f, 0.98f));
            Panel(new Rect(x, y, 7f, h), Cyan);

            Label(new Rect(x + 44f, y + 20f, w - 88f, 54f), "SINGLE RACE", 40, White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 46f, y + 74f, w - 92f, 24f), "SELECT A CIRCUIT", 15, Grey,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 44f, y + 24f, w - 92f, 52f), TrackCatalog.All.Length + " TRACKS", 16,
                Cyan, TextAnchor.MiddleRight, FontStyle.Bold);

            const int cols = 3;
            float cellW = 386f, cellH = 58f, gapX = 20f, gapY = 9f;
            float gridX = x + 44f;
            float gridY = y + 116f;

            for (int i = 0; i < TrackCatalog.All.Length; i++)
            {
                int col = i % cols;
                int row = i / cols;
                var r = new Rect(gridX + col * (cellW + gapX), gridY + row * (cellH + gapY), cellW, cellH);
                TrackCatalog.Entry e = TrackCatalog.All[i];
                bool hover = r.Contains(Event.current.mousePosition);
                Panel(r, hover ? new Color(0.09f, 0.15f, 0.22f, 1f) : new Color(0.026f, 0.04f, 0.062f, 0.96f));
                Panel(new Rect(r.x, r.y, 4f, r.height), hover ? Cyan : new Color(0.18f, 0.24f, 0.33f));
                Label(new Rect(r.x + 16f, r.y + 6f, r.width - 90f, 24f), e.Name.ToUpperInvariant(), 17,
                    White, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(r.x + 16f, r.y + 30f, r.width - 90f, 20f), e.Country.ToUpperInvariant(), 12,
                    new Color(0.52f, 0.58f, 0.68f), TextAnchor.MiddleLeft);
                Label(new Rect(r.x + r.width - 74f, r.y, 60f, r.height),
                    (e.Length / 1000f).ToString("0.0") + " KM", 12,
                    new Color(0.55f, 0.62f, 0.72f), TextAnchor.MiddleRight);

                if (GUI.Button(r, GUIContent.none, _hit) && Time.unscaledTime - _lastButtonClick > 0.25f)
                {
                    _lastButtonClick = Time.unscaledTime;
                    game.StartSingleRace(e.Name);
                    return;
                }
            }

            if (Button(new Rect(x + 44f, y + h - 78f, 240f, 52f), "BACK", false)) game.MenuPage = 0;
            Label(new Rect(x + 300f, y + h - 78f, w - 360f, 52f),
                "PICK A CIRCUIT TO START A THREE-LAP RACE", 13, Grey,
                TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ lobby

        private static async void HostOnlineRoom()
        {
            await OnlineDuelSession.EnsureExists().CreateRoomAsync();
        }

        private static async void JoinOnlineRoom(string code)
        {
            await OnlineDuelSession.EnsureExists().JoinRoomAsync(code);
        }

        private static void DrawLobby(GameBootstrap game, float vw, float vh)
        {
            if (_bluetoothTab) DrawBluetoothLobby(game, vw, vh);
            else DrawOnlineLobby(game, vw, vh);
        }

        private static void DrawDuelTabs(float x, float y, float w)
        {
            float tabW = 142f;
            if (Button(new Rect(x + w - 310f, y, tabW, 38f), "ONLINE", !_bluetoothTab))
                _bluetoothTab = false;
            if (Button(new Rect(x + w - 158f, y, tabW, 38f), "BLUETOOTH", _bluetoothTab))
                _bluetoothTab = true;
        }

        private static void DrawBluetoothLobby(GameBootstrap game, float vw, float vh)
        {
            BluetoothDuelSession session = BluetoothDuelSession.EnsureExists();
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.68f));
            float w = 1060f, h = 880f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.012f, 0.024f, 0.03f, 0.98f));
            Panel(new Rect(x, y, 7f, h), Cyan);
            Label(new Rect(x + 44f, y + 18f, 500f, 54f), "BLUETOOTH DUELS", 40, White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            DrawDuelTabs(x, y + 80f, w);
            Label(new Rect(x + 46f, y + 76f, 620f, 24f),
                "NEARBY ANDROID PHONES  \\u2022  NO INTERNET REQUIRED", 14,
                Grey, TextAnchor.MiddleLeft, FontStyle.Bold);

            Label(new Rect(x + 54f, y + 142f, w - 108f, 30f),
                "STATUS: " + session.Status, 15, session.IsConnected || session.IsHosting ? Green : Grey,
                TextAnchor.MiddleLeft, FontStyle.Bold);

            if (Button(new Rect(x + 54f, y + 192f, 300f, 58f), "HOST BLUETOOTH ROOM", true) &&
                !session.IsHosting && !session.IsConnected)
                session.StartHost();

            if (Button(new Rect(x + 380f, y + 192f, 300f, 58f), "REFRESH PAIRED DEVICES", false))
                session.RefreshPairedDevices();

            Label(new Rect(x + 54f, y + 286f, w - 108f, 30f),
                "PAIRED DEVICES  \\u2022  PAIR PHONES IN ANDROID SETTINGS FIRST", 15,
                White, TextAnchor.MiddleLeft, FontStyle.Bold);

            var devices = session.PairedDevices;
            int visible = Mathf.Min(devices.Count, 7);
            if (visible == 0)
            {
                Panel(new Rect(x + 54f, y + 330f, w - 108f, 86f), new Color(0.02f, 0.034f, 0.052f, 0.72f));
                Label(new Rect(x + 74f, y + 330f, w - 148f, 86f),
                    "No paired devices found. Pair the host and player phones in Android Bluetooth settings, then refresh.",
                    15, Grey, TextAnchor.MiddleCenter, FontStyle.Normal);
            }
            for (int i = 0; i < visible; i++)
            {
                BluetoothDuelSession.Device device = devices[i];
                float rowY = y + 330f + i * 58f;
                Rect row = new Rect(x + 54f, rowY, w - 108f, 48f);
                Panel(row, new Color(0.025f, 0.045f, 0.065f, 0.92f));
                Label(new Rect(row.x + 16f, row.y, 470f, row.height), device.name, 16,
                    White, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(row.x + 490f, row.y, 220f, row.height), device.address, 12,
                    Grey, TextAnchor.MiddleLeft, FontStyle.Normal);
                if (Button(new Rect(row.x + row.width - 190f, row.y + 5f, 170f, 38f),
                    "CONNECT", false) && !session.IsConnected)
                    session.JoinDevice(device.address);
            }

            if (session.IsHosting || session.IsConnected)
            {
                Label(new Rect(x + 54f, y + 744f, 400f, 30f),
                    (session.IsHosting ? "HOST" : "PLAYER") + "  \\u2022  " + session.ConnectedPeers + " PEER(S)",
                    15, Green, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (Button(new Rect(x + 470f, y + 736f, 220f, 52f), "LEAVE ROOM", false))
                    session.LeaveRoom();
            }

            Panel(new Rect(x + 54f, y + h - 82f, 650f, 52f), new Color(0.05f, 0.07f, 0.1f, 0.9f));
            Label(new Rect(x + 68f, y + h - 82f, 622f, 52f),
                "LOCAL SOCKET LOBBY READY  •  RACE SYNC STILL IN DEVELOPMENT", 12,
                new Color(0.72f, 0.77f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            if (Button(new Rect(x + w - 250f, y + h - 82f, 196f, 52f), "BACK", false))
                game.MenuPage = 0;
        }

        private static void DrawOnlineLobby(GameBootstrap game, float vw, float vh)
        {
            OnlineDuelSession session = OnlineDuelSession.EnsureExists();
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.68f));
            float w = 1060f, h = 880f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.012f, 0.024f, 0.03f, 0.98f));
            Panel(new Rect(x, y, 7f, h), Green);

            Label(new Rect(x + 44f, y + 18f, w - 88f, 54f), "ONLINE DUELS", 40, White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            DrawDuelTabs(x, y + 80f, w);
            Label(new Rect(x + 46f, y + 72f, w - 470f, 24f),
                "10-PLAYER RELAY ROOM  \\u2022  " + TrackCatalog.SelectedName.ToUpperInvariant(), 14,
                Grey, TextAnchor.MiddleLeft, FontStyle.Bold);

            float blink = 0.55f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) * 0.45f;
            Label(new Rect(x + w - 320f, y + 30f, 270f, 28f),
                session.ConnectedPlayers + " / 10 CONNECTED", 16,
                new Color(Green.r, Green.g, Green.b, blink), TextAnchor.MiddleRight, FontStyle.Bold);

            Label(new Rect(x + 54f, y + 128f, 300f, 30f), "CREATE A PRIVATE ROOM", 16,
                White, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (Button(new Rect(x + 54f, y + 166f, 280f, 54f),
                session.IsConnected && session.IsHost ? "ROOM CREATED" : "CREATE ROOM", true) &&
                !session.IsConnected)
                HostOnlineRoom();

            Label(new Rect(x + 380f, y + 128f, 300f, 30f), "JOIN WITH ROOM CODE", 16,
                White, TextAnchor.MiddleLeft, FontStyle.Bold);
            _onlineJoinCode = GUI.TextField(new Rect(x + 380f, y + 166f, 250f, 54f),
                _onlineJoinCode, 12);
            if (Button(new Rect(x + 646f, y + 166f, 180f, 54f), "JOIN ROOM", false) &&
                !session.IsConnected)
                JoinOnlineRoom(_onlineJoinCode);

            if (!string.IsNullOrEmpty(session.JoinCode))
            {
                Label(new Rect(x + 54f, y + 244f, 250f, 28f), "SHARE THIS ROOM CODE", 13,
                    Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(x + 54f, y + 272f, 320f, 58f), session.JoinCode, 34,
                    Yellow, TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            Label(new Rect(x + 54f, y + 344f, w - 108f, 30f),
                "CONNECTION STATUS: " + session.Status, 15,
                session.IsConnected ? Green : Grey, TextAnchor.MiddleLeft, FontStyle.Bold);

            float rowY = y + 394f;
            for (int i = 0; i < 10; i++)
            {
                var r = new Rect(x + 54f, rowY + i * 35f, w - 108f, 30f);
                bool connected = i < session.ConnectedPlayers;
                Panel(r, connected ? new Color(0.025f, 0.12f, 0.10f, 0.92f)
                                    : new Color(0.02f, 0.034f, 0.052f, 0.72f));
                Panel(new Rect(r.x, r.y, 4f, r.height),
                    connected ? Green : new Color(0.16f, 0.19f, 0.25f));
                Label(new Rect(r.x + 14f, r.y, 80f, r.height), (i + 1).ToString("00"), 13,
                    Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(r.x + 100f, r.y, 420f, r.height),
                    connected ? (i == 0 && session.IsHost ? "HOST" : "CONNECTED RACER")
                              : "OPEN GRID SLOT", 13,
                    connected ? White : Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(r.x + r.width - 150f, r.y, 130f, r.height),
                    connected ? "CONNECTED" : "WAITING", 12,
                    connected ? Green : Grey, TextAnchor.MiddleRight, FontStyle.Bold);
            }

            if (session.IsConnected &&
                Button(new Rect(x + 54f, y + h - 82f, 220f, 52f), "LEAVE ROOM", false))
                session.LeaveRoom();

            Panel(new Rect(x + 300f, y + h - 82f, 430f, 52f), new Color(0.05f, 0.07f, 0.1f, 0.9f));
            Label(new Rect(x + 314f, y + h - 82f, 402f, 52f),
                "RACE SIMULATION SYNC IS THE NEXT STEP", 12,
                new Color(0.72f, 0.77f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);

            if (Button(new Rect(x + w - 250f, y + h - 82f, 196f, 52f), "BACK", false))
                game.MenuPage = 0;
        }

        // ------------------------------------------------------------------ standings

        private static void DrawStandings(GameBootstrap game, float vw, float vh)
        {
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.76f));
            float w = 960f, h = 856f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.014f, 0.022f, 0.038f, 0.98f));
            Panel(new Rect(x, y, 7f, h), Red);

            Label(new Rect(x + 44f, y + 14f, w - 88f, 54f), "CHAMPIONSHIP", 40, White,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 46f, y + 68f, w - 300f, 24f),
                "ROUND " + (game.ChampionshipRound + 1) + " / " + TeamCatalog.ChampionshipTracks.Length +
                "  \u2022  " + game.ChampionshipTrackName.ToUpperInvariant() + "  \u2022  2 LAPS", 14,
                Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + w - 300f, y + 26f, 250f, 30f),
                game.ChampionshipComplete ? "SEASON COMPLETE" : "SEASON IN PROGRESS", 14,
                game.ChampionshipComplete ? Yellow : Grey, TextAnchor.MiddleRight, FontStyle.Bold);

            Car[] order = new Car[game.Cars.Count];
            game.Cars.CopyTo(order);
            System.Array.Sort(order, (a, b) =>
            {
                int d = game.ChampionshipPoints[b.TeamIndex].CompareTo(game.ChampionshipPoints[a.TeamIndex]);
                return d != 0 ? d : string.Compare(a.TeamName, b.TeamName, System.StringComparison.Ordinal);
            });

            float rowY = y + 112f;
            for (int i = 0; i < order.Length; i++)
            {
                Car c = order[i];
                bool me = c.IsPlayer;
                var r = new Rect(x + 44f, rowY + i * 54f, w - 88f, 46f);
                Panel(r, me ? new Color(0.03f, 0.15f, 0.19f, 0.95f)
                            : new Color(0.02f, 0.032f, 0.05f, 0.9f));
                Panel(new Rect(r.x, r.y, 5f, r.height), c.TeamColor);

                Label(new Rect(r.x + 18f, r.y, 46f, r.height), (i + 1).ToString("00"), 16,
                    i == 0 ? Yellow : new Color(0.5f, 0.57f, 0.67f), TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                Label(new Rect(r.x + 70f, r.y, 330f, r.height), c.TeamName.ToUpperInvariant(), 17,
                    White, TextAnchor.MiddleLeft, FontStyle.Bold);
                Label(new Rect(r.x + 404f, r.y, 240f, r.height), c.DriverName, 14,
                    new Color(0.72f, 0.77f, 0.85f), TextAnchor.MiddleLeft);
                Label(new Rect(r.x + r.width - 120f, r.y, 100f, r.height),
                    game.ChampionshipPoints[c.TeamIndex] + " PTS", 18, me ? Cyan : Yellow,
                    TextAnchor.MiddleRight, FontStyle.Bold);
            }

            if (game.ChampionshipComplete)
            {
                Label(new Rect(x + 44f, y + h - 148f, w - 88f, 26f),
                    "CHAMPION: " + order[0].TeamName.ToUpperInvariant() + " \u2022 " + order[0].DriverName,
                    15, Yellow, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            if (Button(new Rect(x + 44f, y + h - 96f, 400f, 60f),
                    game.ChampionshipComplete ? "NEW SEASON" : "NEXT ROUND", true))
                game.NextChampionshipRound();
            if (Button(new Rect(x + 464f, y + h - 96f, 220f, 60f), "MAIN MENU", false))
                game.QuitToMenu();
            Label(new Rect(x + 704f, y + h - 96f, w - 748f, 60f),
                "NEXT: " + TeamCatalog.ChampionshipTracks[Mathf.Min(game.ChampionshipRound + 1,
                    TeamCatalog.ChampionshipTracks.Length - 1)].ToUpperInvariant(),
                13, Grey, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ HUD

        private static void Start(GameBootstrap game)
        {
            if (Time.unscaledTime - _lastButtonClick < 0.25f) return;
            _lastButtonClick = Time.unscaledTime;
            game.StartRace();
        }

        private static void DrawHud(GameBootstrap game, float vw, float vh)
        {
            Car p = game.Player;
            Panel(new Rect(24f, 22f, 340f, 142f), DarkPanel);
            Panel(new Rect(24f, 22f, 8f, 142f), Yellow);
            Label(new Rect(48f, 34f, 200f, 70f), "P" + p.Position + "/" + game.Cars.Count, 48, White, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(250f, 34f, 100f, 26f), "LAP", 18, Grey, TextAnchor.MiddleRight, FontStyle.Bold);
            Label(new Rect(250f, 58f, 100f, 48f), Mathf.Clamp(p.LapsCompleted + 1, 1, game.TotalLaps) + "/" + game.TotalLaps, 34, Yellow, TextAnchor.MiddleRight, FontStyle.Bold);
            Label(new Rect(48f, 112f, 300f, 32f), "RACE  " + GameBootstrap.FormatTime(game.RaceTime), 20, White, TextAnchor.MiddleLeft);

            Panel(new Rect(24f, 176f, 340f, 30f), new Color(0.02f, 0.03f, 0.05f, 0.66f));
            Label(new Rect(38f, 178f, 312f, 26f),
                p.TeamName.ToUpperInvariant() + "  \u2022  " + p.DriverName, 13,
                new Color(0.72f, 0.78f, 0.86f), TextAnchor.MiddleLeft, FontStyle.Bold);

            float sx = vw - 372f;
            Panel(new Rect(sx, 22f, 348f, 168f), DarkPanel);
            Panel(new Rect(sx + 340f, 22f, 8f, 168f), Yellow);

            float kv = p.SpeedKmh;
            float speed01 = Mathf.Clamp01(kv / (p.MaxSpeed * 3.6f));
            int gear = Mathf.Clamp(1 + Mathf.FloorToInt(speed01 * 7.5f), 1, 8);
            Label(new Rect(sx + 18f, 34f, 200f, 92f), Mathf.RoundToInt(kv).ToString("000"), 78, White, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(sx + 218f, 74f, 110f, 28f), "KM/H", 18, Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(sx + 18f, 126f, 160f, 26f), "GEAR " + gear, 19, Yellow, TextAnchor.MiddleLeft, FontStyle.Bold);

            float rev = Mathf.Repeat(speed01 * 8f, 1f);
            Panel(new Rect(sx + 18f, 158f, 312f, 10f), new Color(0.1f, 0.13f, 0.18f, 1f));
            Panel(new Rect(sx + 18f, 158f, 312f * rev, 10f), rev > 0.86f ? Red : Yellow);

            Label(new Rect(sx + 18f, 202f, 348f, 24f), "LAP " + GameBootstrap.FormatTime(p.LastLap), 16, White, TextAnchor.MiddleLeft);
            Label(new Rect(sx, 202f, 348f, 24f), "BEST " + GameBootstrap.FormatTime(p.BestLap), 16, Yellow, TextAnchor.MiddleRight, FontStyle.Bold);

            DrawMinimap(game, vw - 300f, vh - 300f, 256f);

            if (game.WrongWay)
            {
                float a = 0.55f + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.45f;
                Panel(new Rect(vw * 0.5f - 250f, 150f, 500f, 74f), new Color(0.6f, 0.02f, 0.02f, 0.72f * a));
                Label(new Rect(vw * 0.5f - 250f, 150f, 500f, 74f), "WRONG WAY", 38,
                    new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            if (game.Mode == RaceMode.Championship)
            {
                Label(new Rect(vw * 0.5f - 300f, 24f, 600f, 26f),
                    "ROUND " + (game.ChampionshipRound + 1) + " / " + TeamCatalog.ChampionshipTracks.Length +
                    "  \u2022  " + game.ChampionshipTrackName.ToUpperInvariant(), 15,
                    new Color(0.72f, 0.78f, 0.86f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else if (game.Mode == RaceMode.OnlineDuel)
            {
                Label(new Rect(vw * 0.5f - 300f, 24f, 600f, 26f),
                    "ONLINE DUEL  \u2022  10 PLAYERS", 15,
                    new Color(0.4f, 0.95f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private static void DrawMinimap(GameBootstrap game, float x, float y, float size)
        {
            Panel(new Rect(x - 8f, y - 8f, size + 16f, size + 16f), new Color(0.01f, 0.02f, 0.03f, 0.72f));
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(x, y, size, size), game.World.Minimap, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            DrawMinimapDots(game, x, y, size);
        }

        private static void DrawMinimapDots(GameBootstrap game, float x, float y, float size)
        {
            for (int i = 0; i < game.Cars.Count; i++)
            {
                Car c = game.Cars[i];
                if (c == null || c.Rb == null) continue;
                Vector2 p = game.World.Track.WorldToMinimap(c.Rb.position, 256f);
                float dx = x + p.x / 256f * size;
                float dy = y + p.y / 256f * size;
                if (c.IsPlayer)
                {
                    Rect r = new Rect(dx - 7f, dy - 7f, 14f, 14f);
                    Panel(r, new Color(0f, 0f, 0f, 0.8f));
                    Panel(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), Yellow);
                }
                else
                {
                    Panel(new Rect(dx - 4f, dy - 4f, 8f, 8f), c.TeamColor);
                }
            }
        }

        private static void DrawCountdown(GameBootstrap game, float vw, float vh)
        {
            int n = Mathf.CeilToInt(game.Countdown);
            n = Mathf.Clamp(n, 1, 3);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.05f;
            var r = new Rect(vw * 0.5f - 160f, vh * 0.5f - 250f, 320f, 260f);
            Label(new Rect(r.x + 5f, r.y + 5f, r.width, r.height), n.ToString(), Mathf.RoundToInt(150f * pulse),
                new Color(0f, 0f, 0f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(r, n.ToString(), Mathf.RoundToInt(150f * pulse), Yellow,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var g = new Rect(vw * 0.5f - 300f, vh * 0.5f + 40f, 600f, 44f);
            Label(new Rect(g.x + 2f, g.y + 2f, g.width, g.height), "GET READY", 24,
                new Color(0f, 0f, 0f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(g, "GET READY", 24, White, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void DrawPopup(GameBootstrap game, float vw, float vh)
        {
            float alpha = Mathf.Clamp01(game.LapPopupTimer / 0.5f);
            bool best = game.LapPopup.StartsWith("BEST");
            Color c = game.LapPopup.StartsWith("GO") ? new Color(0.2f, 1f, 0.45f, alpha) : best ? new Color(1f, 0.82f, 0.15f, alpha) : new Color(1f, 1f, 1f, alpha);
            Label(new Rect(vw * 0.5f - 460f, 290f, 920f, 76f), game.LapPopup, 44, c, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void DrawPause(GameBootstrap game, float vw, float vh)
        {
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.66f));
            float w = 560f, h = 520f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.02f, 0.03f, 0.05f, 0.96f));
            Panel(new Rect(x, y, 7f, h), Yellow);
            Label(new Rect(x + 40f, y + 28f, w - 80f, 70f), "PAUSED", 58, White, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (Button(new Rect(x + 80f, y + 135f, w - 160f, 62f), "RESUME", true)) game.ResumeGame();
            if (Button(new Rect(x + 80f, y + 215f, w - 160f, 56f), "RESTART RACE", false)) game.StartRace();
            if (Button(new Rect(x + 80f, y + 289f, w - 160f, 56f), "MAIN MENU", false)) game.QuitToMenu();
            Label(new Rect(x + 40f, y + 380f, w - 80f, 30f), "ESC / P  RESUME", 15, Grey, TextAnchor.MiddleCenter);
        }

        private static void DrawResults(GameBootstrap game, float vw, float vh)
        {
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.7f));
            float w = 720f, h = 640f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.02f, 0.03f, 0.05f, 0.97f));
            Panel(new Rect(x, y, 8f, h), Red);

            int pos = Mathf.Clamp(game.Player.Position, 1, game.Cars.Count);
            string headline = pos == 1 ? "VICTORY!" : pos <= 3 ? "PODIUM FINISH" : "RACE COMPLETE";
            string mode = game.Mode == RaceMode.OnlineDuel ? "ONLINE DUEL"
                        : game.Mode == RaceMode.SingleRace ? "SINGLE RACE" : "QUICK RACE";
            Label(new Rect(x + 36f, y + 18f, w - 72f, 26f), mode, 13, Grey,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(x + 36f, y + 42f, w - 72f, 36f), headline, 22,
                pos <= 3 ? Yellow : Grey, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(x + 36f, y + 78f, w - 72f, 132f), "P" + pos, 116,
                pos == 1 ? Yellow : White, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(x + 36f, y + 208f, w - 72f, 26f),
                game.Player.TeamName.ToUpperInvariant() + "  \u2022  " + game.Player.DriverName,
                17, Grey, TextAnchor.MiddleCenter, FontStyle.Bold);

            Label(new Rect(x + 80f, y + 240f, 250f, 28f), "TOTAL TIME", 16, Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 80f, y + 266f, 300f, 46f), GameBootstrap.FormatTime(game.FinishTime), 32, White, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 380f, y + 240f, 250f, 28f), "BEST LAP", 16, Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(new Rect(x + 380f, y + 266f, 300f, 46f), GameBootstrap.FormatTime(game.Player.BestLap), 32, Yellow, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (Button(new Rect(x + 100f, y + 348f, w - 200f, 64f), "RACE AGAIN", true)) game.StartRace();
            if (Button(new Rect(x + 100f, y + 428f, w - 200f, 56f), "MAIN MENU", false)) game.QuitToMenu();
            Label(new Rect(x + 60f, y + 512f, w - 120f, 26f),
                "BEST LAP " + GameBootstrap.FormatTime(game.SavedBestLap) + "   \u2022   PRESS R TO RETRY",
                14, Grey, TextAnchor.MiddleCenter);
        }

        private static void DrawTouchControls(GameBootstrap game, float vw, float vh)
        {
            if (game.State != GameState.Racing && game.State != GameState.Countdown) return;
            DrawTouchPedal(TouchLayout.Left, null, true);
            DrawTouchPedal(TouchLayout.Right, null, false);
            DrawTouchPedal(TouchLayout.Gas, "GAS", false);
            DrawTouchPedal(TouchLayout.Brake, "BRAKE", false);

            Panel(TouchLayout.Pause, new Color(0.02f, 0.03f, 0.05f, 0.55f));
            Label(TouchLayout.Pause, "II", 24, White, TextAnchor.MiddleCenter, FontStyle.Bold);
            Panel(TouchLayout.Cam, new Color(0.02f, 0.03f, 0.05f, 0.55f));
            Label(TouchLayout.Cam, "CAM", 16, White, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void DrawTouchPedal(Rect r, string text, bool leftArrow)
        {
            Panel(r, new Color(0.03f, 0.045f, 0.07f, 0.35f));
            Panel(new Rect(r.x, r.y, r.width, 3f), new Color(1f, 0.78f, 0.12f, 0.6f));
            if (text == null)
            {
                Texture2D t = TextureFactory.Arrow(leftArrow);
                float s = 60f;
                Rect icon = new Rect(r.center.x - s * 0.5f, r.center.y - s * 0.5f, s, s);
                GUI.color = new Color(1f, 1f, 1f, 0.75f);
                GUI.DrawTexture(icon, t, ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
            }
            else
            {
                Label(r, text, 24, new Color(1f, 1f, 1f, 0.82f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private static void DrawHelp(float vw, float vh, bool menu = false)
        {
            if (!menu) Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.72f));
            float w = 760f, h = 620f;
            float x = vw * 0.5f - w * 0.5f, y = vh * 0.5f - h * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.02f, 0.03f, 0.05f, 0.97f));
            Panel(new Rect(x, y, 7f, h), Yellow);
            Label(new Rect(x + 40f, y + 24f, w - 80f, 60f), "HOW TO PLAY", 42, White, TextAnchor.MiddleCenter, FontStyle.Bold);

            string[] lines =
            {
                "KEYBOARD",
                "W / UP             Accelerate",
                "S / DOWN           Brake and reverse",
                "A D / LEFT RIGHT   Steer",
                "SPACE              Handbrake",
                "C                  Change camera",
                "R                  Restart race",
                "ESC / P            Pause",
                "",
                "TOUCH",
                "Left / right pads  Steer",
                "GAS / BRAKE        Throttle and brake",
                "II / CAM           Pause and camera"
            };
            float ly = y + 96f;
            for (int i = 0; i < lines.Length; i++)
            {
                bool header = lines[i] == "KEYBOARD" || lines[i] == "TOUCH";
                Label(new Rect(x + 80f, ly, w - 160f, 28f), lines[i], header ? 19 : 17,
                    header ? Yellow : White, TextAnchor.MiddleLeft, header ? FontStyle.Bold : FontStyle.Normal);
                ly += header ? 34f : 27f;
            }

            if (Button(new Rect(x + 220f, y + h - 82f, w - 440f, 54f), "CLOSE", true))
            {
                GameBootstrap g = GameBootstrap.Instance;
                if (g != null) g.ShowHelp = false;
            }
        }

        private static void DrawTrailerCard(GameBootstrap game, float vw, float vh)
        {
            float a = Mathf.Clamp01(game.TrailerCard);
            Panel(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, a));
            Color c = new Color(1f, 1f, 1f, a);
            Label(new Rect(0f, vh * 0.40f, vw, 130f), "FORMULA RACER", 96, c,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(new Rect(0f, vh * 0.40f + 118f, vw, 40f),
                "TEN TEAMS.  TEN DRIVERS.  ONE TITLE.", 20,
                new Color(1f, 0.78f, 0.12f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ primitives

        private static bool SmallButton(Rect r, string text)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Panel(r, hover ? new Color(0.12f, 0.17f, 0.24f, 0.95f)
                           : new Color(0.04f, 0.055f, 0.08f, 0.9f));
            Label(r, text, 14, hover ? White : new Color(0.72f, 0.77f, 0.85f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            return GUI.Button(r, GUIContent.none, _hit);
        }

        private static void Outline(Rect r, Color c, float t)
        {
            Panel(new Rect(r.x, r.y, r.width, t), c);
            Panel(new Rect(r.x, r.y + r.height - t, r.width, t), c);
            Panel(new Rect(r.x, r.y, t, r.height), c);
            Panel(new Rect(r.x + r.width - t, r.y, t, r.height), c);
        }

        private static void Panel(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, TextureFactory.White);
            GUI.color = Color.white;
        }

        private static void Label(Rect r, string s, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            _label.fontSize = size;
            _label.alignment = anchor;
            _label.fontStyle = style;
            _label.richText = false;
            _label.wordWrap = false;
            _label.clipping = TextClipping.Clip;
            _label.normal.textColor = color;
            _label.hover.textColor = color;
            _label.active.textColor = color;
            _label.focused.textColor = color;
            GUI.Label(r, s, _label);
        }

        private static bool Button(Rect r, string text, bool primary)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Color bg = primary
                ? (hover ? new Color(1f, 0.84f, 0.24f) : new Color(1f, 0.72f, 0.06f))
                : (hover ? new Color(0.18f, 0.23f, 0.31f) : new Color(0.07f, 0.09f, 0.13f));
            Panel(r, bg);
            if (primary) Panel(new Rect(r.x, r.y, 6f, r.height), Red);
            Label(r, text, primary ? 24 : 20, primary ? new Color(0.05f, 0.05f, 0.06f) : White,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            return GUI.Button(r, GUIContent.none, _hit);
        }
    }
}
