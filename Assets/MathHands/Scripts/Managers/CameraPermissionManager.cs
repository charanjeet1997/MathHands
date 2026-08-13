using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace MathHands
{
    /// <summary>
    /// Asks for camera access up front, before hand tracking needs it.
    /// Sole responsibility is obtaining the permission and reporting the result.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CameraPermissionManager : MonoBehaviour
    {
        public bool IsGranted { get; private set; }
        public bool IsResolved { get; private set; }

        /// <summary>Raised once the request finishes, with the granted result.</summary>
        public event Action<bool> OnPermissionResolved;

#if UNITY_ANDROID && !UNITY_EDITOR
        private bool _androidAnswered;
        private bool _androidGranted;
#endif

        private void Start()
        {
            StartCoroutine(RequestCameraPermission());
        }

        private IEnumerator RequestCameraPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android gates the camera behind its own runtime permission, separate
            // from Unity's webcam authorization below.
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                // Callbacks, not focus polling: the dialog has no reliable focus
                // signal, and guessing at it reports "denied" before the user taps.
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => { _androidGranted = true; _androidAnswered = true; };
                callbacks.PermissionDenied += _ => { _androidGranted = false; _androidAnswered = true; };
                callbacks.PermissionDeniedAndDontAskAgain += _ => { _androidGranted = false; _androidAnswered = true; };

                Permission.RequestUserPermission(Permission.Camera, callbacks);

                while (!_androidAnswered)
                {
                    yield return null;
                }

                if (!_androidGranted)
                {
                    Resolve(false);
                    yield break;
                }
            }
#endif

            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);

            Resolve(Application.HasUserAuthorization(UserAuthorization.WebCam));
        }

        private void Resolve(bool granted)
        {
            IsGranted = granted;
            IsResolved = true;

            if (!granted)
            {
                Debug.LogWarning("[CameraPermission] Camera access denied. " +
                                 "Hand gesture control will not work.");
            }

            OnPermissionResolved?.Invoke(granted);
        }
    }
}
