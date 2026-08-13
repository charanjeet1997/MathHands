using System;
using System.Collections;
using CommanTickManager;
using DataBindingFramework;
using ServiceLocatorFramework;
using UnityEngine;

// Mediapipe.Unity is deliberately not imported: it declares its own Screen type, which
// would make every UnityEngine.Screen call here ambiguous. Its types are qualified below.

namespace MathHands
{
    /// <summary>
    /// Owns the application and the run: device settings, camera bring-up, and the
    /// problem -> answer -> feedback loop that continues until the lives are gone.
    ///
    /// A wrong answer costs nothing. Only the expiring clock consumes a life, because the
    /// player's fingers pass through wrong counts on the way to the right one and those
    /// transitional values must never end a run.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour, ITick
    {
        [Header("Dependencies")]
        [SerializeField] private CameraPermissionManager _permission;
        [SerializeField] private CameraFeedProvider _feed;

        [Tooltip("Assets/MathHands/Data/ScoreDataContainer.asset")]
        [SerializeField] private ScoreDataContainer _scoreData;

        [Header("Startup")]
        [Tooltip("Seconds to wait for the camera before giving up and showing an error.")]
        [SerializeField] private float _cameraTimeout = 15f;
        [SerializeField] private int _targetFrameRate = 60;

        [Header("Run")]
        [SerializeField] private float _secondsPerProblem = 10f;
        [SerializeField] private int _startingLives = 3;
        [SerializeField] private int _promoteAfterCorrect = 5;
        [SerializeField] private float _feedbackSeconds = 1f;

        [Header("Input")]
        [Tooltip("Hold time before a steady finger count is accepted as an answer.")]
        [SerializeField] private float _holdSeconds = 0.6f;

        private bool _ticking;

        private HandCountService _hands;
        private ProblemService _problems;
        private LevelManager _levels;
        private ScoreManager _score;
        private LivesManager _lives;
        private RoundTimer _timer;

        public Property<GameState> GameStateProperty { get; } = new Property<GameState>();

        public GameState State => GameStateProperty.Value;
        public Problem CurrentProblem { get; private set; }
        public bool CameraReady { get; private set; }

        public event Action<Problem> ProblemChanged;
        public event Action<int> AnswerWrong;
        public event Action AnswerCorrect;
        public event Action TimedOut;
        public event Action<string> StatusChanged;
        public event Action StartupCompleted;

        /// <summary>Carries the live feed to whatever displays it.</summary>
        public event Action<RenderTexture> CameraFeedReady;

        // --- Lifecycle --------------------------------------------------------

        private void Awake()
        {
            // Portrait only: the game assumes a propped-up phone and two free hands.
            Screen.orientation = ScreenOrientation.Portrait;

            // The player's hands are busy, so nothing touches the screen for minutes at a time.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = _targetFrameRate;

            GameStateProperty.Value = GameState.Splash;

            RegisterServices();
        }

        /// <summary>
        /// The one place anything is constructed. Everything else resolves from the
        /// locator, so swapping an implementation is a single-line change here.
        /// Guarded with Has so a scene reload does not fight the existing registrations.
        /// </summary>
        private void RegisterServices()
        {
            ServiceLocator locator = ServiceLocator.Current;
            locator.Register(this);

            if (locator.Has<ScoreManager>())
            {
                // Already built by a previous load of this scene.
                Resolve(locator);
                return;
            }

            // Registered as well as consumed: GestureBridge resolves it to push each
            // frame's finger count in. Registered as the concrete type so the bridge
            // cannot pick up something it is unable to submit to.
            MediaPipeHandLandmarkProvider provider = new MediaPipeHandLandmarkProvider();
            locator.Register(provider);

            locator.Register(new ProblemService());
            locator.Register(new LevelManager(_promoteAfterCorrect));
            locator.Register(new ScoreManager());
            locator.Register(new LivesManager(_startingLives));
            locator.Register(new RoundTimer(_secondsPerProblem));
            locator.Register(new HandCountService(provider, _holdSeconds));

            if (_scoreData == null)
            {
                _scoreData = ScriptableObject.CreateInstance<ScoreDataContainer>();
                Debug.LogWarning("[GameManager] Score Data Container is not assigned. " +
                                 "Assign Assets/MathHands/Data/ScoreDataContainer.asset " +
                                 "so scores show up in the inspector.");
            }

            GamePersistantManager persistence = new GamePersistantManager(_scoreData);
            persistence.LoadAll();

            locator.Register(persistence);
            locator.Register(new LeaderboardService(_scoreData, persistence));

            Resolve(locator);
        }

        private void Resolve(ServiceLocator locator)
        {
            _hands = locator.Get<HandCountService>();
            _problems = locator.Get<ProblemService>();
            _levels = locator.Get<LevelManager>();
            _score = locator.Get<ScoreManager>();
            _lives = locator.Get<LivesManager>();
            _timer = locator.Get<RoundTimer>();
        }

        private void OnEnable()
        {
            RegisterTick();

            if (_hands == null)
            {
                return;
            }

            _hands.CountLockedIn += OnCountLockedIn;
            _timer.Expired += OnTimerExpired;
            _lives.GameOver += OnGameOver;
        }

        private void OnDisable()
        {
            if (_ticking)
            {
                ProcessingUpdate.Instance?.Remove(this);
                _ticking = false;
            }

            // Awake can fail before the services resolve; without this guard the real
            // error is buried under null references from teardown.
            if (_hands == null)
            {
                return;
            }

            _hands.CountLockedIn -= OnCountLockedIn;
            _timer.Expired -= OnTimerExpired;
            _lives.GameOver -= OnGameOver;
        }

        private void OnDestroy()
        {
            ServiceLocator.Current.Unregister<GameManager>();
        }

        private void Start()
        {
            // This component runs at -50, so OnEnable happens before ProcessingUpdate's
            // Awake has set Instance. Retrying here — after every Awake — is what makes
            // the tick registration actually take.
            RegisterTick();

            StartCoroutine(Initialize());
        }

        private void RegisterTick()
        {
            if (_ticking || ProcessingUpdate.Instance == null)
            {
                return;
            }

            ProcessingUpdate.Instance.Add(this);
            _ticking = true;
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;

            // Hands keep ticking during feedback so the live readout stays responsive.
            _hands.Tick(deltaTime);
            _timer.Tick(deltaTime);
        }

        // --- Startup ----------------------------------------------------------

        private IEnumerator Initialize()
        {
            StatusChanged?.Invoke("Waiting for camera permission...");
            yield return new WaitUntil(() => _permission == null || _permission.IsResolved);

            if (_permission != null && !_permission.IsGranted)
            {
                StatusChanged?.Invoke("Camera access denied. Enable it in Settings and restart.");
                yield break;
            }

            StatusChanged?.Invoke("Starting camera...");
            yield return WaitForCamera();

            if (!CameraReady)
            {
                StatusChanged?.Invoke("Camera unavailable. Check permissions and restart.");
                yield break;
            }

            CameraFeedReady?.Invoke(_feed.Feed);
            StartupCompleted?.Invoke();
        }

        /// <summary>
        /// Waits for a real frame rather than just a prepared source: the plugin reports
        /// prepared slightly before the first image lands, which would show a black panel.
        /// </summary>
        private IEnumerator WaitForCamera()
        {
            if (_feed == null)
            {
                CameraReady = false;
                yield break;
            }

            float waited = 0f;
            while (waited < _cameraTimeout)
            {
                if (_feed.HasFrame)
                {
                    CameraReady = true;
                    yield break;
                }

                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            CameraReady = false;
        }

        // --- Run --------------------------------------------------------------

        /// <summary>Leaves the splash for the start screen once the camera is live.</summary>
        public void ShowStart()
        {
            GameStateProperty.Value = GameState.Start;
        }

        public void StartRun()
        {
            _score.Reset();
            _lives.Reset();
            _levels.Reset();
            NextProblem();
        }

        /// <summary>
        /// Ends the run early and returns to the start screen. Used when the app loses
        /// focus mid-problem: the clock would otherwise keep burning while backgrounded.
        /// </summary>
        public void AbortRun()
        {
            if (State != GameState.Playing && State != GameState.Feedback)
            {
                return;
            }

            StopCoroutine(nameof(AdvanceAfterFeedback));
            _timer.Stop();
            GameStateProperty.Value = GameState.Start;
        }

        private void NextProblem()
        {
            CurrentProblem = _problems.Next(_levels.CurrentLevel);
            _hands.ResetLock();
            _timer.Begin();
            GameStateProperty.Value = GameState.Playing;
            ProblemChanged?.Invoke(CurrentProblem);
        }

        private void OnCountLockedIn(int count)
        {
            if (State != GameState.Playing)
            {
                return;
            }

            if (!_problems.IsCorrect(count))
            {
                // Re-arm and let them keep trying against the same clock.
                _hands.ResetLock();
                AnswerWrong?.Invoke(count);
                return;
            }

            _timer.Stop();
            _score.AwardCorrect(_timer.SecondsRemaining);
            _levels.RegisterCorrect();
            AnswerCorrect?.Invoke();
            StartCoroutine(AdvanceAfterFeedback());
        }

        private void OnTimerExpired()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            TimedOut?.Invoke();

            // May raise GameOver, which flips the state and stops the advance below.
            _lives.RegisterMiss();

            if (State != GameState.GameOver)
            {
                StartCoroutine(AdvanceAfterFeedback());
            }
        }

        private IEnumerator AdvanceAfterFeedback()
        {
            GameStateProperty.Value = GameState.Feedback;
            yield return new WaitForSeconds(_feedbackSeconds);

            if (State == GameState.Feedback)
            {
                NextProblem();
            }
        }

        private void OnGameOver()
        {
            _timer.Stop();
            GameStateProperty.Value = GameState.GameOver;
        }

        // --- App lifecycle ----------------------------------------------------

        /// <summary>
        /// Backgrounding the app would otherwise leave the countdown running against a
        /// player who cannot see it, so an in-progress run is abandoned instead.
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                AbortRun();
            }
        }
    }
}
