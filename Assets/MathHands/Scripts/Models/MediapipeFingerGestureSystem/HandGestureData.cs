using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using UnityEngine;

namespace MediapipeFingerGestureSystem
{
    public struct HandGestureData
    {
        public string HandLabel; // "Left" or "Right"
        public List<Landmark> WorldLandmarks;
        public float AverageCurl;
        public float Scale;
        
        // Finger extension flags
        public bool IsThumbExtended;
        public bool IsIndexExtended;
        public bool IsMiddleExtended;
        public bool IsRingExtended;
        public bool IsPinkyExtended;
        public int ExtendedCount;
    }
}
