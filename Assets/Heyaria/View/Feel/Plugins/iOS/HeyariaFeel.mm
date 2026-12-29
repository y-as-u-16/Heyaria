#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>

/// ほかのアプリの音楽が流れていて、曲を重ねないほうがよいか。
extern "C" int HeyariaIsOtherAudioPlaying()
{
    return [AVAudioSession sharedInstance].secondaryAudioShouldBeSilencedHint ? 1 : 0;
}

static UIImpactFeedbackGenerator* HeyariaGeneratorOf(BOOL isCrisp)
{
    static UIImpactFeedbackGenerator* soft = [[UIImpactFeedbackGenerator alloc] initWithStyle: UIImpactFeedbackStyleSoft];
    static UIImpactFeedbackGenerator* rigid = [[UIImpactFeedbackGenerator alloc] initWithStyle: UIImpactFeedbackStyleRigid];
    return isCrisp ? rigid : soft;
}

extern "C" void HeyariaTap(int isCrisp, float strength, float delay)
{
    UIImpactFeedbackGenerator* generator = HeyariaGeneratorOf(isCrisp != 0);
    // 先に起こしておかないと、最初の振動が音より遅れる
    [generator prepare];
    if (delay <= 0)
    {
        [generator impactOccurredWithIntensity: strength];
        return;
    }

    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(delay * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        [generator impactOccurredWithIntensity: strength];
    });
}
