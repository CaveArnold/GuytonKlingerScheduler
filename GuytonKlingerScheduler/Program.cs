/* * Developer: Cave Arnold
 * AI Assistant: Gemini
 * Date: February 3, 2026
 * Version: 1.0.0
 *
 * -----------------------------------------------------------------------------
 * Application: Guyton-Klinger Withdrawal Scheduler
 * Description: Headless Console Application for automating the Guyton-Klinger 
 * withdrawal calculation logic via Windows Task Scheduler.
 * -----------------------------------------------------------------------------
 * * LOGIC OVERVIEW:
 * 1. Connects to SQL Server (LocalDB) to execute [dbo].[usp_GKUpdate].
 * 2. Captures execution details using Serilog (Rolling Daily Logs).
 * 3. Captures SQL 'PRINT' messages (InfoMessage) and SP Return Values.
 * * USAGE MODES (Command Line Arguments):
 * -------------------------------------
 * 1. Default (No Args): 
 * Executes for the CURRENT System Date.
 * > GuytonKlingerScheduler.exe
 * * 2. Single Date:
 * Executes for a specific provided date.
 * > GuytonKlingerScheduler.exe 2026-02-03
 * * 3. Date Range (Backfill):
 * Iterates through a start and end date (inclusive) sequentially.
 * > GuytonKlingerScheduler.exe 2026-01-01 2026-01-31
 * * DEPLOYMENT NOTES (Windows Task Scheduler):
 * ------------------------------------------
 * - Action: Start a program
 * - Program/script: Path to .exe
 * - Start in (Optional): MUST be set to the folder containing the .exe
 * (e.g., C:\Apps\GuytonKlingerScheduler\) to ensure logs are written correctly.
 * * -----------------------------------------------------------------------------
 */
using System;
using System.Data;
using System.IO;
using Microsoft.Data.SqlClient; // Nuget: Microsoft.Data.SqlClient
using Serilog;                  // Nuget: Serilog, Serilog.Sinks.File

namespace GuytonKlingerScheduler
{
    class Program
    {
        // CONFIGURATION
        private const string ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=Guyton-Klinger-Withdrawals;Trusted_Connection=True;TrustServerCertificate=True;";
        private const string LogFileName = "gk-update-log-.txt";

        static int Main(string[] args)
        {
            // 1. Configure Serilog
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    path: Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", LogFileName),
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
                )
                .CreateLogger();

            try
            {
                Log.Information("=== Application Started ===");

                // 2. Parse Arguments and Execute
                if (args.Length == 0)
                {
                    Log.Information("Mode: Default (System Date).");
                    RunStoredProcedure(null);
                }
                else if (args.Length == 1)
                {
                    if (DateTime.TryParse(args[0], out DateTime singleDate))
                    {
                        Log.Information("Mode: Single Date ({Date}).", singleDate.ToShortDateString());
                        RunStoredProcedure(singleDate);
                    }
                    else
                    {
                        throw new ArgumentException($"Invalid date format: '{args[0]}'.");
                    }
                }
                else if (args.Length == 2)
                {
                    if (DateTime.TryParse(args[0], out DateTime start) && DateTime.TryParse(args[1], out DateTime end))
                    {
                        ProcessDateRange(start, end);
                    }
                    else
                    {
                        throw new ArgumentException("Invalid date format.");
                    }
                }
                else
                {
                    throw new ArgumentException($"Expected 0, 1 or 2 date arguments but got {args.Length}.");
                }

                Log.Information("=== Application Completed Successfully ===");
                return 0;
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "=== Application Failed ===");
                return 1;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        private static void ProcessDateRange(DateTime start, DateTime end)
        {
            if (start > end)
            {
                throw new ArgumentException($"Start date {start.ToShortDateString()} is after end date {end.ToShortDateString()}.");
            }

            DateTime current = start;
            int count = 0;
            while (current <= end)
            {
                count++;
                Log.Information("Batch Processing [{Count}]: {Date}", count, current.ToShortDateString());
                RunStoredProcedure(current);
                current = current.AddDays(1);
            }
        }

        private static void RunStoredProcedure(DateTime? dateParam)
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                // 1. Capture SQL PRINT messages and Info messages
                // This allows Serilog to log any "PRINT 'Updated X rows'" statements from inside the SP.
                conn.InfoMessage += (object sender, SqlInfoMessageEventArgs e) =>
                {
                    Log.Information("[SQL SERVER MSG] {Message}", e.Message);
                };

                using (SqlCommand cmd = new SqlCommand("[dbo].[usp_GKUpdate]", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 300;

                    // Input Parameter: @Date
                    if (dateParam.HasValue)
                        cmd.Parameters.Add("@Date", SqlDbType.Date).Value = dateParam.Value;
                    else
                        cmd.Parameters.Add("@Date", SqlDbType.Date).Value = DBNull.Value;

                    // 2. Capture the Return Value
                    // Useful to see if the SP returned 0 (Success) or a custom error code.
                    SqlParameter returnParameter = cmd.Parameters.Add("@ReturnVal", SqlDbType.Int);
                    returnParameter.Direction = ParameterDirection.ReturnValue;

                    try
                    {
                        conn.Open();
                        Log.Debug("Executing Stored Procedure...");

                        cmd.ExecuteNonQuery();

                        // Log the Return Value (usually 0 for success)
                        int result = (int)returnParameter.Value;
                        Log.Information("Execution Finished. Return Code: {Code}", result);
                    }
                    catch (SqlException sqlEx)
                    {
                        Log.Error(sqlEx, "SQL Error Number: {Number}", sqlEx.Number);
                        throw;
                    }
                }
            }
        }
    }
}