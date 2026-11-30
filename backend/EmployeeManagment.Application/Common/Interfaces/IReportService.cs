using EmployeeManagment.Application.DTOs;

namespace EmployeeManagment.Application.Common.Interfaces;

public interface IReportService
{
    /// <summary>The 15 report keys of WPF ReportsView.</summary>
    IReadOnlyList<ReportDefinitionDto> GetDefinitions();

    /// <summary>Requires ViewReports.</summary>
    Task<ReportResultDto> GetReportAsync(string key, ReportQuery query, CancellationToken cancellationToken = default);

    /// <summary>Requires ExportReports. Generates an .xlsx with ClosedXML.</summary>
    Task<ReportExportFileDto> ExportAsync(string key, ReportQuery query, CancellationToken cancellationToken = default);
}
