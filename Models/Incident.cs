namespace IncidentTracker.Models;

public class Incident
{
  public int Id { get; set; }
  public string Title { get; set; } = string.Empty;
  public IncidentCategory Category { get; set; }
  public IncidentStatus Status { get; set; }
  public string? AssignedCrew { get; set; }
  public int? ResponseMinutes { get; set; }
  public DateTime OccurredAt { get; set; }
  public DateTime CreatedAt { get; set; }
  public DateTime UpdatedAt { get; set; }
}

public enum IncidentCategory { Fire, Rescue, Medical, Hazmat, Other }

public enum IncidentStatus { Active, InProgress, Resolved, Closed }