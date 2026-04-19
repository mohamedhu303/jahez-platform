using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Registration;
using Jahez.Domain.Enums;

namespace Jahez.Application.Interfaces.Services;

/// Service interface for Registration operations
public interface IRegistrationService
{
    /// Create new registration (public - no auth required)
    /// </summary>
    /// <param name="request">Registration data</param>
    /// <returns>Created registration with confirmation</returns>
    Task<ApiResponse<RegistrationDto>> CreateRegistrationAsync(CreateRegistrationRequest request);

    /// Get registration by ID
    /// </summary>
    Task<ApiResponse<RegistrationDto>> GetRegistrationByIdAsync(string registrationId);

    /// Get all registrations for an event (admin only)
    Task<ApiResponse<PaginatedResult<RegistrationDto>>> GetEventRegistrationsAsync(
        string eventId,
        int pageNumber = 1,
        int pageSize = 20,
        RegistrationStatus? status = null,
        string? searchTerm = null);

    /// Get all registrations (admin only)
    Task<ApiResponse<PaginatedResult<RegistrationDto>>> GetAllRegistrationsAsync(
        int pageNumber = 1,
        int pageSize = 20);

    /// Update registration status (admin only)
    Task<ApiResponse<RegistrationDto>> UpdateRegistrationStatusAsync(
        string registrationId,
        RegistrationStatus newStatus);

    /// Mark registration as paid (admin only)
    Task<ApiResponse<RegistrationDto>> MarkAsPaidAsync(
        string registrationId,
        string transactionId);

    /// Cancel registration
    Task<ApiResponse<bool>> CancelRegistrationAsync(string registrationId);

    /// Check if email already registered for event
    Task<ApiResponse<bool>> IsEmailRegisteredAsync(string eventId, string email);

    /// Validate promo code
    Task<ApiResponse<PromoCodeValidationDto>> ValidatePromoCodeAsync(
        string eventId,
        string promoCode);

    /// Export registrations to CSV (admin only)
    Task<ApiResponse<byte[]>> ExportRegistrationsToCsvAsync(string eventId);
}

/// Promo code validation result
public class PromoCodeValidationDto
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalPrice { get; set; }
}