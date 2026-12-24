using SportClub.Domain.Entities;

namespace SportClub.Api.Interfaces;

public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request);
    Task<TokenResponse> LoginAsync(LoginRequest request);
    Task<TokenResponse> RefreshAsync(RefreshRequest request);
    Task LogoutAsync(RefreshRequest request);
    Task<UserResponse> GetMeAsync();
    Task<UserResponse> UpdateMeAsync(UpdateMeRequest request, uint expectedVersion);
    Task ChangePasswordAsync(ChangePasswordRequest request);
}

public interface IUserService
{
    Task<PagedResult<UserListItem>> ListAsync(UserQuery query);
    Task<UserResponse> GetAsync(Guid id);
    Task<UserResponse> CreateAsync(CreateUserRequest request);
    Task<UserResponse> SetRolesAsync(Guid id, SetRolesRequest request, uint expectedVersion);
    Task<UserResponse> SetVenuesAsync(Guid id, SetVenuesRequest request, uint expectedVersion);
    Task DeactivateAsync(Guid id);
    Task<UserResponse> ActivateAsync(Guid id);
    Task<UserResponse> SetPasswordAsync(Guid id, SetPasswordRequest request, uint expectedVersion);
    Task<CustomerResponse> SetCustomerPasswordAsync(Guid id, SetPasswordRequest request, uint expectedVersion);
    Task<IReadOnlyList<CustomerResponse>> SearchCustomersAsync(CustomerQuery query);
    Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request);
    Task<User> AddAsync(RegisterRequest request, IReadOnlyCollection<Role> roles, Guid? grantedBy, IReadOnlyCollection<Guid>? venueIds = null);
}

public interface IVenueService
{
    Task<IReadOnlyList<VenueResponse>> ListAsync(bool includeClosed = false);
    Task<VenueResponse> GetAsync(Guid id);
    Task<VenueResponse> CreateAsync(CreateVenueRequest request);
    Task<VenueResponse> UpdateAsync(Guid id, UpdateVenueRequest request, uint expectedVersion);
    Task<VenueResponse> SetLogoAsync(Guid id, IFormFile? file, uint expectedVersion, bool admin = false);
    Task<VenueResponse> RemoveLogoAsync(Guid id, uint expectedVersion, bool admin = false);
    Task<VenueResponse> SetOpenAsync(Guid id, bool open, uint expectedVersion);
    Task<IReadOnlyList<HolidayResponse>> ListHolidaysAsync(Guid venueId, int? year);
    Task<HolidayResponse> AddHolidayAsync(Guid venueId, HolidayRequest request);
    Task DeleteHolidayAsync(Guid id);
    Task<CancellationPoliciesResponse> GetCancellationPoliciesAsync(Guid venueId);
    Task<CancellationPoliciesResponse> SetCancellationPoliciesAsync(Guid venueId, CancellationPoliciesRequest request, uint expectedVenueVersion);
}

public interface IFieldService
{
    Task<IReadOnlyList<FieldResponse>> ListAsync(FieldQuery query);
    Task<FieldResponse> GetAsync(Guid id);
    Task<FieldResponse> CreateAsync(FieldRequest request);
    Task<FieldResponse> UpdateAsync(Guid id, FieldRequest request, uint expectedVersion);
    Task DeactivateAsync(Guid id);
    Task<FieldResponse> SetOpeningHoursAsync(Guid id, OpeningHoursRequest request, uint expectedVersion);
    Task<IReadOnlyList<PriceRuleResponse>> ListPriceRulesAsync(Guid fieldId, bool includeInactive);
    Task<PriceRuleResponse> AddPriceRuleAsync(Guid fieldId, PriceRuleRequest request);
    Task<PriceRuleResponse> UpdatePriceRuleAsync(Guid id, UpdatePriceRuleRequest request, uint expectedVersion);
    Task DeactivatePriceRuleAsync(Guid id, string? reason);
}

public interface IAvailabilityService
{
    Task<AvailabilityResponse> GetAsync(AvailabilityQuery query);
    Task<QuoteResponse> QuoteAsync(Guid fieldId, QuoteQuery query);
}

public interface IBookingService
{
    Task<BookingResponse> CreateAsync(CreateBookingRequest request);
    Task<PagedResult<BookingListItem>> ListAsync(BookingQuery query);
    Task<BookingResponse> GetAsync(Guid id);
    Task<BookingResponse> GetByNoAsync(string bookingNo);
    Task<CancelPreviewResponse> CancelPreviewAsync(Guid id, CancelReason reason);
    Task<CancelBookingResponse> CancelAsync(Guid id, CancelBookingRequest request, uint expectedVersion);
    Task<ReschedulePreviewResponse> ReschedulePreviewAsync(Guid id, ReschedulePreviewQuery query);
    Task<RescheduleResponse> RescheduleAsync(Guid id, RescheduleRequest request, uint expectedVersion);
    Task<CheckInQrResponse> GetCheckInQrAsync(Guid id);
    Task<CheckInResponse> CheckInAsync(CheckInRequest request);
    Task<BookingResponse> MarkNoShowAsync(Guid id, uint expectedVersion);
    Task<BookingResponse> UndoNoShowAsync(Guid id, uint expectedVersion);
}

public interface IPaymentService
{
    Task<PaymentResponse> PayCashAsync(Guid bookingId, CashPaymentRequest request);
    Task<PaymentResponse> GetAsync(Guid id);
    Task<IReadOnlyList<PaymentResponse>> ListForBookingAsync(Guid bookingId);
    Task<RefundResponse> RefundAsync(Guid paymentId, RefundRequest request);
    Task<RefundResponse> CompleteCashRefundAsync(Guid refundId, uint expectedVersion);
}

public interface ICalendarService
{
    Task<CalendarResponse> GetAsync(CalendarQuery query);
    Task<BlockResponse> BlockAsync(Guid fieldId, BlockRequest request);
    Task UnblockAsync(Guid slotId);
}

public interface IReportService
{
    Task<RevenueReport> RevenueAsync(ReportQuery query);
    Task<UtilizationReport> UtilizationAsync(ReportQuery query);
}
