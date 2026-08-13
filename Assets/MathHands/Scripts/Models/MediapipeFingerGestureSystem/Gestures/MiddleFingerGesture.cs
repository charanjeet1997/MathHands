namespace MediapipeFingerGestureSystem.Gestures
{
    public class MiddleFingerGesture : AbstractGesture
    {
        public override string GestureName => "Madarchod";

        public override bool IsDetected(HandGestureData data)
        {
            return data.IsMiddleExtended && !data.IsIndexExtended && !data.IsRingExtended && !data.IsPinkyExtended;
        }
    }
}
