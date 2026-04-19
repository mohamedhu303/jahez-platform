namespace Jahez.Infrastructure.Configuration;

/// <summary>
/// Google Sheets configuration settings
/// Loaded from appsettings.json
/// </summary>
public class GoogleSheetsConfig
{
    /// <summary>
    /// Google Sheets Spreadsheet ID
    /// Found in URL: https://docs.google.com/spreadsheets/d/{SPREADSHEET_ID}/edit
    /// </summary>
    public string SpreadsheetId { get; set; } = string.Empty;

    /// Application name (for Google API)
    public string ApplicationName { get; set; } = "Jahez Platform";

    /// Path to credentials JSON file
    /// Download from Google Cloud Console
    public string CredentialsPath { get; set; } = "credentials.json";

    /// Sheet names configuration
    public SheetNames Sheets { get; set; } = new();
}

/// Sheet names in the spreadsheet
public class SheetNames
{
    public string Events { get; set; } = "Events";
    public string Registrations { get; set; } = "Registrations";
    public string Speakers { get; set; } = "Speakers";
    public string Certificates { get; set; } = "Certificates";
    public string Attendance { get; set; } = "Attendance";
    public string Sponsors { get; set; } = "Sponsors";
    public string CustomForms { get; set; } = "CustomForms";
    public string FormSubmissions { get; set; } = "FormSubmissions";
}