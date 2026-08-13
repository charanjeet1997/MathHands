namespace MediapipeFingerGestureSystem.Gestures
{
    public class FistGesture : AbstractGesture
    {
        public override string GestureName => "FIST (GRIP)";

        public override bool IsDetected(HandGestureData data)
        {
            return data.ExtendedCount == 0;
        }
    }
}
