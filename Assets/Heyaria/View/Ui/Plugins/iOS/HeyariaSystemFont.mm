#import <CoreText/CoreText.h>
#import <Foundation/Foundation.h>

/// 名前の合うフォントのファイルを探し、ファイルの中で何番目かを返す。無ければ -1。
extern "C" int HeyariaFindSystemFont(const char* postScriptName, char* path, int capacity)
{
    NSString* name = [NSString stringWithUTF8String: postScriptName];
    CTFontDescriptorRef wanted = CTFontDescriptorCreateWithNameAndSize((__bridge CFStringRef)name, 0);
    // 無い名前だと、CoreText は別のフォントで代えずに NULL を返す
    CTFontDescriptorRef found = CTFontDescriptorCreateMatchingFontDescriptor(wanted, (__bridge CFSetRef)[NSSet setWithObject: (__bridge NSString*)kCTFontNameAttribute]);
    CFRelease(wanted);
    if (found == NULL)
        return -1;

    NSURL* url = CFBridgingRelease(CTFontDescriptorCopyAttribute(found, kCTFontURLAttribute));
    CFRelease(found);
    if (url == nil || ![url.path getCString: path maxLength: capacity encoding: NSUTF8StringEncoding])
        return -1;

    NSArray* faces = CFBridgingRelease(CTFontManagerCreateFontDescriptorsFromURL((__bridge CFURLRef)url));
    for (NSUInteger index = 0; index < faces.count; index++)
    {
        NSString* face = CFBridgingRelease(CTFontDescriptorCopyAttribute((__bridge CTFontDescriptorRef)faces[index], kCTFontNameAttribute));
        if ([face isEqualToString: name])
            return (int)index;
    }
    return -1;
}
