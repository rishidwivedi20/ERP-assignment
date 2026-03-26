# Item Processing Web Application

A production-ready .NET 8 MVC Web Application demonstrating a parent-child self-referencing hierarchy, robust weight distribution validation, transactional processing, and a visually appealing user interface.

## 🚀 Features
- **Tree-based Hierarchy**: Implements a self-referencing `Item` entity processed recursively.
- **Bulletproof Weight Validation**: Validates precision up to 4 decimal places natively in C# and SQL Server.
- **Transactional Consistency**: Uses `IDbContextTransaction` to ensure atomicity. Parent stays unprocessed if child insertions fail.
- **Dynamic Client Form**: Real-time form for adding outputs with instantaneous weight tallys and submission lock-outs.
- **Rich User Interface**: Custom UI system built on Bootstrap 5 (no generic defaults used). Clean CSS typography, micro-interactions, and visual status alerts.

## ⚙️ Requirements
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (or LocalDB)

## 🛠️ Setup Instructions

### Option 1: Using Entity Framework Migration (Recommended)
This approach allows EF Core to create the database schema automatically.

1. Clone or download the source code package to a folder.
2. Open a terminal or Command Prompt to the `ItemProcessing` folder.
3. Apply the database migrations:
   ```bash
   dotnet ef database update
   ```
4. Run the application:
   ```bash
   dotnet run
   ```
5. Browse to `http://localhost:5000` (or whichever port is assigned).

### Option 2: Using the Database Script
A generated SQL Server DDL/DML script is located at the project root folder.

1. Ensure your SQL Server instance is running.
2. In SQL Server Management Studio (SSMS) or Azure Data Studio, execute the script:
   `database_script.sql` (found in `ItemProcessing/database_script.sql`)
3. Open `appsettings.json` and ensure the `DefaultConnection` points to the correct database instance.
4. Run the application:
   ```bash
   dotnet run
   ```

## 🧪 Running Unit Tests
A dedicated xUnit test project `ItemProcessing.Tests` validates the core logic, weight calculations, transaction edge cases, and empty datasets.

To execute tests:
```bash
dotnet test
```

## 🏗️ Architecture Stack
- **Framework**: `ASP.NET Core 8.0 MVC`
- **Database ORM**: `Entity Framework Core 8.0`
- **Unit Testing**: `xUnit.net` + `Moq`
- **Frontend**: Vanilla Javascript + Vanilla CSS + Bootstrap 5 Grid System
