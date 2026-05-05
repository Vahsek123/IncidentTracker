using IncidentTracker.Models;

namespace IncidentTracker.DTOs;

public record UpdateStatusRequest(
    IncidentStatus Status,
    string? AssignedCrew,
    int? ResponseMinutes
);