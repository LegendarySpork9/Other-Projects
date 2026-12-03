# Octopus Energy Usage Cost

## Overview

| | |
|---|---|
| **Description** | A cross-platform console application that collates Octopus Energy CSV usage data exports and calculates energy costs based on user-specified tariff rates. |
| **Author** | Toby Hunter |
| **Version** | 1.0.0 |
| **Repository** | https://github.com/LegendarySpork9/Other-Projects/tree/main/Octopus%20Energy%20Usage%20Cost |

## Technology Stack

| Component | Technology | Version |
|---|---|---|
| Runtime | .NET | 10.0 |
| Language | C# | 14 |
| Application Type | Console App | - |
| CSV Parsing | CsvHelper | 33.0.1 |

## Solution Structure

```
Octopus Energy Usage Cost/
├── Octopus Energy Usage Cost.sln
├── INFRASTRUCTURE.md
└── Octopus Energy Usage Cost/
    ├── Octopus Energy Usage Cost.csproj
    ├── Program.cs
    ├── Content/
    │   └── Logo.ico
    ├── Models/
    │   ├── Usage Record Model.cs
    │   └── Usage Summary Model.cs
    └── Services/
        ├── CSV Parsing Service.cs
        ├── Gas Conversion Service.cs
        ├── Cost Calculation Service.cs
        └── Display Service.cs
```

## Application Architecture

### Application Type

Interactive console application. The user is guided through a series of prompts to load CSV files, specify a tariff rate, and view cost breakdowns.

### Services

| Service | Responsibility |
|---|---|
| `CsvParsingService` | Loads and parses Octopus Energy CSV files. Auto-detects electricity vs gas from the header. Deduplicates overlapping records across multiple files. |
| `GasConversionService` | Converts gas consumption from cubic metres to kilowatt hours using the Ofgem formula. |
| `CostCalculationService` | Calculates total, daily, and monthly cost summaries from usage records and a tariff rate. |
| `DisplayService` | Formats and prints loading summaries, cost breakdowns, and totals to the console. |

### Models

| Model | Purpose |
|---|---|
| `UsageRecordModel` | Stores an individual half-hourly energy consumption reading (always in kWh after any gas conversion). |
| `UsageSummaryModel` | Stores aggregated usage and cost data for a time period (day, month, or overall). |

## Application Pipeline

1. Display welcome banner.
2. Prompt for CSV file paths (individual files or a directory). Validate that paths exist.
3. Peek at the first file to detect the energy type (electricity or gas).
4. If gas, prompt for the calorific value (default: 39.5).
5. Parse all CSV files via CsvHelper. Auto-detect energy type from headers, convert gas m³ to kWh, deduplicate by timestamp, and sort chronologically.
6. Display a loading summary (file count, record count, date range, duplicates removed).
7. Prompt for the energy rate in pence per kWh.
8. Calculate daily, monthly, and overall cost summaries.
9. Display the full cost report.
10. Prompt to recalculate with a different rate or exit.

## CSV Format

### Electricity

```
Consumption (kWh), Start, End
0.12400000000000000000, 2023-11-01T00:00:00+00:00, 2023-11-01T00:30:00+00:00
```

Headers: `Consumption (kWh)`, ` Start`, ` End` (note leading whitespace on Start and End). Some newer exports include an additional estimated cost column.

### Gas

```
Consumption (m³), Start, End
0.05600000000000000000, 2023-11-01T00:00:00+00:00, 2023-11-01T00:30:00+00:00
```

Headers: `Consumption (m³)`, ` Start`, ` End`. Gas consumption is in cubic metres and must be converted to kWh.

### Timestamps

ISO 8601 format with timezone offset (e.g. `2023-11-01T00:00:00+00:00`). Data is recorded in 30-minute intervals from smart meter readings.

## Gas Conversion

Gas consumption is converted from cubic metres to kilowatt hours using the Ofgem formula:

```
kWh = m³ × Volume Correction Factor × Calorific Value ÷ 3.6
```

| Component | Value | Notes |
|---|---|---|
| Volume Correction Factor | 1.02264 | Ofgem standard, accounts for temperature and pressure |
| Calorific Value | ~39.5 MJ/m³ (default) | Found on the gas bill in the m³-to-kWh breakdown section. Varies by region and changes over time. |
| 3.6 | Constant | Converts megajoules to kilowatt hours |

## CI/CD

| Workflow | Trigger | Purpose |
|---|---|---|
| Check for Linked Issue | Pull Request | Verifies that all PRs have a linked GitHub issue. |

## Hosting Requirements

| Requirement | Details |
|---|---|
| Runtime | .NET 10.0 |
| Platforms | Windows, Linux, macOS |
| File System | Read access to Octopus Energy CSV export files |
| Network | None |
