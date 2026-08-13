using CommanTickManager;
using ServiceLocatorFramework;
using UnityEngine;
using UnityEngine.UIElements;

namespace MathHands
{
    /// <summary>
    /// Owns the single UIDocument, clones each screen's VisualTreeAsset into it, and
    /// drives transitions. The screens know nothing about each other — they raise intent
    /// events and this decides what happens next.
    ///
    /// Screens are plain C# and cannot bind a Property (which requires a UnityEngine.Object
    /// owner), so this binds on their behalf and forwards the values.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class UIManager : MonoBehaviour, ITick
    {
        [Header("Screen layouts")]
        [SerializeField] private VisualTreeAsset _gameplayAsset;
        [SerializeField] private VisualTreeAsset _startAsset;
        [SerializeField] private VisualTreeAsset _gameOverAsset;
        [SerializeField] private VisualTreeAsset _leaderboardAsset;
        [SerializeField] private VisualTreeAsset _splashAsset;

        private readonly GameplayScreen _gameplay = new GameplayScreen();
        private readonly StartScreen _start = new StartScreen();
        private readonly GameOverScreen _gameOver = new GameOverScreen();
        private readonly LeaderboardPopup _leaderboard = new LeaderboardPopup();
        private readonly SplashScreen _splash = new SplashScreen();

        private GameManager _gameManager;
        private ScoreManager _score;
        private LivesManager _lives;
        private LevelManager _levels;

        private void Awake()
        {
            // Resolved rather than serialized: GameManager registers itself at -50,
            // ahead of this component's Awake.
            ServiceLocator locator = ServiceLocator.Current;
            _gameManager = locator.Get<GameManager>();
            _score = locator.Get<ScoreManager>();
            _lives = locator.Get<LivesManager>();
            _levels = locator.Get<LevelManager>();

            VisualElement root = GetComponent<UIDocument>().rootVisualElement;

            // Anything assigned to the UIDocument's Source Asset renders as an extra tree
            // this manager never hides. The screens below are the only content.
            root.Clear();

            _gameplay.Initialize(_gameplayAsset, root);
            _start.Initialize(_startAsset, root);
            _gameOver.Initialize(_gameOverAsset, root);
            _leaderboard.Initialize(_leaderboardAsset, root);
            _splash.Initialize(_splashAsset, root);
        }

        private bool _ticking;

        private void OnEnable()
        {
            RegisterTick();

            _gameManager.StatusChanged += _splash.SetStatus;
            _gameManager.StartupCompleted += _splash.Complete;
            _gameManager.CameraFeedReady += _gameplay.SetCameraFeed;
            _gameManager.ProblemChanged += OnProblemChanged;
            _gameManager.AnswerCorrect += OnAnswerCorrect;
            _gameManager.AnswerWrong += OnAnswerWrong;
            _gameManager.TimedOut += OnTimedOut;

            // Bind fires with the current value, so no manual priming is needed.
            _gameManager.GameStateProperty.Bind(this, OnStateChanged);
            _score.ScoreProperty.Bind(this, _gameplay.SetScore);
            _lives.LivesProperty.Bind(this, _gameplay.SetLives);
            _levels.LevelProperty.Bind(this, _gameplay.SetLevel);

            _splash.Finished += _gameManager.ShowStart;
            _start.PlayRequested += _gameManager.StartRun;
            _start.LeaderboardRequested += OpenLeaderboard;
            _gameOver.RetryRequested += _gameManager.StartRun;
            _gameOver.LeaderboardRequested += OpenLeaderboard;
            _leaderboard.Closed += CloseLeaderboard;
        }

        private void OnDisable()
        {
            if (_ticking)
            {
                ProcessingUpdate.Instance?.Remove(this);
                _ticking = false;
            }

            _gameManager.StatusChanged -= _splash.SetStatus;
            _gameManager.StartupCompleted -= _splash.Complete;
            _gameManager.CameraFeedReady -= _gameplay.SetCameraFeed;
            _gameManager.ProblemChanged -= OnProblemChanged;
            _gameManager.AnswerCorrect -= OnAnswerCorrect;
            _gameManager.AnswerWrong -= OnAnswerWrong;
            _gameManager.TimedOut -= OnTimedOut;

            _gameManager.GameStateProperty.Unbind(OnStateChanged);
            _score.ScoreProperty.Unbind(_gameplay.SetScore);
            _lives.LivesProperty.Unbind(_gameplay.SetLives);
            _levels.LevelProperty.Unbind(_gameplay.SetLevel);

            _splash.Finished -= _gameManager.ShowStart;
            _start.PlayRequested -= _gameManager.StartRun;
            _start.LeaderboardRequested -= OpenLeaderboard;
            _gameOver.RetryRequested -= _gameManager.StartRun;
            _gameOver.LeaderboardRequested -= OpenLeaderboard;
            _leaderboard.Closed -= CloseLeaderboard;
        }

        private void Start()
        {
            // Retried here because ProcessingUpdate's Awake may not have run when
            // OnEnable fired, leaving Instance null.
            RegisterTick();

            // GameManager decides when the splash is done — it owns camera readiness.
            OnStateChanged(_gameManager.State);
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
            _gameplay.Tick();
        }

        private void OnStateChanged(GameState state)
        {
            _splash.SetVisible(state == GameState.Splash);
            _start.SetVisible(state == GameState.Start);
            _gameOver.SetVisible(state == GameState.GameOver);

            // Gameplay stays up through Feedback so the banner has something to sit over.
            _gameplay.SetVisible(state == GameState.Playing || state == GameState.Feedback);

            if (state != GameState.GameOver)
            {
                CloseLeaderboard();
            }
        }

        private void OnProblemChanged(Problem problem) => _gameplay.SetProblem(problem);

        private void OnAnswerCorrect() => _gameplay.ShowBanner("Correct", correct: true);

        private void OnAnswerWrong(int submitted) => _gameplay.ShowBanner("Not quite", correct: false);

        private void OnTimedOut() => _gameplay.ShowBanner("Time up", correct: false);

        private void OpenLeaderboard() => _leaderboard.Open();

        private void CloseLeaderboard() => _leaderboard.SetVisible(false);
    }
}
