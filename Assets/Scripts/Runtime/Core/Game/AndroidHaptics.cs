using UnityEngine;

namespace SkyDuet.Core.Game
{
    public static class AndroidHaptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject GetVibrator()
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                {
                    string vibService = "vibrator";
                    int sdk = new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT");
                    if (sdk >= 23) vibService = "vibrator"; // same, reserved for future service names
                    return context.Call<AndroidJavaObject>("getSystemService", vibService);
                }
            }
            catch { return null; }
        }
#endif

        public static void Vibrate(int milliseconds, int amplitude = 255)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var vibrator = GetVibrator();
            if (vibrator == null) { Handheld.Vibrate(); return; }
            try
            {
                int sdk = new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT");
                if (sdk >= 26)
                {
                    using (var vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    {
                        int clampedAmp = Mathf.Clamp(amplitude, 1, 255);
                        using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, clampedAmp))
                        {
                            vibrator.Call("vibrate", effect);
                        }
                    }
                }
                else
                {
                    vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch { Handheld.Vibrate(); }
#else
            Handheld.Vibrate();
#endif
        }
    }
}
