#import <UIKit/UIKit.h>

// Godot's iOS touch events start at button-down. Hover supplies the position
// before a click, without intercepting taps or replacing UIKit menu input.
@interface BlastBattlePointer : NSObject <UIPointerInteractionDelegate>
@property(nonatomic, weak) UIView *view;
@property(nonatomic, strong) UIHoverGestureRecognizer *hover;
@property(nonatomic, strong) UIPointerInteraction *interaction;
@property(nonatomic) BOOL tracking;
@end

@implementation BlastBattlePointer
- (void)moved:(UIHoverGestureRecognizer *)gesture {
    self.tracking = gesture.state == UIGestureRecognizerStateBegan ||
                    gesture.state == UIGestureRecognizerStateChanged;
}

- (UIPointerStyle *)pointerInteraction:(UIPointerInteraction *)interaction styleForRegion:(UIPointerRegion *)region {
    UIBezierPath *cross = [UIBezierPath bezierPathWithRect:CGRectMake(-9, -1, 18, 2)];
    [cross appendPath:[UIBezierPath bezierPathWithRect:CGRectMake(-1, -9, 2, 18)]];
    return [UIPointerStyle styleWithShape:[UIPointerShape shapeWithPath:cross] constrainedAxes:0];
}
@end

// Called on the game main thread. A null view restores the system cursor.
int BlastReadPointer(void *handle, float *x, float *y) {
    static BlastBattlePointer *pointer;
    UIView *view = (__bridge UIView *)handle;
    if (!view || view != pointer.view) {
        [pointer.view removeGestureRecognizer:pointer.hover];
        [pointer.view removeInteraction:pointer.interaction];
        pointer = nil;
        if (!view) return 0;
        pointer = [BlastBattlePointer new];
        pointer.view = view;
        pointer.hover = [[UIHoverGestureRecognizer alloc] initWithTarget:pointer action:@selector(moved:)];
        pointer.hover.cancelsTouchesInView = NO;
        pointer.interaction = [[UIPointerInteraction alloc] initWithDelegate:pointer];
        [view addGestureRecognizer:pointer.hover];
        [view addInteraction:pointer.interaction];
    }
    if (!pointer.tracking || CGRectIsEmpty(view.bounds)) return 0;
    CGPoint point = [pointer.hover locationInView:view];
    *x = (point.x - CGRectGetMinX(view.bounds)) / CGRectGetWidth(view.bounds);
    *y = (point.y - CGRectGetMinY(view.bounds)) / CGRectGetHeight(view.bounds);
    return 1;
}
