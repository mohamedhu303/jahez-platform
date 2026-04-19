namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// Service interface for Google Sheets operations
/// This is our "database" layer
/// </summary>
public interface IGoogleSheetsService
{
    /// <summary>
    /// Read all rows from a sheet
    /// </summary>
    /// <param name="sheetName">Sheet name (e.g., "Events", "Registrations")</param>
    /// <returns>List of rows (each row is a list of cell values)</returns>
    Task<List<List<object>>> ReadSheetAsync(string sheetName);

    /// <summary>
    /// Append row to sheet
    /// </summary>
    Task<bool> AppendRowAsync(string sheetName, List<object> values);

    /// <summary>
    /// Update specific row
    /// </summary>
    /// <param name="sheetName">Sheet name</param>
    /// <param name="rowIndex">Row index (1-based, row 1 is header)</param>
    /// <param name="values">New values</param>
    Task<bool> UpdateRowAsync(string sheetName, int rowIndex, List<object> values);

    /// <summary>
    /// Delete row
    /// </summary>
    Task<bool> DeleteRowAsync(string sheetName, int rowIndex);

    /// <summary>
    /// Find row by ID (searches first column)
    /// </summary>
    /// <returns>Row index if found, -1 if not found</returns>
    Task<int> FindRowByIdAsync(string sheetName, string id);

    /// <summary>
    /// Get row by index
    /// </summary>
    Task<List<object>?> GetRowAsync(string sheetName, int rowIndex);

    /// <summary>
    /// Clear all data from sheet (keep headers)
    /// </summary>
    Task<bool> ClearSheetAsync(string sheetName);

    /// <summary>
    /// Batch update multiple rows
    /// </summary>
    Task<bool> BatchUpdateAsync(string sheetName, Dictionary<int, List<object>> updates);
}