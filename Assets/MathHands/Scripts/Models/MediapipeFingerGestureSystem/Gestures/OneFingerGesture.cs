namespace MediapipeFingerGestureSystem.Gestures
{
    public class OneFingerGesture : AbstractGesture
    {
        public override string GestureName => "1 FINGER";

        public override bool IsDetected(HandGestureData data)
        {
            // Excluding explicit Middle Finger gesture
            if (data.IsMiddleExtended && !data.IsIndexExtended && !data.IsRingExtended && !data.IsPinkyExtended)
                return false;

            return data.ExtendedCount == 1;
        }
    }
}
