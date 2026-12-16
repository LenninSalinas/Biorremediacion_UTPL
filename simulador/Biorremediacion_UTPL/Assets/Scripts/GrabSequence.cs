public enum ProcedureStep
{
    PutOnGloves,
    TakeMultiparameter,
    TakeGrabber,
    AttachProbe,
    MeasureInWater
}

public static class GrabSequence
{
    public static ProcedureStep GetCurrentStep(bool hasBothGloves,
                                               InteractableType? heldInLeft,
                                               InteractableType? heldInRight,
                                               bool grabberHasProbe)
    {
        if (!hasBothGloves) return ProcedureStep.PutOnGloves;
        if (heldInLeft != InteractableType.Multiparameter) return ProcedureStep.TakeMultiparameter;
        if (heldInRight != InteractableType.Grabber) return ProcedureStep.TakeGrabber;
        return grabberHasProbe ? ProcedureStep.MeasureInWater : ProcedureStep.AttachProbe;
    }

    public static bool Allows(ProcedureStep step, InteractableType target) => step switch
    {
        ProcedureStep.PutOnGloves => target.IsGlove(),
        ProcedureStep.TakeMultiparameter => target == InteractableType.Multiparameter
                                         || target == InteractableType.Gps
                                         || target == InteractableType.Bottle,
        ProcedureStep.TakeGrabber => target == InteractableType.Grabber,
        ProcedureStep.AttachProbe => target == InteractableType.Probe,
        _ => false
    };

    public static string GetInstruction(ProcedureStep step, bool leftHandBusy) => step switch
    {
        ProcedureStep.PutOnGloves => "Paso 1 de 5: ponte los dos guantes (clic izquierdo sobre cada guante)",
        ProcedureStep.TakeMultiparameter => leftHandBusy
            ? "Paso 2 de 5: suelta lo que tienes en la mano izquierda y toma el multiparámetro"
            : "Paso 2 de 5: toma el multiparámetro (clic izquierdo)",
        ProcedureStep.TakeGrabber => "Paso 3 de 5: toma el agarrador telescópico (clic izquierdo)",
        ProcedureStep.AttachProbe => "Paso 4 de 5: apunta a una sonda y acóplala al agarrador (clic derecho)",
        ProcedureStep.MeasureInWater => "Paso 5 de 5: sumerge la sonda en el agua para medir",
        _ => string.Empty
    };
}
