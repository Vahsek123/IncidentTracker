using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using IncidentTracker.Data;
using IncidentTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace IncidentTracker.Services;

public class CsvImportService(AppDbContext db)
{
  private static readonly string[] ValidDateFormats =
      ["yyyy-MM-dd HH:mm", "yyyy-MM-dd", "MM/dd/yyyy HH:mm", "MM/dd/yyyy"];

  public async Task<int> ImportAsync(string filePath)
  {
    if (await db.Incidents.AnyAsync()) return 0;

    using var reader = new StreamReader(filePath);
    using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

    var records = new List<Incident>();
    await csv.ReadAsync(); csv.ReadHeader();

    while (await csv.ReadAsync())
    {
      var rawStatus = csv.GetField("status") ?? "";
      var rawCategory = csv.GetField("category") ?? "";
      var rawCrew = csv.GetField("assigned_crew") ?? "";
      var rawMins = csv.GetField<string>("response_mins");
      var rawDate = csv.GetField("timestamp") ?? "";

      if (!TryParseCategory(rawCategory, out var category)) continue; // skip unrecognised
      if (!TryParseStatus(rawStatus, out var status)) continue;
      if (!TryParseDate(rawDate, out var occurredAt)) continue;

      var responseMins = TryParseResponseMins(rawMins); // returns null for 999 or empty

      records.Add(new Incident
      {
        Title = TitleCase(csv.GetField("title") ?? "Untitled"),
        Category = category,
        Status = status,
        AssignedCrew = NormaliseCrew(rawCrew),
        ResponseMinutes = responseMins,
        OccurredAt = occurredAt,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
      });
    }

    db.Incidents.AddRange(records);
    await db.SaveChangesAsync();
    return records.Count;
  }

  private static bool TryParseCategory(string raw, out IncidentCategory cat) =>
      Enum.TryParse(raw.Trim(), ignoreCase: true, out cat);

  private static bool TryParseStatus(string raw, out IncidentStatus status) =>
      Enum.TryParse(raw.Trim(), ignoreCase: true, out status);

  private static bool TryParseDate(string raw, out DateTime dt) =>
      DateTime.TryParseExact(raw.Trim(), ValidDateFormats,
          CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);

  private static int? TryParseResponseMins(string? raw)
  {
    if (!int.TryParse(raw, out var val)) return null;
    return val >= 999 ? null : val;
  }

  private static string? NormaliseCrew(string raw)
  {
    if (string.IsNullOrWhiteSpace(raw)) return null;
    return Regex.Replace(raw.Trim().ToUpper(), @"\s+", "-"); // "Alpha 3" -> "ALPHA-3"
  }

  private static string TitleCase(string s) =>
      CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLower());
}