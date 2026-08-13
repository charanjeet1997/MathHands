namespace MathHands
{
    public enum GameState
    {
        /// <summary>Branding shown while services warm up and camera permission is granted.</summary>
        Splash,

        Start,
        Playing,

        /// <summary>Between problems: showing correct/incorrect feedback, clock stopped.</summary>
        Feedback,

        GameOver
    }
}
