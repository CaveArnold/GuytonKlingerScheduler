# Guyton-Klinger Withdrawal Scheduler

## Overview
This is a headless C# Windows Application designed to automate the execution of the Guyton-Klinger withdrawal calculation stored procedures. It is optimized for use with **Windows Task Scheduler** and requires no user interaction.

The application connects to a SQL Server instance (LocalDB), executes the `[dbo].[usp_GKUpdate]` stored procedure, and captures detailed execution logs, including SQL `PRINT` messages and return codes.

## Features
* **Flexible Date Logic:** Can run for the current system date, a specific historical date, or iterate through a range of dates to backfill data.
* **Robust Logging:** Uses **Serilog** to write daily rolling log files.
* **SQL Integration:** Captures SQL Server `INFO` messages (PRINT statements) and Return Values (Success/Error codes).
* **Headless:** Runs without a GUI, making it suitable for background automation.

---

## Prerequisites
* .NET 6.0, 7.0, or 8.0 Runtime.
* SQL Server (Default configuration: `(localdb)\MSSQLLocalDB`).
* Database named `Guyton-Klinger-Withdrawals`.
* All the required database schema objects can be created using the DDL kept in this GitHub repository: [Guyton-Klinger-Withdrawals](https://github.com/CaveArnold/Guyton-Klinger-Withdrawals)

---

## Configuration
Database connection settings are defined in `Program.cs`. 

```csharp
private const string ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=Guyton-Klinger-Withdrawals;Trusted_Connection=True;TrustServerCertificate=True;";
```

## License

This project is licensed under the [GPL-3.0 License](LICENSE.txt).
