namespace MathHands
{
    /// <summary>
    /// Raw, undebounced finger count for the current frame. Implemented by the MediaPipe
    /// provider on device, and by a keyboard provider for editor work.
    /// </summary>
    public interface IHandLandmarkProvider
    {
        /// <summary>
        /// Returns false when no hand is tracked at all — distinct from a tracked count of
        /// zero, which is the legitimate answer 0 shown with closed fists.
        /// </summary>
        bool TryGetRawCount(out int total, out int handsTracked);
    }
}
