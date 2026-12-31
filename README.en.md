# TimeRecord

[简体中文](README.md)　·　`csharp`  ·  `dotnet`  ·  `wpf`  ·  `sqlite`  ·  `task-management`

Organize tasks, plans and notes by date on Windows. A local SQLite database stores records alongside support for history, attachments and backups.

<img src="media/demo.gif" alt="Application view" width="820">

*Application view* · [Still frame](media/run.png)

## Quick start

Install a .NET 8 compatible SDK and Desktop Runtime on Windows. Select a date, create a record and change dates to inspect the list.

```shell
dotnet restore
dotnet run --project To_Do.csproj
```

Source entry　[`Services/RecordService.cs`](Services/RecordService.cs)　·　[中文使用说明](GUIDE.zh-CN.md)

## Architecture

```mermaid
flowchart LR
U[WPF views] <--> V[MainViewModel]
U --> S[RecordService] --> R[RecordRepository] --> D[SQLite]
U --> B[BackupService]
```

## Workflow

```mermaid
flowchart TD
A[Choose date] --> B[Create record] --> C[Save to SQLite] --> D[Refresh list]
D --> E{Change date?}
E -->|Yes| A
E -->|No| F[Inspect record]
```

## Experiment and scope

After database initialization in an isolated directory, call RecordService.CreateRecord three times for Todo items. One timed batch excludes setup and drawing. Offscreen WPF frames show empty and populated lists.

**3 SQLite-backed task writes · 53.09 ms total**
