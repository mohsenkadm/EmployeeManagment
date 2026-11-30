namespace EmployeeManagment.Application.DTOs;

public class ReportDefinitionDto
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    /// <summary>الموظفون / الحضور / القروض / الإجازات / النقاط والمكافآت</summary>
    public string Group { get; set; } = string.Empty;
}

public class ReportQuery
{
    public string? Search { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    /// <summary>Used by the rewards reports. Defaults to the current year.</summary>
    public int? Year { get; set; }

    /// <summary>all | active | inactive (employees: active/inactive, leaves: approved/pending)</summary>
    public string? Status { get; set; }
}

public class ReportStatDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public class ReportResultDto
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    /// <summary>Column headers (Arabic, as in WPF; underscores replaced by spaces) in display order.</summary>
    public List<string> Columns { get; set; } = new();

    /// <summary>Each row maps column header → value.</summary>
    public List<Dictionary<string, object?>> Rows { get; set; } = new();

    public int RowCount { get; set; }

    /// <summary>The four stat cards of the report (first one is the record count).</summary>
    public List<ReportStatDto> Stats { get; set; } = new();
}

public class ReportExportFileDto
{
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}
