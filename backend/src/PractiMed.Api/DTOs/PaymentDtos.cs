namespace PractiMed.Api.DTOs;

/// <summary>What the provider's plan page needs to show the payment step, or why it cannot.</summary>
public record ProviderPaymentInfoDto(
    decimal? Price,
    string Currency,
    int DurationDays,
    string? WalletNumber,
    string? WalletHolder,
    bool IsConfigured,
    bool IsGoldActive,
    DateTime? GoldExpiresAt,
    bool HasPending,
    ProviderPaymentRequestDto? Latest);

/// <summary>One submitted transfer, as its own provider sees it.</summary>
public record ProviderPaymentRequestDto(
    int Id,
    string Status,
    decimal Amount,
    string Currency,
    string Reference,
    bool HasReceipt,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? RejectionReason,
    DateTime? ActivatedUntil);
/// <summary>A row in the admin queue.</summary>
public record AdminPaymentRowDto(
    int Id,
    int? FacilityId,
    string FacilityName,
    string? OwnerEmail,
    string Plan,
    decimal Amount,
    string Currency,
    string Reference,
    bool HasReceipt,
    string Status,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? ReviewedByEmail,
    string? RejectionReason,
    DateTime? ActivatedUntil,
    bool IsDemoData = false);

public record AdminPaymentsDto(
    int PendingCount,
    int ApprovedCount,
    int RejectedCount,
    IReadOnlyList<AdminPaymentRowDto> Rows);

/// <summary>The admin-editable payment settings. Null means "not set", never zero.</summary>
public record PaymentSettingsDto(
    decimal? Price,
    string Currency,
    string? WalletNumber,
    string? WalletHolder,
    int DurationDays,
    DateTime? UpdatedAt);

public record PaymentSettingsUpdateRequest(
    decimal? Price,
    string? WalletNumber,
    string? WalletHolder,
    int? DurationDays);

public record PaymentApproveRequest(int? Days, string? Note);

public record PaymentRejectRequest(string? Reason);
