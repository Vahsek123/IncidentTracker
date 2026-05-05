using IncidentTracker.Models;

namespace IncidentTracker.DTOs;

public record CreateIncidentRequest(
    string Title,
    IncidentCategory Category,
    DateTime? OccurredAt
);