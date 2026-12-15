public enum InteractableType
{
    LeftGlove,
    RightGlove,
    Multiparameter,
    Gps,
    Bottle,
    Grabber,
    Probe
}

public enum HandSide
{
    None,
    Left,
    Right
}

public static class InteractableTypeExtensions
{
    public static bool IsGlove(this InteractableType type) =>
        type == InteractableType.LeftGlove || type == InteractableType.RightGlove;

    public static HandSide GetHoldingHand(this InteractableType type) => type switch
    {
        InteractableType.Multiparameter => HandSide.Left,
        InteractableType.Gps => HandSide.Left,
        InteractableType.Bottle => HandSide.Left,
        InteractableType.Grabber => HandSide.Right,
        _ => HandSide.None
    };
}