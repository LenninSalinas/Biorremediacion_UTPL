public static class GrabRules
{
    public static bool CanHold(InteractableType target,
                               InteractableType? heldInLeft,
                               InteractableType? heldInRight)
    {
        HandSide side = target.GetHoldingHand();
        if (side == HandSide.None) return false;

        InteractableType? targetHand = side == HandSide.Left ? heldInLeft : heldInRight;
        InteractableType? otherHand = side == HandSide.Left ? heldInRight : heldInLeft;

        if (targetHand.HasValue) return false;
        if (!otherHand.HasValue) return true;
        return IsAllowedPair(target, otherHand.Value);
    }

    private static bool IsAllowedPair(InteractableType a, InteractableType b) =>
        (a == InteractableType.Multiparameter && b == InteractableType.Grabber) ||
        (a == InteractableType.Grabber && b == InteractableType.Multiparameter);
}