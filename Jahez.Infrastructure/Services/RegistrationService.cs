using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Registration;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Domain.Enums;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Options;
using System.Text;

namespace Jahez.Infrastructure.Services;

/// <summary>
/// Registration service implementation
/// Handles participant registration operations
/// </summary>
public class RegistrationService : IRegistrationService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly IEventService _eventService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName;

    public RegistrationService(
        IGoogleSheetsService sheetsService,
        IEventService eventService,
        IOptions<GoogleSheetsConfig> config)
    {
        _sheetsService = sheetsService;
        _eventService = eventService;
        _config = config.Value;
        _sheetName = _config.Sheets.Registrations;
    }

    /// <summary>
    /// Create new registration (public - no auth required)
    /// </summary>
    public async Task<ApiResponse<RegistrationDto>> CreateRegistrationAsync(
        CreateRegistrationRequest request)
    {
        try
        {
            // Validate event exists and registration is open
            var eventResponse = await _eventService.GetEventByIdAsync(request.EventId);

            if (!eventResponse.Success)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Event not found",
                    404
                );
            }

            var eventData = eventResponse.Data!;

            // Check if registration is open
            if (!eventData.RegistrationOpen)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Registration is closed for this event",
                    400
                );
            }

            // Check if event is full
            if (eventData.IsFull)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Event is full. No spots available",
                    400
                );
            }

            // Check if registration deadline passed
            if (DateTime.UtcNow > eventData.RegistrationDeadline)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Registration deadline has passed",
                    400
                );
            }

            // Check if email already registered
            var emailCheck = await IsEmailRegisteredAsync(request.EventId, request.Email);
            if (emailCheck.Data == true)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "This email is already registered for this event",
                    400
                );
            }

            // Create registration entity
            var registration = new Registration
            {
                Id = Guid.NewGuid().ToString(),
                EventId = request.EventId,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                PromoCode = request.PromoCode,
                SelectedSession = request.SelectedSession,
                Status = RegistrationStatus.Confirmed,
                IsPaid = false,
                RegistrationTime = DateTime.UtcNow,
                HasAttended = false,
                CreatedAt = DateTime.UtcNow,

                Governorate = request.Governorate,
                AttendeeType = request.AttendeeType,
                University = request.University,
                Faculty = request.Faculty,
                AcademicYear = request.AttendeeType == "Student"
                                ? request.AcademicYear
                                : null,
                LinkedInUrl = request.LinkedInUrl,
            };

            // Convert to sheet row and append
            var row = RegistrationMapper.ToSheetRow(registration);
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Failed to create registration",
                    500
                );
            }

            var registrationDto = MapToDto(registration, eventData.Title, eventData.EventDate);

            return ApiResponse<RegistrationDto>.SuccessResponse(
                registrationDto,
                "Registration successful! Check your email for confirmation."
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<RegistrationDto>.ErrorResponse(
                $"Error creating registration: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Get registration by ID
    /// </summary>
    public async Task<ApiResponse<RegistrationDto>> GetRegistrationByIdAsync(
        string registrationId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, registrationId);

            if (rowIndex == -1)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Registration not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var registration = RegistrationMapper.FromSheetRow(row!);

            // ✅ جيب الـ Event details
            string? eventTitle = null;
            DateTime? eventDate = null;

            if (!string.IsNullOrEmpty(registration.EventId))
            {
                var eventResponse = await _eventService.GetEventByIdAsync(registration.EventId);
                if (eventResponse.Success && eventResponse.Data != null)
                {
                    eventTitle = eventResponse.Data.Title;
                    eventDate = eventResponse.Data.EventDate;
                }
            }

            // ✅ بعت الـ Event details للـ DTO
            var dto = MapToDto(registration, eventTitle, eventDate);

            return ApiResponse<RegistrationDto>.SuccessResponse(dto);
        }
        catch (Exception ex)
        {
            return ApiResponse<RegistrationDto>.ErrorResponse(
                $"Error retrieving registration: {ex.Message}", 500);
        }
    }

    /// <summary>
    /// Get all registrations for an event (admin only)
    /// </summary>
    public async Task<ApiResponse<PaginatedResult<RegistrationDto>>> GetEventRegistrationsAsync(
        string eventId,
        int pageNumber = 1,
        int pageSize = 10000,
        RegistrationStatus? status = null,
        string? searchTerm = null)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var registrations = dataRows
                .Select(RegistrationMapper.FromSheetRow)
                .Where(r => r.EventId == eventId)
                .ToList();

            // Apply filters
            if (status.HasValue)
            {
                registrations = registrations
                    .Where(r => r.Status == status.Value)
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var search = searchTerm.ToLower();
                registrations = registrations.Where(r =>
                    r.FirstName.ToLower().Contains(search) ||
                    r.LastName.ToLower().Contains(search) ||
                    r.Email.ToLower().Contains(search) ||
                    r.PhoneNumber.Contains(search)
                ).ToList();
            }

            // Order by registration time (newest first)
            registrations = registrations
                .OrderByDescending(r => r.RegistrationTime)
                .ToList();

            // Pagination
            var totalCount = registrations.Count;
            var paginatedRegistrations = registrations
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var dtos = paginatedRegistrations.Select(r => MapToDto(r)).ToList();

            var result = PaginatedResult<RegistrationDto>.Create(
                dtos,
                pageNumber,
                pageSize,
                totalCount
            );

            return ApiResponse<PaginatedResult<RegistrationDto>>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResult<RegistrationDto>>.ErrorResponse(
                $"Error retrieving registrations: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Get all registrations (admin only)
    /// </summary>
    public async Task<ApiResponse<PaginatedResult<RegistrationDto>>> GetAllRegistrationsAsync(
        int pageNumber = 1,
        int pageSize = 10000)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var registrations = dataRows
                .Select(RegistrationMapper.FromSheetRow)
                .OrderByDescending(r => r.RegistrationTime)
                .ToList();

            var totalCount = registrations.Count;
            var paginatedRegistrations = registrations
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var dtos = paginatedRegistrations.Select(r => MapToDto(r)).ToList();

            var result = PaginatedResult<RegistrationDto>.Create(
                dtos,
                pageNumber,
                pageSize,
                totalCount
            );

            return ApiResponse<PaginatedResult<RegistrationDto>>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResult<RegistrationDto>>.ErrorResponse(
                $"Error retrieving registrations: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Update registration status (admin only)
    /// </summary>
    public async Task<ApiResponse<RegistrationDto>> UpdateRegistrationStatusAsync(
        string registrationId,
        RegistrationStatus newStatus)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, registrationId);

            if (rowIndex == -1)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Registration not found",
                    404
                );
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var registration = RegistrationMapper.FromSheetRow(row!);

            registration.Status = newStatus;
            registration.UpdatedAt = DateTime.UtcNow;

            var updatedRow = RegistrationMapper.ToSheetRow(registration);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            var dto = MapToDto(registration);

            return ApiResponse<RegistrationDto>.SuccessResponse(
                dto,
                "Registration status updated successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<RegistrationDto>.ErrorResponse(
                $"Error updating status: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Mark registration as paid (admin only)
    /// </summary>
    public async Task<ApiResponse<RegistrationDto>> MarkAsPaidAsync(
        string registrationId,
        string transactionId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, registrationId);

            if (rowIndex == -1)
            {
                return ApiResponse<RegistrationDto>.ErrorResponse(
                    "Registration not found",
                    404
                );
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var registration = RegistrationMapper.FromSheetRow(row!);

            registration.IsPaid = true;
            registration.PaymentTransactionId = transactionId;
            registration.Status = RegistrationStatus.Paid;
            registration.UpdatedAt = DateTime.UtcNow;

            var updatedRow = RegistrationMapper.ToSheetRow(registration);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            var dto = MapToDto(registration);

            return ApiResponse<RegistrationDto>.SuccessResponse(
                dto,
                "Registration marked as paid successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<RegistrationDto>.ErrorResponse(
                $"Error marking as paid: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Cancel registration
    /// </summary>
    public async Task<ApiResponse<bool>> CancelRegistrationAsync(string registrationId)
    {
        try
        {
            return await UpdateRegistrationStatusAsync(
                registrationId,
                RegistrationStatus.Cancelled
            ).ContinueWith(t => ApiResponse<bool>.SuccessResponse(
                t.Result.Success,
                t.Result.Message
            ));
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error cancelling registration: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Check if email already registered for event
    /// </summary>
    public async Task<ApiResponse<bool>> IsEmailRegisteredAsync(
        string eventId,
        string email)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var exists = dataRows
                .Select(RegistrationMapper.FromSheetRow)
                .Any(r => r.EventId == eventId &&
                         r.Email.ToLower() == email.ToLower() &&
                         r.Status != RegistrationStatus.Cancelled);

            return ApiResponse<bool>.SuccessResponse(exists);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error checking email: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Validate promo code (placeholder - implement based on your promo code logic)
    /// </summary>
    public async Task<ApiResponse<PromoCodeValidationDto>> ValidatePromoCodeAsync(
        string eventId,
        string promoCode)
    {
        try
        {
            // TODO: Implement promo code validation logic
            // For now, return invalid
            var result = new PromoCodeValidationDto
            {
                IsValid = false,
                Message = "Promo code validation not implemented yet",
                DiscountPercentage = 0,
                DiscountAmount = 0,
                FinalPrice = 0
            };

            return ApiResponse<PromoCodeValidationDto>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<PromoCodeValidationDto>.ErrorResponse(
                $"Error validating promo code: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Export registrations to CSV (admin only)
    /// </summary>
    public async Task<ApiResponse<byte[]>> ExportRegistrationsToCsvAsync(string eventId)
    {
        try
        {
            var registrationsResponse = await GetEventRegistrationsAsync(
                eventId,
                1,
                int.MaxValue
            );

            if (!registrationsResponse.Success)
            {
                return ApiResponse<byte[]>.ErrorResponse(
                    registrationsResponse.Message,
                    registrationsResponse.StatusCode
                );
            }

            var registrations = registrationsResponse.Data!.Items;

            var csv = new StringBuilder();
            csv.AppendLine("ID,First Name,Last Name,Email,Phone,Status,Paid,Registration Time,Attended");

            foreach (var reg in registrations)
            {
                csv.AppendLine($"{reg.Id},{reg.FirstName},{reg.LastName},{reg.Email}," +
                             $"{reg.PhoneNumber},{reg.StatusString},{reg.IsPaid}," +
                             $"{reg.RegistrationTime:yyyy-MM-dd HH:mm:ss},{reg.HasAttended}");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());

            return ApiResponse<byte[]>.SuccessResponse(
                bytes,
                "CSV exported successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<byte[]>.ErrorResponse(
                $"Error exporting CSV: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Map Registration entity to DTO
    /// </summary>
    private RegistrationDto MapToDto(
        Registration entity,
        string? eventTitle = null,
        DateTime? eventDate = null)
    {
        return new RegistrationDto
        {
            Id = entity.Id,
            EventId = entity.EventId,
            FirstName = entity.FirstName,
            LastName = entity.LastName,
            Email = entity.Email,
            PhoneNumber = entity.PhoneNumber,
            PromoCode = entity.PromoCode,
            SelectedSession = entity.SelectedSession,
            Status = entity.Status,
            IsPaid = entity.IsPaid,
            PaymentTransactionId = entity.PaymentTransactionId,
            RegistrationTime = entity.RegistrationTime,
            HasAttended = entity.HasAttended,
            CheckInTime = entity.CheckInTime,
            Notes = entity.Notes,
            EventTitle = eventTitle,
            EventDate = eventDate,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}