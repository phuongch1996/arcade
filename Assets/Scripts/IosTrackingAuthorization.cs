using System;
using System.Runtime.InteropServices;

namespace PocketArcade
{
    internal static class IosTrackingAuthorization
    {
#if UNITY_IOS && !UNITY_EDITOR
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void Completion(int status);

        [DllImport("__Internal")]
        private static extern void PlayPouchRequestTrackingAuthorization(Completion completion);

        private static Completion callback;

        internal static void Request(Action<int> completed)
        {
            callback = status => completed?.Invoke(status);
            PlayPouchRequestTrackingAuthorization(callback);
        }
#else
        internal static void Request(Action<int> completed) => completed?.Invoke(3);
#endif
    }
}
