namespace Backend.DTOs.Demo;

public sealed record DemoAdvanceRequest(DateOnly Date);
public sealed record FinishPreparationRequest(Guid NewHireId);
