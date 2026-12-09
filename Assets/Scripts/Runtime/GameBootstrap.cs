using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FormulaRacer
{
    public enum GameState { Loading, Menu, Countdown, Racing, Paused, Finished }
    public enum RaceMode { QuickRace, SingleRace, Championship, OnlineDuel }

    /// <summary>Entry point and race director. Builds the entire game at runtime.</summary>
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance;

        public WorldBuilder World;
        public List<Car> Cars = new List<Car>();
        public Car Player;
        public ChaseCamera CameraRig;
        public GameState State = GameState.Loading;
        public GameState StateBeforePause = GameState.Racing;
        public RaceMode Mode = RaceMode.QuickRace;

        public int TotalLaps = 3;
        public float RaceTime;
        public float Countdown = 3.2f;
        public int LastCount = 99;
        public int FinishPosition;
        public float FinishTime;
        public float SavedBestLap = -1f;
        public List<Car> FinishOrder = new List<Car>();

        public bool ShowHelp;
        public bool TouchControlsEnabled;
        public bool IsMobile;
        public string LapPopup = "";
        public float LapPopupTimer;
        public bool WrongWay;

        // Menu / loading
        public float LoadingProgress;
        public string LoadingStage = "ASSEMBLING CIRCUIT";
        public float LoadingTimer;
        public int MenuPage;                 // 0 = modes, 1 = circuits, 2 = duel lobby
        public int MenuFocus = -1;           // highlighted mode card (trailer / keyboard)
        public float LobbyOpenedAt;

        // Championship
        public int ChampionshipRound;
        public bool ChampionshipComplete;
        public bool ShowStandings;
        public readonly int[] ChampionshipPoints = new int[10];

        // Trailer capture
        public float FadeAlpha;
        public float TrailerCard;

        private const float LoadingDuration = 2.4f;

        private AudioSource _beepSource;
        private int _lastPlayerLaps;
        private readonly List<Car> _unfinished = new List<Car>(8);
        private AIDriver _demoAi;
        private bool _autoShot;
        private bool _menuShot;
        private bool _carShot;
        private bool _gridShot;
        private bool _uiShot;
        private bool _champTest;
        private float _autoTimer;
        private int _autoShotIndex;
        private int _carShotIndex;

        private GameObject _worldRoot;

        private bool _trailer;
        private bool _trailerRaceStarted;
        private bool _trailerDone;
        private float _trailerQuitAt;
        private int _trailerFrame;
        private string _trailerDir;

        private static readonly int[] PointsTable = { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrap()
        {
            if (Object.FindFirstObjectByType<GameBootstrap>() == null)
            {
                var go = new GameObject("GameBootstrap");
                go.AddComponent<GameBootstrap>();
            }
        }

        private void Awake()
        {
            // This repository has been converted to Tactical Strike; keep the legacy racing director dormant.
            enabled = false;
            return;
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.fixedDeltaTime = 1f / 60f;
            Physics.gravity = new Vector3(0f, -25f, 0f);
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;
            AudioListener.volume = 0.8f;

            IsMobile = Application.isMobilePlatform;
            TouchControlsEnabled = PlayerPrefs.GetInt("TouchControls", IsMobile ? 1 : 0) == 1;
            SavedBestLap = PlayerPrefs.GetFloat("BestLap", -1f);

            string[] startupArgs = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < startupArgs.Length - 1; i++)
            {
                if (startupArgs[i] == "-track") TrackCatalog.SelectedName = startupArgs[i + 1];
            }

            BuildWorld(TrackCatalog.SelectedName);
            CreateCars();

            var camGo = new GameObject("Main Camera");
            var postFx = camGo.AddComponent<RacePostFX>();
            postFx.Enabled = !Application.isMobilePlatform;
            postFx.Exposure = 1.05f;
            postFx.BloomIntensity = 0.30f;
            postFx.Vignette = 0.20f;
            CameraRig = camGo.AddComponent<ChaseCamera>();
            CameraRig.Target = Player;
            CameraRig.Game = this;
            camGo.transform.position = Player.transform.position + new Vector3(30f, 20f, 30f);

            _beepSource = gameObject.AddComponent<AudioSource>();
            _beepSource.spatialBlend = 0f;
            _beepSource.playOnAwake = false;

            State = GameState.Loading;
            LoadingTimer = 0f;
            LoadingProgress = 0f;
            _lastPlayerLaps = 0;

            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-trailer")
                {
                    _trailer = true;
                    _trailerDir = System.IO.Path.Combine(
                        System.IO.Directory.GetParent(Application.dataPath).FullName, "trailer_frames");
                    System.IO.Directory.CreateDirectory(_trailerDir);
                    Time.captureFramerate = 30;
                    break;
                }
                if (args[i] == "-autoshot")
                {
                    _autoShot = true;
                    _demoAi = new AIDriver { Skill = 1.0f, LaneOffset = 0f, Phase = 0.4f };
                    EnterMenu();
                    StartRace();
                    break;
                }
                if (args[i] == "-menushot")
                {
                    _menuShot = true;
                    EnterMenu();
                    break;
                }
                if (args[i] == "-uishot")
                {
                    _uiShot = true;
                    EnterMenu();
                    break;
                }
                if (args[i] == "-championtest")
                {
                    _champTest = true;
                    StartChampionship();
                    break;
                }
                if (args[i] == "-carshot")
                {
                    _carShot = true;
                    EnterMenu();
                    StartRace();
                    break;
                }
                if (args[i] == "-gridshot")
                {
                    _gridShot = true;
                    EnterMenu();
                    StartRace();
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ world

        private void BuildWorld(string trackName)
        {
            if (!string.IsNullOrEmpty(trackName)) TrackCatalog.SelectedName = trackName;
            if (_worldRoot != null) Object.DestroyImmediate(_worldRoot);

            _worldRoot = new GameObject("WorldContainer");
            var before = new HashSet<GameObject>(SceneManager.GetActiveScene().GetRootGameObjects());

            World = new WorldBuilder();
            World.Build();

            foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go == _worldRoot || before.Contains(go)) continue;
                go.transform.SetParent(_worldRoot.transform, true);
            }
        }

        private void CreateCars()
        {
            for (int i = 0; i < Cars.Count; i++)
                if (Cars[i] != null) Object.DestroyImmediate(Cars[i].gameObject);
            Cars.Clear();
            Player = null;

            TeamInfo[] teams = TeamCatalog.Teams;
            for (int i = 0; i < teams.Length; i++)
            {
                bool isPlayer = i == teams.Length - 1;
                Car car = CarFactory.Create(World, i, isPlayer, teams[i], 72f);
                car.TeamIndex = i;
                Cars.Add(car);
                if (isPlayer) Player = car;
            }

            if (CameraRig != null) CameraRig.Target = Player;
        }

        private void LoadTrack(string trackName)
        {
            BuildWorld(trackName);
            CreateCars();
            State = GameState.Menu;
            if (World.MenuStage != null) World.MenuStage.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ menu

        public void EnterMenu()
        {
            State = GameState.Menu;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            MenuPage = 0;
            MenuFocus = -1;
            ShowHelp = false;
            ShowStandings = false;
            WrongWay = false;
            LapPopup = "";
            LapPopupTimer = 0f;
            LoadingProgress = 1f;

            for (int i = 0; i < Cars.Count; i++)
            {
                if (Cars[i] == null) continue;
                Cars[i].gameObject.SetActive(Cars[i].IsPlayer);
            }

            if (World != null && World.MenuStage != null)
                World.MenuStage.gameObject.SetActive(true);

            ParkPlayerOnStage();
            if (CameraRig != null) CameraRig.SnapMenu();
        }

        private void ParkPlayerOnStage()
        {
            if (Player == null || World == null || World.Track == null) return;
            const float d = -20f;
            Vector3 pos = World.MenuStage != null ? World.MenuStage.position : World.Track.PointAt(d);
            Quaternion rot = Quaternion.LookRotation(World.Track.TangentAt(d), Vector3.up);
            Player.SetMenuPose(pos, rot);
        }

        // ------------------------------------------------------------------ modes

        public void StartQuickRace()
        {
            Mode = RaceMode.QuickRace;
            TotalLaps = 3;
            MenuPage = 0;
            StartRace();
        }

        public void StartSingleRace(string trackName)
        {
            Mode = RaceMode.SingleRace;
            TotalLaps = 3;
            MenuPage = 0;
            LoadTrack(trackName);
            StartRace();
        }

        public void StartChampionship()
        {
            Mode = RaceMode.Championship;
            ChampionshipRound = 0;
            ChampionshipComplete = false;
            TotalLaps = 2;
            MenuPage = 0;
            for (int i = 0; i < ChampionshipPoints.Length; i++) ChampionshipPoints[i] = 0;
            LoadTrack(TeamCatalog.ChampionshipTracks[0]);
            StartRace();
        }

        public void NextChampionshipRound()
        {
            if (ChampionshipComplete)
            {
                StartChampionship();
                return;
            }

            ChampionshipRound = Mathf.Min(ChampionshipRound + 1,
                                          TeamCatalog.ChampionshipTracks.Length - 1);
            TotalLaps = 2;
            ShowStandings = false;
            MenuPage = 0;
            LoadTrack(TeamCatalog.ChampionshipTracks[ChampionshipRound]);
            StartRace();
        }

        public void StartOnlineDuel()
        {
            Mode = RaceMode.OnlineDuel;
            TotalLaps = 2;
            MenuPage = 0;
            StartRace();
        }

        private void AwardChampionshipPoints()
        {
            var order = new List<Car>(FinishOrder);
            var rest = new List<Car>();
            for (int i = 0; i < Cars.Count; i++)
                if (!Cars[i].Finished) rest.Add(Cars[i]);
            rest.Sort((a, b) => b.RaceDistance.CompareTo(a.RaceDistance));
            order.AddRange(rest);

            for (int i = 0; i < order.Count && i < PointsTable.Length; i++)
                ChampionshipPoints[order[i].TeamIndex] += PointsTable[i];

            ChampionshipComplete = ChampionshipRound >= TeamCatalog.ChampionshipTracks.Length - 1;
            ShowStandings = true;
        }

        public string ChampionshipTrackName
        {
            get
            {
                int i = Mathf.Clamp(ChampionshipRound, 0, TeamCatalog.ChampionshipTracks.Length - 1);
                return TeamCatalog.ChampionshipTracks[i];
            }
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            if (Player == null) return;
            float dt = Time.deltaTime;

            if (_trailer) UpdateTrailer();
            else
            {
                if (_autoShot) UpdateAutoShot();
                if (_menuShot) UpdateMenuShot();
                if (_carShot) UpdateCarShot();
                if (_gridShot) UpdateGridShot();
                if (_uiShot) UpdateUiShot();
                if (_champTest) UpdateChampTest();
            }

            TouchLayout.Update(Screen.width, Screen.height, TouchControlsEnabled);
            HandleGlobalKeys();

            switch (State)
            {
                case GameState.Loading:
                    if (!_trailer)
                    {
                        LoadingTimer += Time.unscaledDeltaTime;
                        LoadingProgress = Mathf.Clamp01(LoadingTimer / LoadingDuration);
                        if (LoadingProgress < 0.35f) LoadingStage = "ASSEMBLING CIRCUIT";
                        else if (LoadingProgress < 0.68f) LoadingStage = "INSTALLING TEAMS";
                        else if (LoadingProgress < 0.92f) LoadingStage = "CALIBRATING TELEMETRY";
                        else LoadingStage = "READY TO RACE";
                        if (LoadingProgress >= 1f) EnterMenu();
                    }
                    break;

                case GameState.Menu:
                    Player.SteerInput = 0f;
                    Player.ThrottleInput = 0f;
                    Player.BrakeInput = 0f;
                    break;

                case GameState.Countdown:
                    UpdateCountdown(dt);
                    Player.SteerInput = 0f;
                    Player.ThrottleInput = 0f;
                    Player.BrakeInput = 0f;
                    break;

                case GameState.Racing:
                    RaceTime += dt;
                    HandlePlayerInput(dt);
                    UpdateCars(dt);
                    UpdatePositions();
                    UpdateLapPopup(dt);
                    CheckWrongWay();
                    break;

                case GameState.Finished:
                    UpdatePositions();
                    UpdateLapPopup(dt);
                    break;
            }
        }

        private void HandleGlobalKeys()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (State == GameState.Racing || State == GameState.Countdown)
                    PauseGame();
                else if (State == GameState.Paused)
                    ResumeGame();
                else if (State == GameState.Menu && !ShowHelp)
                    QuitGame();
            }

            if (State == GameState.Racing || State == GameState.Countdown)
            {
                if (Input.GetKeyDown(KeyCode.R)) StartRace();
                if (Input.GetKeyDown(KeyCode.C) && CameraRig != null) CameraRig.ToggleMode();
            }
            else if (State == GameState.Finished)
            {
                if (Input.GetKeyDown(KeyCode.R))
                {
                    if (ShowStandings)
                    {
                        if (Input.GetKey(KeyCode.LeftShift)) StartRace();
                    }
                    else StartRace();
                }
            }
            else if (State == GameState.Menu)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                    StartQuickRace();
            }
        }

        private void HandlePlayerInput(float dt)
        {
            if ((_autoShot || _trailer) && _demoAi != null)
            {
                _demoAi.Update(Player, World.Track, Cars, dt);
                Player.Handbrake = false;
                return;
            }

            float steer = 0f, throttle = 0f, brake = 0f;
            bool handbrake = false;

            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steer += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) throttle = 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) brake = 1f;
            if (Input.GetKey(KeyCode.Space)) handbrake = true;

            if (TouchControlsEnabled)
            {
                TouchLayout.HandleTouches(ref steer, ref throttle, ref brake, out bool touchHandbrake);
                if (touchHandbrake) handbrake = true;
            }

            Player.SteerInput = Mathf.MoveTowards(Player.SteerInput, Mathf.Clamp(steer, -1f, 1f), dt * 5f);
            Player.ThrottleInput = throttle;
            Player.BrakeInput = brake;
            Player.Handbrake = handbrake;

            if (TouchLayout.PausePressed || Input.GetKeyDown(KeyCode.Escape))
                PauseGame();
            if (TouchLayout.CameraPressed && CameraRig != null)
                CameraRig.ToggleMode();
        }

        private void UpdateCountdown(float dt)
        {
            Countdown -= dt;
            int n = Mathf.CeilToInt(Countdown);
            if (n != LastCount && n >= 1 && n <= 3)
            {
                LastCount = n;
                _beepSource.PlayOneShot(AudioBank.BeepLow, 0.9f);
            }
            if (Countdown <= 0f)
            {
                State = GameState.Racing;
                RaceTime = 0f;
                _lastPlayerLaps = 0;
                for (int i = 0; i < Cars.Count; i++)
                {
                    Cars[i].ControlsLocked = false;
                    Cars[i].LapStartTime = 0f;
                }
                Player.LapStartTime = 0f;
                _beepSource.PlayOneShot(AudioBank.BeepHigh, 0.9f);
                ShowPopup("GO!", 1.2f);
            }
        }

        private void UpdateCars(float dt)
        {
            for (int i = 0; i < Cars.Count; i++)
            {
                Car c = Cars[i];
                c.UpdateRace(World.Track, RaceTime);
                if (!c.Finished && c.LapsCompleted >= TotalLaps)
                    RegisterFinish(c);
            }
        }

        private void RegisterFinish(Car car)
        {
            if (car == null || FinishOrder.Contains(car)) return;
            FinishOrder.Add(car);
            car.Finished = true;
            car.FinishTime = RaceTime;
            car.ControlsLocked = true;
            car.ThrottleInput = 0f;
            car.BrakeInput = 1f;

            if (car.IsPlayer)
            {
                FinishPosition = FinishOrder.Count;
                FinishTime = RaceTime;
                State = GameState.Finished;
                Time.timeScale = 1f;
                AudioListener.pause = false;
                if (Player.BestLap > 0f && (SavedBestLap < 0f || Player.BestLap < SavedBestLap))
                {
                    SavedBestLap = Player.BestLap;
                    PlayerPrefs.SetFloat("BestLap", SavedBestLap);
                    PlayerPrefs.Save();
                }
                for (int i = 0; i < Cars.Count; i++)
                {
                    if (!Cars[i].Finished)
                    {
                        Cars[i].ControlsLocked = true;
                        Cars[i].ThrottleInput = 0f;
                        Cars[i].BrakeInput = 1f;
                    }
                }

                if (Mode == RaceMode.Championship) AwardChampionshipPoints();
            }
        }

        private void UpdatePositions()
        {
            _unfinished.Clear();
            for (int i = 0; i < Cars.Count; i++)
                if (!Cars[i].Finished) _unfinished.Add(Cars[i]);
            _unfinished.Sort((a, b) => b.RaceDistance.CompareTo(a.RaceDistance));

            int pos = FinishOrder.Count + 1;
            for (int i = 0; i < _unfinished.Count; i++) _unfinished[i].Position = pos + i;
            for (int i = 0; i < FinishOrder.Count; i++) FinishOrder[i].Position = i + 1;
        }

        private void UpdateLapPopup(float dt)
        {
            if (LapPopupTimer > 0f) LapPopupTimer -= dt;

            if (Player.LapsCompleted > _lastPlayerLaps && Player.LapsCompleted > 0)
            {
                bool best = Player.LastLap > 0f && Mathf.Approximately(Player.LastLap, Player.BestLap);
                if (best) ShowPopup("BEST LAP  " + FormatTime(Player.LastLap), 2.4f);
                else ShowPopup("LAP " + Mathf.Clamp(Player.LapsCompleted + 1, 1, TotalLaps) + " / " + TotalLaps + "   " + FormatTime(Player.LastLap), 2.0f);
                _lastPlayerLaps = Player.LapsCompleted;
            }
        }

        private void CheckWrongWay()
        {
            if (Player.Rb == null) return;
            float p = World.Track.ProgressAt(Player.Rb.position);
            WrongWay = Vector3.Dot(Player.Forward, World.Track.TangentAt(p)) < -0.35f && Player.SpeedKmh > 12f;
        }

        public void StartRace()
        {
            if (World == null || Player == null) return;
            FinishOrder.Clear();
            FinishPosition = 0;
            FinishTime = 0f;
            RaceTime = 0f;
            Countdown = 3.2f;
            LastCount = 99;
            LapPopup = "";
            LapPopupTimer = 0f;
            _lastPlayerLaps = 0;
            WrongWay = false;
            ShowHelp = false;
            ShowStandings = false;
            MenuFocus = -1;
            MenuPage = 0;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (World.MenuStage != null) World.MenuStage.gameObject.SetActive(false);

            for (int i = 0; i < Cars.Count; i++)
            {
                Car c = Cars[i];
                c.gameObject.SetActive(true);
                c.EnablePhysics();

                Vector3 pos;
                Quaternion rot;
                World.GetGridPose(i, out pos, out rot);
                c.Teleport(pos, rot);
                c.ResetRaceState();
                c.UpdateRace(World.Track, 0f);

                if (c.Ai != null)
                {
                    c.Ai.Skill = Mode == RaceMode.OnlineDuel ? 0.995f - i * 0.004f
                                                             : 0.982f - i * 0.008f;
                    c.Ai.Reset();
                }
            }

            UpdatePositions();
            State = GameState.Countdown;
            if (CameraRig != null) CameraRig.SnapRace();
            PlayerPrefs.SetInt("TouchControls", TouchControlsEnabled ? 1 : 0);
            _beepSource.PlayOneShot(AudioBank.Click, 0.7f);
        }

        public void PauseGame()
        {
            if (State != GameState.Racing && State != GameState.Countdown) return;
            StateBeforePause = State;
            State = GameState.Paused;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            State = StateBeforePause;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        public void QuitToMenu()
        {
            EnterMenu();
        }

        public void ToggleTouchControls()
        {
            TouchControlsEnabled = !TouchControlsEnabled;
            PlayerPrefs.SetInt("TouchControls", TouchControlsEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ShowPopup(string text, float duration)
        {
            LapPopup = text;
            LapPopupTimer = duration;
        }

        public void CameraShake(float amount)
        {
            if (CameraRig != null) CameraRig.Shake(amount);
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--.---";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float rest = seconds - minutes * 60f;
            int secs = Mathf.FloorToInt(rest);
            int ms = Mathf.FloorToInt((rest - secs) * 1000f);
            return minutes.ToString("00") + ":" + secs.ToString("00") + "." + ms.ToString("000");
        }

        // ------------------------------------------------------------------ captures

        private void UpdateAutoShot()
        {
            _autoTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_autoShotIndex == 0 && _autoTimer > 5.0f)
            {
                CaptureShot("autoshot_race_1.png");
                _autoShotIndex = 1;
            }
            else if (_autoShotIndex == 1 && _autoTimer > 10.0f)
            {
                CaptureShot("autoshot_race_2.png");
                _autoShotIndex = 2;
            }
            else if (_autoShotIndex == 2 && _autoTimer > 15.0f)
            {
                CaptureShot("autoshot_race_3.png");
                _autoShotIndex = 3;
            }
            else if (_autoShotIndex == 3 && _autoTimer > 16.0f)
            {
                _autoShotIndex = 4;
                QuitGame();
            }
        }

        /// <summary>Dev-only: orbit the camera around the player car and save asset shots.</summary>
        private void UpdateCarShot()
        {
            if (CameraRig == null || Player == null) return;
            _autoTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float[] angles = { 35f, 90f, 145f, 215f, 270f, 325f };
            if (_carShotIndex >= angles.Length)
            {
                if (_autoTimer > 1.2f + angles.Length * 0.8f) QuitGame();
                return;
            }
            CameraRig.CarShot = true;
            CameraRig.CarShotAngle = angles[_carShotIndex];
            if (_autoTimer > 1.0f + _carShotIndex * 0.8f)
            {
                CaptureShot("carshot_" + _carShotIndex + ".png");
                _carShotIndex++;
            }
        }

        /// <summary>Dev-only: wide shot of the starting grid, then quit.</summary>
        private void UpdateGridShot()
        {
            if (CameraRig == null) return;
            _autoTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            CameraRig.GridShot = true;
            if (_autoShotIndex == 0 && _autoTimer > 1.2f)
            {
                CaptureShot("gridshot.png");
                _autoShotIndex = 1;
            }
            else if (_autoShotIndex == 1 && _autoTimer > 2.0f)
            {
                QuitGame();
            }
        }

        private void UpdateMenuShot()
        {
            _autoTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_autoShotIndex == 0 && _autoTimer > 3.0f)
            {
                CaptureShot("autoshot_menu.png");
                _autoShotIndex = 1;
            }
            else if (_autoShotIndex == 1 && _autoTimer > 4.0f)
            {
                _autoShotIndex = 2;
                QuitGame();
            }
        }

        /// <summary>Dev-only: capture each menu page in turn for layout checks.</summary>
        private void UpdateUiShot()
        {
            _autoTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_autoShotIndex == 0 && _autoTimer > 1.0f)
            {
                CaptureShot("ui_menu.png");
                _autoShotIndex = 1;
            }
            else if (_autoShotIndex == 1 && _autoTimer > 1.5f)
            {
                MenuPage = 1;
                _autoShotIndex = 2;
            }
            else if (_autoShotIndex == 2 && _autoTimer > 2.2f)
            {
                CaptureShot("ui_tracks.png");
                _autoShotIndex = 3;
            }
            else if (_autoShotIndex == 3 && _autoTimer > 2.7f)
            {
                MenuPage = 2;
                LobbyOpenedAt = Time.unscaledTime - 3f;
                _autoShotIndex = 4;
            }
            else if (_autoShotIndex == 4 && _autoTimer > 3.4f)
            {
                CaptureShot("ui_lobby.png");
                _autoShotIndex = 5;
            }
            else if (_autoShotIndex == 5 && _autoTimer > 3.9f)
            {
                SetupFakeStandings();
                _autoShotIndex = 6;
            }
            else if (_autoShotIndex == 6 && _autoTimer > 4.6f)
            {
                CaptureShot("ui_standings.png");
                _autoShotIndex = 7;
            }
            else if (_autoShotIndex == 7 && _autoTimer > 5.8f)
            {
                QuitGame();
            }
        }

        private void SetupFakeStandings()
        {
            Mode = RaceMode.Championship;
            State = GameState.Finished;
            ChampionshipRound = 1;
            ShowStandings = true;
            int[] pts = { 44, 40, 33, 28, 24, 18, 14, 9, 6, 2 };
            for (int i = 0; i < pts.Length && i < ChampionshipPoints.Length; i++)
                ChampionshipPoints[i] = pts[i];
        }

        /// <summary>Dev-only: finish a championship round instantly and advance to the next circuit.</summary>
        private void UpdateChampTest()
        {
            _autoTimer += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_autoShotIndex == 0 && _autoTimer > 5.0f)
            {
                Player.LapsCompleted = TotalLaps;
                _autoShotIndex = 1;
            }
            else if (_autoShotIndex == 1 && _autoTimer > 6.2f)
            {
                CaptureShot("champ_standings.png");
                _autoShotIndex = 2;
            }
            else if (_autoShotIndex == 2 && _autoTimer > 7.2f)
            {
                NextChampionshipRound();
                _autoShotIndex = 3;
            }
            else if (_autoShotIndex == 3 && _autoTimer > 10.5f)
            {
                CaptureShot("champ_round2.png");
                _autoShotIndex = 4;
            }
            else if (_autoShotIndex == 4 && _autoTimer > 12.0f)
            {
                QuitGame();
            }
        }

        private void CaptureShot(string file)
        {
            string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
            string path = System.IO.Path.Combine(dir, file);
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("AUTOSHOT " + path + " frame=" + Time.frameCount +
                      " real=" + Time.realtimeSinceStartup.ToString("0.00") +
                      " game=" + Time.time.ToString("0.00") +
                      " dt=" + Time.deltaTime.ToString("0.000") +
                      " fps=" + (Time.smoothDeltaTime > 0f ? (1f / Time.smoothDeltaTime).ToString("0") : "?"));
        }

        // ------------------------------------------------------------------ trailer

        /// <summary>
        /// Dev-only: renders the loading screen, hero-car menu and a race at a fixed
        /// 30 fps and writes every frame to trailer_frames/ for offline encoding.
        /// </summary>
        private void UpdateTrailer()
        {
            if (_trailerDone)
            {
                if (Time.realtimeSinceStartup > _trailerQuitAt) QuitGame();
                return;
            }

            float t = _trailerFrame / 30f;

            if (t < 2.4f)
            {
                State = GameState.Loading;
                LoadingProgress = Mathf.Clamp01(t / 2.4f);
                LoadingStage = LoadingProgress < 0.35f ? "ASSEMBLING CIRCUIT"
                             : LoadingProgress < 0.68f ? "INSTALLING TEAMS"
                             : LoadingProgress < 0.92f ? "CALIBRATING TELEMETRY"
                             : "READY TO RACE";
                FadeAlpha = 0f;
            }
            else
            {
                if (State == GameState.Loading)
                {
                    EnterMenu();
                    FadeAlpha = 1f;
                }

                if (!_trailerRaceStarted && t < 7.2f)
                {
                    State = GameState.Menu;
                    FadeAlpha = Mathf.Clamp01(1f - (t - 2.4f) / 0.6f);
                    float cycle = (t - 2.8f) % 2.2f;
                    MenuFocus = cycle < 0.55f ? 0 : cycle < 1.1f ? 1 : cycle < 1.65f ? 2 : 3;
                }
                else
                {
                    if (!_trailerRaceStarted)
                    {
                        _trailerRaceStarted = true;
                        MenuFocus = -1;
                        FadeAlpha = 1f;
                        StartRace();
                        _demoAi = new AIDriver { Skill = 1.0f, LaneOffset = 0f, Phase = 0.4f };
                    }

                    FadeAlpha = Mathf.MoveTowards(FadeAlpha, 0f, Time.deltaTime * 3.2f);
                    if (t > 20.8f)
                        FadeAlpha = Mathf.Max(FadeAlpha, Mathf.Clamp01((t - 20.8f) / 1.0f));
                    TrailerCard = Mathf.Clamp01((t - 21.4f) / 0.8f);
                    if (CameraRig != null)
                        CameraRig.TrailerShot = t > 12.2f && t < 14.2f ? 1 : 0;

                    if (t > 22.6f)
                    {
                        _trailerDone = true;
                        _trailerQuitAt = Time.realtimeSinceStartup + 5f;
                        Time.captureFramerate = 0;
                        return;
                    }
                }
            }

            string file = "trailer_" + _trailerFrame.ToString("0000") + ".png";
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_trailerDir, file));
            _trailerFrame++;
        }

        private void OnGUI()
        {
            GameUI.Draw(this);
        }

        private void OnApplicationQuit()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            AudioListener.pause = false;
        }
    }
}
