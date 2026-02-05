#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

// Conditionally import AudioToolbox for legacy vibration fallback
#if __has_include(<AudioToolbox/AudioServices.h>)
#import <AudioToolbox/AudioServices.h>
#define HAS_AUDIO_SERVICES 1
#else
#define HAS_AUDIO_SERVICES 0
#endif

extern "C" {

// Prepare generators to avoid latency on first use
void IOSHaptics_Prepare() {
    if (@available(iOS 10.0, *)) {
        static UIImpactFeedbackGenerator *lightGen;
        static UIImpactFeedbackGenerator *mediumGen;
        static UIImpactFeedbackGenerator *heavyGen;
        static UISelectionFeedbackGenerator *selectionGen;
        static UINotificationFeedbackGenerator *notifGen;
        lightGen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        mediumGen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        heavyGen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
        selectionGen = [[UISelectionFeedbackGenerator alloc] init];
        notifGen = [[UINotificationFeedbackGenerator alloc] init];
        [lightGen prepare];
        [mediumGen prepare];
        [heavyGen prepare];
        [selectionGen prepare];
        [notifGen prepare];
    }
}

void IOSHaptics_Impact(int style) {
    if (@available(iOS 10.0, *)) {
        UIImpactFeedbackStyle s = UIImpactFeedbackStyleLight;
        switch (style) {
            case 1: s = UIImpactFeedbackStyleLight; break;
            case 2: s = UIImpactFeedbackStyleMedium; break;
            case 3: s = UIImpactFeedbackStyleHeavy; break;
#if __IPHONE_OS_VERSION_MAX_ALLOWED >= 130000
            case 4: if (@available(iOS 13.0, *)) s = UIImpactFeedbackStyleSoft; break;
            case 5: if (@available(iOS 13.0, *)) s = UIImpactFeedbackStyleRigid; break;
#endif
        }
        UIImpactFeedbackGenerator *gen = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [gen impactOccurred];
    } else {
        // Fallback for pre-iOS 10 devices, guarded to avoid compile errors on newer SDKs
#if HAS_AUDIO_SERVICES
        AudioServicesPlaySystemSound(kSystemSoundID_Vibrate);
#endif
    }
}

void IOSHaptics_Selection() {
    if (@available(iOS 10.0, *)) {
        UISelectionFeedbackGenerator *gen = [[UISelectionFeedbackGenerator alloc] init];
        [gen selectionChanged];
    } else {
#if HAS_AUDIO_SERVICES
        AudioServicesPlaySystemSound(kSystemSoundID_Vibrate);
#endif
    }
}

void IOSHaptics_Notification(int type) {
    if (@available(iOS 10.0, *)) {
        UINotificationFeedbackType t = UINotificationFeedbackTypeSuccess;
        switch (type) {
            case 0: t = UINotificationFeedbackTypeSuccess; break;
            case 1: t = UINotificationFeedbackTypeWarning; break;
            case 2: t = UINotificationFeedbackTypeError; break;
        }
        UINotificationFeedbackGenerator *gen = [[UINotificationFeedbackGenerator alloc] init];
        [gen notificationOccurred:t];
    } else {
#if HAS_AUDIO_SERVICES
        AudioServicesPlaySystemSound(kSystemSoundID_Vibrate);
#endif
    }
}

}
