namespace SoftwareHosteleria.Application.DTOs;

public class DiagnosticSettings
{
    public const string SectionName = "DiagnosticSettings";
    public int TriggerComensales { get; set; } = 99;
    public string TriggerCode { get; set; } = "1234";
}
