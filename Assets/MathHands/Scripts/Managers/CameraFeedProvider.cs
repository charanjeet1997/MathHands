using CommanTickManager;
using Mediapipe.Unity.Sample;
using UnityEngine;

namespace MathHands
{
    /// <summary>
    /// Copies MediaPipe's live camera texture into a RenderTexture each frame.
    /// UI Toolkit cannot bind a raw WebCamTexture, so this is what the HUD shows.
    /// </summary>
    public class CameraFeedProvider : MonoBehaviour, ITick
    {
        [SerializeField] private int _feedWidth = 480;
        [SerializeField] private int _feedHeight = 640;
        [SerializeField] private bool _mirror = true;

        /// <summary>Live target; the HUD binds this once and it keeps updating.</summary>
        public RenderTexture Feed { get; private set; }

        /// <summary>True once a real camera frame has been copied in at least once.</summary>
        public bool HasFrame { get; private set; }

        private void Awake()
        {
            Feed = new RenderTexture(_feedWidth, _feedHeight, 0) { name = "CameraFeed" };
            Feed.Create();
        }

        private bool _ticking;

        private void OnEnable()
        {
            RegisterTick();
        }

        // ProcessingUpdate may not have run its Awake yet when OnEnable fires, so the
        // registration is retried here, after every Awake in the scene.
        private void Start()
        {
            RegisterTick();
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

        private void OnDisable()
        {
            if (_ticking)
            {
                ProcessingUpdate.Instance?.Remove(this);
                _ticking = false;
            }
        }

        private void OnDestroy()
        {
            if (Feed != null)
            {
                Feed.Release();
                Destroy(Feed);
                Feed = null;
            }
        }

        public void Tick()
        {
            var source = ImageSourceProvider.ImageSource;
            if (source == null || !source.isPrepared) return;

            var texture = source.GetCurrentTexture();
            if (texture == null || Feed == null) return;

            if (_mirror)
            {
                // Flip on X so the feed reads like a mirror, which is what players
                // expect when moving their own hand.
                Graphics.Blit(texture, Feed, new Vector2(-1f, 1f), new Vector2(1f, 0f));
            }
            else
            {
                Graphics.Blit(texture, Feed);
            }

            HasFrame = true;
        }
    }
}
