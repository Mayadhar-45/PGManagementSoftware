using PGManagement.Application.DTOs.Rent;
using PGManagement.Domain.Enums;

namespace PGManagement.Application.Services;

public interface IRentService
{
    Task<GenerateMonthlyRentResponse> GenerateMonthlyRentAsync(
        GenerateMonthlyRentRequest request,
        CancellationToken cancellationToken = default);

    Task<RentPaymentDto> RecordPaymentAsync(
        RecordRentPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RentRecordDto>> GetRecordsAsync(
        Guid? propertyId = null,
        int? year = null,
        int? month = null,
        RentPaymentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RentPaymentDto>> GetPaymentsAsync(
        Guid? propertyId = null,
        Guid? tenantId = null,
        int? year = null,
        int? month = null,
        CancellationToken cancellationToken = default);

    Task<RentCollectionSummaryDto> GetSummaryAsync(
        int year,
        int month,
        Guid? propertyId = null,
        CancellationToken cancellationToken = default);
}
