#import <UIKit/UIKit.h>

extern "C" UIViewController* UnityGetGLViewController();

typedef void (*HeyariaShareCallback)(int result);

// C# の ShareResult と同じ順番
enum HeyariaShareResult
{
    HeyariaShareCancelled,
    HeyariaShareShared,
    HeyariaShareSavedToPhotos,
    HeyariaShareFailed,
    HeyariaSharePhotosFailed,
};

static HeyariaShareResult HeyariaResultOf(UIActivityType activity, BOOL completed, NSError* error)
{
    BOOL isPhotos = [activity isEqualToString: UIActivityTypeSaveToCameraRoll];
    if (error != nil)
        return isPhotos ? HeyariaSharePhotosFailed : HeyariaShareFailed;
    if (!completed)
        return HeyariaShareCancelled;
    return isPhotos ? HeyariaShareSavedToPhotos : HeyariaShareShared;
}

extern "C" void HeyariaOpenShareSheet(const char* imagePath, HeyariaShareCallback callback)
{
    UIViewController* parent = UnityGetGLViewController();
    if (parent == nil || parent.presentedViewController != nil)
    {
        callback(HeyariaShareFailed);
        return;
    }

    NSURL* image = [NSURL fileURLWithPath: [NSString stringWithUTF8String: imagePath]];
    UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems: @[image] applicationActivities: nil];
    // 連絡先の写真にする使い方は無く、残すと連絡先を使う許可の説明まで要る
    sheet.excludedActivityTypes = @[UIActivityTypeAssignToContact];
    sheet.completionWithItemsHandler = ^(UIActivityType activity, BOOL completed, NSArray* items, NSError* error) {
        if (error != nil)
            NSLog(@"共有できませんでした: %@", error);
        callback(HeyariaResultOf(activity, completed, error));
    };

    // iPad では吹き出しで開くので、出す場所を決めないと落ちる
    UIPopoverPresentationController* popover = sheet.popoverPresentationController;
    popover.sourceView = parent.view;
    popover.sourceRect = CGRectMake(CGRectGetMidX(parent.view.bounds), CGRectGetMidY(parent.view.bounds), 0, 0);
    popover.permittedArrowDirections = 0;
    [parent presentViewController: sheet animated: YES completion: nil];
}
