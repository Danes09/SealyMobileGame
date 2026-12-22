#import "HapticBridge.h"
#import <CoreHaptics/CoreHaptics.h>
#import <UIKit/UIKit.h>

/* ============================================================================
 *  SECTION 1 – Core Haptics dual‑pattern player
 * ========================================================================== */
static CHHapticEngine *engine = nil;
static BOOL engineInitialized = NO;
static BOOL isRefreshing = NO;
static dispatch_queue_t engineQueue = nil;
/*  Map: reference‑string ➜ array of active players                            */
static NSMutableDictionary<NSString *, NSMutableArray<id<CHHapticAdvancedPatternPlayer>> *> *playerMap;

static void initEngine(void)
{
    if (engineInitialized) return;
    
    // Initialize the serial queue for engine operations (only once)
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        engineQueue = dispatch_queue_create("com.hapthicks.engine", DISPATCH_QUEUE_SERIAL);
    });
    
    // Use a block to ensure thread-safe initialization
    void (^initBlock)(void) = ^{
        if (engineInitialized) return;
        
        NSError *err = nil;
        engine = [[CHHapticEngine alloc] initAndReturnError:&err];
        if (err) {
            NSLog(@"❌ Haptic engine init error: %@", err);
            return;
        }
        
        // Start engine once
        [engine startAndReturnError:&err];
        if (err) {
            NSLog(@"❌ Haptic engine start error: %@", err);
            engine = nil;
            return;
        }
        
        // Setup reset handler for background/foreground transitions
        __weak CHHapticEngine *weakEngine = engine;
        engine.resetHandler = ^{
            NSLog(@"⚠️ Haptic engine reset - clearing invalidated players");
            
            // Clear all players - they're invalidated after reset
            if (playerMap) {
                [playerMap removeAllObjects];
            }
            
            // Restart the engine
            NSError *restartErr = nil;
            [weakEngine startAndReturnError:&restartErr];
            if (restartErr) {
                NSLog(@"❌ Haptic engine restart error: %@", restartErr);
            } else {
                NSLog(@"✅ Haptic engine restarted successfully");
            }
        };
        
        // Setup stopped handler
        engine.stoppedHandler = ^(CHHapticEngineStoppedReason reason) {
            NSLog(@"⚠️ Haptic engine stopped: reason %ld", (long)reason);
            // Clear players when engine stops
            if (playerMap) {
                [playerMap removeAllObjects];
            }
        };
        
        engineInitialized = YES;
        NSLog(@"✅ Haptic engine initialized successfully");
    };
    
    // If already on main thread, execute directly. Otherwise dispatch async.
    if ([NSThread isMainThread]) {
        initBlock();
    } else {
        dispatch_async(dispatch_get_main_queue(), initBlock);
        // Wait for initialization to complete
        while (!engineInitialized) {
            usleep(1000); // Sleep 1ms
        }
    }
}

/*  Deserialize AHAP JSON → CHHapticPattern                                    */
static CHHapticPattern *patternFromJSON(NSString *json, NSError **err)
{
    NSData *data = [json dataUsingEncoding:NSUTF8StringEncoding];
    NSDictionary *dict = [NSJSONSerialization JSONObjectWithData:data
                                                         options:0
                                                           error:err];
    return *err ? nil : [[CHHapticPattern alloc] initWithDictionary:dict error:err];
}

extern "C"
CFTypeRef PlayAHAPDual_NS(NSString *continuousJson, NSString *transientJson)
{
    if (!@available(iOS 13.0, *)) { NSLog(@"⚠️ Haptics not supported"); return nil; }

    // Initialize engine once (thread-safe)
    initEngine();
    if (!engine || !engineInitialized) {
        NSLog(@"❌ Engine not available");
        return nil;
    }

    if ((!continuousJson || continuousJson.length == 0) &&
        (!transientJson || transientJson.length == 0)) {
        NSLog(@"⚠️ Both haptic patterns are empty – skipping playback.");
        return nil;
    }

    NSError *error = nil;
    CHHapticPattern *pC = continuousJson.length
                        ? patternFromJSON(continuousJson, &error) : nil;
    if (error) { NSLog(@"❌ Cont pattern err: %@", error); return nil; }

    CHHapticPattern *pT = transientJson.length
                        ? patternFromJSON(transientJson, &error) : nil;
    if (error) { NSLog(@"❌ Tran pattern err: %@", error); return nil; }

    // Create and start players (these operations are safe to call from any thread)
    id<CHHapticAdvancedPatternPlayer> pc =
        pC ? [engine createAdvancedPlayerWithPattern:pC error:&error] : nil;
    if (error) { NSLog(@"❌ PlayerC err: %@", error); return nil; }

    id<CHHapticAdvancedPatternPlayer> pt =
        pT ? [engine createAdvancedPlayerWithPattern:pT error:&error] : nil;
    if (error) { NSLog(@"❌ PlayerT err: %@", error); return nil; }

    [pc startAtTime:0 error:&error];
    if (error) { NSLog(@"❌ StartC err: %@", error); return nil; }

    [pt startAtTime:0 error:&error];
    if (error) { NSLog(@"❌ StartT err: %@", error); return nil; }

    /*────────────────  bookkeeping  ───────────────*/
    if (!playerMap) playerMap = [NSMutableDictionary new];

    NSString *uuid = [[NSUUID UUID] UUIDString];
    NSMutableArray *arr = [NSMutableArray array];
    if (pc) [arr addObject:pc];
    if (pt) [arr addObject:pt];
    playerMap[uuid] = arr;

    /*  Return a retained CFStringRef so C# can convert & release.             */
    return (__bridge_retained CFTypeRef)uuid;
}

