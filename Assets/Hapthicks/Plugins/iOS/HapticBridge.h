#import <Foundation/Foundation.h>

#ifdef __cplusplus
extern "C" {
#endif

/*────────────────────  simple feedback  ───────────────────*/
void _IOSNotificationFeedbackError   (void);
void _IOSNotificationFeedbackSuccess (void);
void _IOSNotificationFeedbackWarning (void);

void _IOSImpactFeedbackLight  (void);
void _IOSImpactFeedbackMedium (void);
void _IOSImpactFeedbackHeavy  (void);
void _IOSImpactFeedbackSoft   (void);   // iOS‑13+, falls back to Light
void _IOSImpactFeedbackRigid  (void);   // iOS‑13+, falls back to Heavy

void _IOSSelectionFeedback    (void);

/*────────────────────  custom dual‑pattern  ───────────────*/
/*  Returns an NSString* (retained) that uniquely identifies the players.     */
CFTypeRef PlayAHAPDual_NS(NSString *continuousJson,
                          NSString *transientJson);

/*  Stop all players associated with that identifier.                         */
void StopHaptic_NS(NSString *reference);

/*  Restart the Core Haptics engine after app resume                          */
void RestartHapticEngine(void);

/* string helpers for Unity */
NSString *NSStringCreate(const char *str);
void      CFRelease      (CFTypeRef ref);

#ifdef __cplusplus
}
#endif
