#import <TargetConditionals.h>

#if TARGET_OS_IOS
#import <AppTrackingTransparency/AppTrackingTransparency.h>

typedef void (*PlayPouchATTCompletion)(int status);

extern "C" void PlayPouchRequestTrackingAuthorization(PlayPouchATTCompletion completion) {
    if (@available(iOS 14.0, *)) {
        ATAuthorizationStatus status = ATTrackingManager.trackingAuthorizationStatus;
        if (status == ATAuthorizationStatusNotDetermined) {
            [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATAuthorizationStatus result) {
                if (completion != nullptr) completion((int)result);
            }];
        } else if (completion != nullptr) {
            completion((int)status);
        }
    } else if (completion != nullptr) {
        completion(3);
    }
}
#endif
