#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace SkyDuet.Core.Game
{
    public static class IOSHaptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void IOSHaptics_Prepare();
        [DllImport("__Internal")] private static extern void IOSHaptics_Impact(int style);
        [DllImport("__Internal")] private static extern void IOSHaptics_Selection();
        [DllImport("__Internal")] private static extern void IOSHaptics_Notification(int type);
#endif
        public static void Prepare()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { IOSHaptics_Prepare(); } catch { }
#endif
        }
        public static void ImpactLight() { Impact(1); }
        public static void ImpactMedium() { Impact(2); }
        public static void ImpactHeavy() { Impact(3); }
        public static void ImpactSoft() { Impact(4); }
        public static void ImpactRigid() { Impact(5); }
        public static void Impact(int style)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { IOSHaptics_Impact(style); } catch { }
#else
            Handheld.Vibrate();
#endif
        }
        public static void Selection()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { IOSHaptics_Selection(); } catch { }
#else
            Handheld.Vibrate();
#endif
        }
        public static void NotificationSuccess() { Notification(0); }
        public static void NotificationWarning() { Notification(1); }
        public static void NotificationError() { Notification(2); }
        public static void Notification(int type)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { IOSHaptics_Notification(type); } catch { }
#else
            Handheld.Vibrate();
#endif
        }
    }
}