extern "C"
void StopHaptic_NS(NSString *reference)
{
    if (!reference || reference.length == 0) return;
    if (!playerMap) return;

    NSArray *players = playerMap[reference];
    if (!players) return;

    for (id<CHHapticAdvancedPatternPlayer> p in players)
    {
        NSError *err = nil;
        [p stopAtTime:0 error:&err];
        if (err) NSLog(@"❌ Stop err: %@", err);
    }
    [playerMap removeObjectForKey:reference];
}

// Safe engine refresh for app lifecycle events
extern "C"
void RefreshHapticEngine(void)
{
    if (!@available(iOS 13.0, *)) return;
    if (!engine) return;
    if (isRefreshing) return; // Prevent redundant refresh operations
    
    isRefreshing = YES;
    
    dispatch_async(dispatch_get_main_queue(), ^{
        NSLog(@"🔄 Refreshing haptic engine");
        
        // Clear invalidated players
        if (playerMap) {
            [playerMap removeAllObjects];
        }
        
        // Ensure engine is running
        NSError *err = nil;
        [engine startAndReturnError:&err];
        if (err) {
            NSLog(@"❌ Engine refresh error: %@", err);
        } else {
            NSLog(@"✅ Engine refreshed successfully");
        }
        
        isRefreshing = NO;
    });
}

/* ============================================================================
 *  SECTION 2 – UIKit feedback generators
 * ========================================================================== */
static void runOnMain(void (^block)(void))
{
    if ([NSThread isMainThread]) { block(); }
    else dispatch_async(dispatch_get_main_queue(), block);
}

#define DEFINE_NOTE_FN(name, type)                       \
void name(void)                                          \
{                                                        \
    runOnMain(^{                                         \
        static UINotificationFeedbackGenerator *gen;     \
        if (!gen) gen = [UINotificationFeedbackGenerator new]; \
        [gen prepare];                                   \
        [gen notificationOccurred:type];                 \
    });                                                  \
}

DEFINE_NOTE_FN(_IOSNotificationFeedbackError,   UINotificationFeedbackTypeError)
DEFINE_NOTE_FN(_IOSNotificationFeedbackSuccess, UINotificationFeedbackTypeSuccess)
DEFINE_NOTE_FN(_IOSNotificationFeedbackWarning, UINotificationFeedbackTypeWarning)

#define DEFINE_IMPACT_FN(name, style, fallback)          \
void name(void)                                          \
{                                                        \
    runOnMain(^{                                         \
        UIImpactFeedbackGenerator *gen = nil;            \
        if (@available(iOS 13.0, *)) {                   \
            static UIImpactFeedbackGenerator *g;         \
            if (!g) g = [[UIImpactFeedbackGenerator alloc] initWithStyle:style]; \
            gen = g;                                     \
        } else {                                         \
            static UIImpactFeedbackGenerator *g;         \
            if (!g) g = [[UIImpactFeedbackGenerator alloc] initWithStyle:fallback]; \
            gen = g;                                     \
        }                                                \
        [gen prepare];                                   \
        [gen impactOccurred];                            \
    });                                                  \
}

DEFINE_IMPACT_FN(_IOSImpactFeedbackLight,  UIImpactFeedbackStyleLight,  UIImpactFeedbackStyleLight)
DEFINE_IMPACT_FN(_IOSImpactFeedbackMedium, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleMedium)
DEFINE_IMPACT_FN(_IOSImpactFeedbackHeavy,  UIImpactFeedbackStyleHeavy,  UIImpactFeedbackStyleHeavy)
DEFINE_IMPACT_FN(_IOSImpactFeedbackSoft,   UIImpactFeedbackStyleSoft,   UIImpactFeedbackStyleLight)
DEFINE_IMPACT_FN(_IOSImpactFeedbackRigid,  UIImpactFeedbackStyleRigid,  UIImpactFeedbackStyleHeavy)

void _IOSSelectionFeedback(void)
{
    runOnMain(^{
        static UISelectionFeedbackGenerator *gen;
        if (!gen) gen = [UISelectionFeedbackGenerator new];
        [gen prepare];
        [gen selectionChanged];
    });
}

/* ============================================================================
 *  SECTION 3 – C helpers for Unity – unchanged                               *
 * ========================================================================== */
extern "C" {
CFTypeRef UnityCreateNSString(const char *str)
{
    NSString *temp = [NSString stringWithUTF8String:str ?: ""];
    return (__bridge_retained CFTypeRef)temp;
}
void CFRelease(CFTypeRef ref) { if (ref) CFRelease(ref); }
} // extern "C"
