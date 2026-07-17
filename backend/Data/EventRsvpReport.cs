using EventBoard.Api.Models;
using Microsoft.Data.SqlClient;

namespace EventBoard.Api.Data;

public class EventRsvpReport
{
    public async Task<List<EventRsvpTally>> GetRsvpTalliesAsync(
        string connectionString,
        DateTime startDate,
        DateTime endDate)
    {
        var tallies = new List<EventRsvpTally>();

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT e.Id AS EventId, e.Title, COUNT(r.Id) AS RsvpCount
            FROM Events e
            LEFT JOIN EventRsvps r
                ON e.Id = r.EventId
                AND r.RespondedAt >= @StartDate
                AND r.RespondedAt <= @EndDate
            GROUP BY e.Id, e.Title
            ORDER BY RsvpCount DESC;
            """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@StartDate", System.Data.SqlDbType.DateTime2)
        {
            Value = startDate
        });
        command.Parameters.Add(new SqlParameter("@EndDate", System.Data.SqlDbType.DateTime2)
        {
            Value = endDate
        });

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tallies.Add(new EventRsvpTally
            {
                EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                RsvpCount = reader.GetInt32(reader.GetOrdinal("RsvpCount"))
            });
        }

        return tallies;
    }
}
