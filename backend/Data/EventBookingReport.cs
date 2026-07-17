using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using EventBoard.Api.Models;

namespace EventBoard.Api.Data;

public class EventBookingReport
{
    public async Task<List<EventBookingTally>> GetBookingTalliesAsync(string connectionString, DateTime startDate, DateTime endDate)
    {
        var tallies = new List<EventBookingTally>();

        // 1. Establish the connection
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        // 2. Prepare the highly optimized SQL query
        // Using LEFT JOIN ensures we get Events even if they have 0 bookings within the date range
        string sql = @"
            SELECT e.Id AS EventId, e.Title, COUNT(eb.Id) AS BookingCount
            FROM Events e
            LEFT JOIN EventBookings eb 
                ON e.Id = eb.EventId 
                AND eb.BookingDate >= @StartDate 
                AND eb.BookingDate <= @EndDate
            GROUP BY e.Id, e.Title
            ORDER BY BookingCount DESC;
        ";

        // 3. Create the command and assign parameters
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@StartDate", System.Data.SqlDbType.DateTime2) { Value = startDate });
        command.Parameters.Add(new SqlParameter("@EndDate", System.Data.SqlDbType.DateTime2) { Value = endDate });

        // 4. Execute and read
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tallies.Add(new EventBookingTally
            {
                EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                BookingCount = reader.GetInt32(reader.GetOrdinal("BookingCount"))
            });
        }

        return tallies;
    }
}
