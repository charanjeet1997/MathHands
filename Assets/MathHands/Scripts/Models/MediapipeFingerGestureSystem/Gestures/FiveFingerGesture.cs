namespace MediapipeFingerGestureSystem.Gestures
{
    public class FiveFingerGesture : AbstractGesture
    {
        public override string GestureName => "5 FINGERS (OPEN PALM)";

        public override bool IsDetected(HandGestureData data)
        {
            return data.ExtendedCount == 5 || data.AverageCurl >= 0.65f;
        }
    }
}
