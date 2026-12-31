# TimeRecord

[English](README.en.md)　·　`csharp`  ·  `dotnet`  ·  `wpf`  ·  `sqlite`  ·  `task-management`

在 Windows 上按日期整理任务、计划和笔记。记录保存在本地 SQLite 数据库，支持历史记录、附件和备份。

<img src="media/demo.gif" alt="应用界面" width="820">

*应用界面* · [静态截图](media/run.png)

## 快速开始

在 Windows 安装支持 .NET 8 的 SDK 和桌面运行时。启动后选择日期新建记录，切换日期检查列表。

```shell
dotnet restore
dotnet run --project To_Do.csproj
```

代码入口　[`Services/RecordService.cs`](Services/RecordService.cs)　·　[中文使用说明](GUIDE.zh-CN.md)

## 架构

```mermaid
flowchart LR
U[WPF views] <--> V[MainViewModel]
U --> S[RecordService] --> R[RecordRepository] --> D[SQLite]
U --> B[BackupService]
```

## 业务流程

```mermaid
flowchart TD
A[Choose date] --> B[Create record] --> C[Save to SQLite] --> D[Refresh list]
D --> E{Change date?}
E -->|Yes| A
E -->|No| F[Inspect record]
```

## 实验与边界

隔离目录初始化数据库后，用 RecordService.CreateRecord 连续写入三条 Todo。一次计时，不含建库和绘制。演示由 WPF 离屏渲染，展示空日期和有任务的列表。

**3 SQLite-backed task writes · 53.09 ms total**
