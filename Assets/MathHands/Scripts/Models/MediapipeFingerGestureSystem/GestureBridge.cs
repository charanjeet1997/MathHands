using System.Collections.Generic;
using UnityEngine;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Tasks.Components.Containers;
using MediapipeFingerGestureSystem;
using ServiceLocatorFramework;
using Mediapipe.Unity.Sample.HandLandmarkDetection;

public class GestureBridge : MonoBehaviour
{
    [SerializeField] private HandLandmarkerRunner handLandmarkerRunner;
    [SerializeField] private bool logFingerStates = false;

    [Tooltip("Answers 6-10 need both hands. The plugin's config defaults to 1.")]
    [SerializeField] private int numHands = 2;

    [Tooltip("How far the thumb must reach past the palm's width to count as extended. " +
             "Raise it if a tucked thumb is counted, lower it if an out thumb is missed.")]
    [Range(0.8f, 2f)]
    [SerializeField] private float thumbExtendedRatio = 1.15f;

    [Header("Detection thresholds")]
    [Tooltip("Lower values find a partly closed second hand more readily. " +
             "The plugin defaults all three to 0.5.")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float minHandDetectionConfidence = 0.3f;

    [Range(0.1f, 0.9f)]
    [SerializeField] private float minHandPresenceConfidence = 0.3f;

    [Range(0.1f, 0.9f)]
    [SerializeField] private float minTrackingConfidence = 0.3f;

    // MediaPipe hand landmark indices
    private const int WRIST      = 0;
    private const int THUMB_MCP  = 2;
    private const int THUMB_IP   = 3;
    private const int THUMB_TIP  = 4;
    private const int INDEX_MCP  = 5;
    private const int INDEX_PIP  = 6;
    private const int INDEX_TIP  = 8;
    private const int MIDDLE_PIP = 10;
    private const int MIDDLE_TIP = 12;
    private const int RING_PIP   = 14;
    private const int RING_TIP   = 16;
    private const int PINKY_MCP  = 17;
    private const int PINKY_PIP  = 18;
    private const int PINKY_TIP  = 20;

    private readonly Queue<HandGestureData> _pendingGestures = new Queue<HandGestureData>();
    private readonly object _lock = new object();

    // Resolved on the main thread, read from the MediaPipe result thread.
    private MathHands.MediaPipeHandLandmarkProvider _countProvider;

    private void Awake()
    {
        // The runner reads its config in Run(), started from its own Start(), so this
        // has to happen in Awake to take effect. NumHands is a plain property with no
        // inspector of its own once the sample's config window is gone.
        if (handLandmarkerRunner != null)
        {
            handLandmarkerRunner.config.NumHands = Mathf.Clamp(numHands, 1, 2);

            // A hand showing one or two fingers is a weaker detection than an open palm,
            // which is why 10 (both hands open) works while 6-9 can drop a hand.
            handLandmarkerRunner.config.MinHandDetectionConfidence = minHandDetectionConfidence;
            handLandmarkerRunner.config.MinHandPresenceConfidence = minHandPresenceConfidence;
            handLandmarkerRunner.config.MinTrackingConfidence = minTrackingConfidence;
        }
    }

    private void OnEnable()
    {
        if (handLandmarkerRunner != null)
            handLandmarkerRunner.OnResult += OnHandLandmarkerResult;
        else
            Debug.LogError("[GestureBridge] handLandmarkerRunner is NOT assigned in Inspector!");
    }

    private void OnDisable()
    {
        if (handLandmarkerRunner != null)
            handLandmarkerRunner.OnResult -= OnHandLandmarkerResult;
    }

    private void Update()
    {
        if (_countProvider == null)
        {
            ServiceLocator.Current.IsExist<MathHands.MediaPipeHandLandmarkProvider>(out _countProvider);
        }

        if (!ServiceLocator.Current.IsExist<IGestureManager>(out var gm)) return;

        lock (_lock)
        {
            while (_pendingGestures.Count > 0)
                gm.EvaluateGesture(_pendingGestures.Dequeue());
        }
    }

    // Called from a background thread in LIVE_STREAM mode
    private void OnHandLandmarkerResult(HandLandmarkerResult result)
    {
        if (result.handWorldLandmarks == null || result.handWorldLandmarks.Count == 0)
        {
            // Publish the empty frame rather than going quiet, so the game can tell
            // "no hands in view" from "hands showing zero fingers".
            _countProvider?.Submit(0, 0);
            return;
        }

        var gestures = new List<HandGestureData>();
        for (int i = 0; i < result.handWorldLandmarks.Count; i++)
        {
            var lm = result.handWorldLandmarks[i].landmarks;
            if (lm == null || lm.Count < 21) continue;

            string handLabel = (result.handedness != null && i < result.handedness.Count)
                ? result.handedness[i].categories[0].categoryName
                : "Right";

            gestures.Add(BuildGestureData(lm, handLabel));
        }

        lock (_lock)
        {
            foreach (var g in gestures)
                _pendingGestures.Enqueue(g);
        }

        // Aggregate this frame's hands into a single 0-10 answer. Handedness is ignored:
        // the two hands are summed regardless of which is left or right.
        int totalFingers = 0;
        foreach (var g in gestures)
            totalFingers += g.ExtendedCount;

        _countProvider?.Submit(totalFingers, gestures.Count);
    }

    private HandGestureData BuildGestureData(IList<Landmark> lm, string handLabel)
    {
        var wrist = lm[WRIST];

        // A finger is extended when its tip is farther from the wrist than its
        // middle joint. This holds at any hand rotation, unlike a raw Y compare.
        bool isIndex  = Dist(lm[INDEX_TIP],  wrist) > Dist(lm[INDEX_PIP],  wrist);
        bool isMiddle = Dist(lm[MIDDLE_TIP], wrist) > Dist(lm[MIDDLE_PIP], wrist);
        bool isRing   = Dist(lm[RING_TIP],   wrist) > Dist(lm[RING_PIP],   wrist);
        bool isPinky  = Dist(lm[PINKY_TIP],  wrist) > Dist(lm[PINKY_PIP],  wrist);

        // The thumb folds sideways across the palm rather than toward the wrist, so it is
        // measured against the pinky knuckle. Comparing only against the thumb's own
        // joints counts a tucked thumb as extended, because the tip still sits farther
        // out than they do — so the reach is scored against the palm's own width, which
        // also keeps it independent of hand size and distance from the camera.
        var pinkyMcp = lm[PINKY_MCP];
        float palmWidth = Dist(lm[INDEX_MCP], pinkyMcp);
        bool isThumb = palmWidth > 0f
                    && Dist(lm[THUMB_TIP], pinkyMcp) > palmWidth * thumbExtendedRatio;

        int count = (isThumb ? 1 : 0) + (isIndex ? 1 : 0) + (isMiddle ? 1 : 0)
                  + (isRing ? 1 : 0)  + (isPinky ? 1 : 0);

        if (logFingerStates)
        {
            Debug.Log($"[GestureBridge] T:{isThumb} I:{isIndex} M:{isMiddle} " +
                      $"R:{isRing} P:{isPinky} => {count}");
        }

        return new HandGestureData
        {
            HandLabel        = handLabel,
            WorldLandmarks   = new List<Landmark>(lm),
            IsThumbExtended  = isThumb,
            IsIndexExtended  = isIndex,
            IsMiddleExtended = isMiddle,
            IsRingExtended   = isRing,
            IsPinkyExtended  = isPinky,
            ExtendedCount    = count
        };
    }

    private static float Dist(Landmark a, Landmark b)
    {
        float dx = a.x - b.x;
        float dy = a.y - b.y;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
