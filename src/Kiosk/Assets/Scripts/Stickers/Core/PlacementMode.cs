/// <summary>
/// How a sticker is positioned relative to landmarks and screen.
/// </summary>
public enum PlacementMode
{
    /// Follow face landmark (detected at runtime via ILandmarkService)
    FaceTracking = 0,

    /// Fixed screen position (user-placed, doesn't move)
    ScreenPosition = 1,

    /// Follow hand landmark (left or right hand)
    HandTracking = 2,

    /// Fixed to screen, doesn't follow anything
    Fixed = 3,

    /// Physics simulation (gravity, collisions)
    Physics = 4
}
