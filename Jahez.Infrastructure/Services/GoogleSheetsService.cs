using Google.Apis.Auth.OAuth2;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Services;
using Jahez.Application.Interfaces.Services;
using Jahez.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Services;
using Jahez.Application.Interfaces.Services;
using Jahez.Infrastructure.Configuration;
using Microsoft.Extensions.Options; // ← Add this

namespace Jahez.Infrastructure.Services;

/// <summary>
/// Google Sheets service implementation
/// Handles all CRUD operations with Google Sheets API
/// </summary>
public class GoogleSheetsService : IGoogleSheetsService, IDisposable
{
    private readonly SheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;
    private readonly string[] _scopes = { SheetsService.Scope.Spreadsheets };

    public GoogleSheetsService(IOptions<GoogleSheetsConfig> config)
    {
        _config = config.Value;

        // Initialize Google Sheets service
        _sheetsService = InitializeSheetsService();
    }

    /// <summary>
    /// Initialize Google Sheets service with credentials
    /// </summary>
    private SheetsService InitializeSheetsService()
    {
        GoogleCredential credential;

        // Load credentials from JSON file
        using (var stream = new FileStream(_config.CredentialsPath, FileMode.Open, FileAccess.Read))
        {
            credential = GoogleCredential.FromStream(stream)
                .CreateScoped(_scopes);
        }

        // Create Sheets service
        return new SheetsService(new BaseClientService.Initializer()
        {
            HttpClientInitializer = credential,
            ApplicationName = _config.ApplicationName,
        });
    }

    /// <summary>
    /// Read all rows from a sheet
    /// </summary>
    public async Task<List<List<object>>> ReadSheetAsync(string sheetName)
    {
        try
        {
            var range = $"{sheetName}!A:Z"; // Read columns A to Z
            var request = _sheetsService.Spreadsheets.Values.Get(_config.SpreadsheetId, range);
            var response = await request.ExecuteAsync();

            var values = response.Values;
            if (values == null || values.Count == 0)
            {
                return new List<List<object>>();
            }

            // Convert to List<List<object>>
            return values.Select(row => row.ToList()).ToList();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error reading sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Append row to sheet
    /// </summary>
    public async Task<bool> AppendRowAsync(string sheetName, List<object> values)
    {
        try
        {
            var range = $"{sheetName}!A:A"; // Append after last row
            var valueRange = new ValueRange
            {
                Values = new List<IList<object>> { values }
            };

            var appendRequest = _sheetsService.Spreadsheets.Values.Append(
                valueRange,
                _config.SpreadsheetId,
                range);

            appendRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;

            var appendResponse = await appendRequest.ExecuteAsync();
            return appendResponse.Updates.UpdatedRows > 0;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error appending to sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update specific row
    /// </summary>
    public async Task<bool> UpdateRowAsync(string sheetName, int rowIndex, List<object> values)
    {
        try
        {
            var range = $"{sheetName}!A{rowIndex}:Z{rowIndex}";
            var valueRange = new ValueRange
            {
                Values = new List<IList<object>> { values }
            };

            var updateRequest = _sheetsService.Spreadsheets.Values.Update(
                valueRange,
                _config.SpreadsheetId,
                range);

            updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

            var updateResponse = await updateRequest.ExecuteAsync();
            return updateResponse.UpdatedRows > 0;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error updating row {rowIndex} in sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Delete row (by clearing it)
    /// Note: Google Sheets API doesn't have direct row deletion, so we clear the row
    /// </summary>
    public async Task<bool> DeleteRowAsync(string sheetName, int rowIndex)
    {
        try
        {
            var range = $"{sheetName}!A{rowIndex}:Z{rowIndex}";
            var requestBody = new ClearValuesRequest();

            var deleteRequest = _sheetsService.Spreadsheets.Values.Clear(
                requestBody,
                _config.SpreadsheetId,
                range);

            var response = await deleteRequest.ExecuteAsync();
            return response.ClearedRange != null;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error deleting row {rowIndex} in sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Find row by ID (searches first column)
    /// </summary>
    public async Task<int> FindRowByIdAsync(string sheetName, string id)
    {
        try
        {
            var rows = await ReadSheetAsync(sheetName);

            // Skip header row (index 0), start from row 1
            for (int i = 1; i < rows.Count; i++)
            {
                if (rows[i].Count > 0 && rows[i][0].ToString() == id)
                {
                    return i + 1; // Return 1-based index (Sheet row number)
                }
            }

            return -1; // Not found
        }
        catch (Exception ex)
        {
            throw new Exception($"Error finding ID '{id}' in sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get row by index
    /// </summary>
    public async Task<List<object>?> GetRowAsync(string sheetName, int rowIndex)
    {
        try
        {
            var range = $"{sheetName}!A{rowIndex}:Z{rowIndex}";
            var request = _sheetsService.Spreadsheets.Values.Get(_config.SpreadsheetId, range);
            var response = await request.ExecuteAsync();

            if (response.Values == null || response.Values.Count == 0)
            {
                return null;
            }

            return response.Values[0].ToList();
        }
        catch (Exception ex)
        {
            throw new Exception($"Error getting row {rowIndex} from sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Clear all data from sheet (keep headers)
    /// </summary>
    public async Task<bool> ClearSheetAsync(string sheetName)
    {
        try
        {
            // Clear from row 2 onwards (keep header row 1)
            var range = $"{sheetName}!A2:Z";
            var requestBody = new ClearValuesRequest();

            var clearRequest = _sheetsService.Spreadsheets.Values.Clear(
                requestBody,
                _config.SpreadsheetId,
                range);

            var response = await clearRequest.ExecuteAsync();
            return response.ClearedRange != null;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error clearing sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Batch update multiple rows
    /// </summary>
    public async Task<bool> BatchUpdateAsync(string sheetName, Dictionary<int, List<object>> updates)
    {
        try
        {
            var data = new List<ValueRange>();

            foreach (var update in updates)
            {
                var range = $"{sheetName}!A{update.Key}:Z{update.Key}";
                data.Add(new ValueRange
                {
                    Range = range,
                    Values = new List<IList<object>> { update.Value }
                });
            }

            var requestBody = new BatchUpdateValuesRequest
            {
                ValueInputOption = "USER_ENTERED",
                Data = data
            };

            var request = _sheetsService.Spreadsheets.Values.BatchUpdate(
                requestBody,
                _config.SpreadsheetId);

            var response = await request.ExecuteAsync();
            return response.TotalUpdatedRows > 0;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error batch updating sheet '{sheetName}': {ex.Message}", ex);
        }
    }

    public void Dispose()
    {
        _sheetsService?.Dispose();
    }
}