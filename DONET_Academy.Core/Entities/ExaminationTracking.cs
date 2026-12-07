namespace DONET_Academy.Core.Entities;

public sealed class AssignmentRecipient
{
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }
}

public sealed class MissionContribution
{
    public int MissionId { get; set; }
    public int StudentId { get; set; }
    public int SourceId { get; set; }
}
