namespace SportClub.Api.Exceptions;

// Errors used by the retained booking and venue features.
public static class Errors
{
    private const int BadRequest = StatusCodes.Status400BadRequest;
    private const int Conflict = StatusCodes.Status409Conflict;

    // ---------------------------------------------------------------- sign-in
    public static readonly ErrorDefinition InvalidCredentialsDef = new("INVALID_CREDENTIALS", StatusCodes.Status401Unauthorized,
        "Incorrect username or password.", "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง");
    public static readonly ErrorDefinition AccountLockedDef = new("ACCOUNT_LOCKED", StatusCodes.Status423Locked,
        "Too many attempts. Try again in {minutes} minutes.", "ลองผิดหลายครั้ง กรุณารอ {minutes} นาที");
    public static readonly ErrorDefinition RefreshTokenInvalidDef = new("REFRESH_TOKEN_INVALID", StatusCodes.Status401Unauthorized,
        "Please sign in again.", "กรุณาเข้าสู่ระบบใหม่");
    public static readonly ErrorDefinition PasswordIncorrectDef = new("PASSWORD_INCORRECT", BadRequest,
        "The current password is incorrect.", "รหัสผ่านปัจจุบันไม่ถูกต้อง");

    // ---------------------------------------------------------------- accounts
    public static readonly ErrorDefinition UsernameInvalidDef = new("USERNAME_INVALID", BadRequest,
        "A username is 3-50 characters of a-z, 0-9, '.' and '_'.", "ชื่อผู้ใช้ต้องมี 3-50 ตัว ใช้ได้ a-z 0-9 . และ _");
    public static readonly ErrorDefinition PhoneInvalidDef = new("PHONE_INVALID", BadRequest,
        "{value} is not a phone number.", "{value} ไม่ใช่เบอร์โทรที่ถูกต้อง");
    public static readonly ErrorDefinition UsernameTakenDef = new("USERNAME_TAKEN", Conflict,
        "The username {username} is taken.", "ชื่อผู้ใช้ {username} มีคนใช้แล้ว");
    public static readonly ErrorDefinition PhoneTakenDef = new("PHONE_TAKEN", Conflict,
        "This phone number is already registered.", "เบอร์นี้ลงทะเบียนแล้ว");
    public static readonly ErrorDefinition EmailTakenDef = new("EMAIL_TAKEN", Conflict,
        "This email is already registered.", "อีเมลนี้ลงทะเบียนแล้ว");
    public static readonly ErrorDefinition RolesRequiredDef = new("ROLES_REQUIRED", BadRequest,
        "Give the user at least one role.", "ต้องมีบทบาทอย่างน้อยหนึ่งบทบาท");
    public static readonly ErrorDefinition CannotChangeOwnAdminDef = new("CANNOT_CHANGE_OWN_ADMIN", Conflict,
        "You cannot remove your own admin role or deactivate yourself.", "ไม่สามารถถอดสิทธิ์ผู้ดูแลหรือปิดบัญชีของตัวเองได้");
    public static readonly ErrorDefinition OwnerOnlyDef = new("OWNER_ONLY", StatusCodes.Status403Forbidden,
        "Only the owner gives or takes the OWNER and ADMIN roles, or changes an owner's account.", "เฉพาะเจ้าของระบบที่ให้หรือถอดบทบาท OWNER และ ADMIN หรือแก้บัญชีของเจ้าของได้");
    public static readonly ErrorDefinition OwnPasswordDef = new("OWN_PASSWORD", Conflict,
        "Change your own password with your current one (PUT /auth/me/password).", "เปลี่ยนรหัสผ่านของตัวเองด้วยรหัสผ่านปัจจุบัน");

    // Keep retired feature errors out of the public error-code catalog.
    private static readonly Lazy<IReadOnlyList<ErrorDefinition>> Catalog = new(CreateCatalog);

    private static IReadOnlyList<ErrorDefinition> CreateCatalog() =>
    [
        .. CommonErrors.DefinedIn(typeof(CommonErrors)),
        InvalidCredentialsDef, AccountLockedDef, RefreshTokenInvalidDef, PasswordIncorrectDef,
        UsernameInvalidDef, PhoneInvalidDef, UsernameTakenDef, PhoneTakenDef, EmailTakenDef,
        RolesRequiredDef, CannotChangeOwnAdminDef, OwnerOnlyDef, OwnPasswordDef,
        VenueNotAssignedDef, VenueClosedDef, VenueHasOpenBookingsDef, LastOpenVenueDef,
        CodeAlreadyExistsDef, InvalidParentFieldDef, SurfaceNotForSportDef, FieldSportMismatchDef,
        FieldHasFutureBookingsDef, OpeningHoursInvalidDef, PriceRuleInvalidDef, HolidayExistsDef,
        SlotNotAlignedDef, BookingTooShortDef, OutsideOpeningHoursDef, BookingInPastDef,
        BookingTooFarAheadDef, NoPriceRuleDef, SlotUnavailableDef, InvalidStatusTransitionDef,
        CancellationNotAllowedDef, CancelReasonNotAllowedDef, PayAtVenueStaffOnlyDef, PayAtVenueLimitDef,
        RescheduleNotAllowedDef, RescheduleOtherVenueDef, CheckInCodeInvalidDef, CheckInTooEarlyDef,
        CheckInTooLateDef, NoShowTooEarlyDef, ReportRangeInvalidDef, CalendarRangeInvalidDef, BlockTooLongDef,
        LogoInvalidDef, BrandColorInvalidDef,
        NothingToPayDef, PaymentNotAcceptedDef, AmountExceedsBalanceDef, PaymentNotRefundableDef,
        RefundExceedsPaymentDef, RefundNotCompletableDef, RefundSelfCompletionDef,
        IdempotencyKeyInvalidDef, IdempotencyKeyReusedDef, IdempotencyInProgressDef
    ];
    public static IReadOnlyList<ErrorDefinition> All => Catalog.Value;

    // ------------------------------------------------------- venues and fields
    // Branches (A65): staff work at the venues given to them.
    public static readonly ErrorDefinition VenueNotAssignedDef = new("VENUE_NOT_ASSIGNED", StatusCodes.Status403Forbidden,
        "You don't work at this venue: ask the owner to add it to your account.", "คุณไม่ได้ทำงานที่สาขานี้ ขอให้เจ้าของเพิ่มสาขานี้ให้บัญชีของคุณ");
    // A closed branch (A68) takes nothing new; it closes only when nothing is still to come.
    public static readonly ErrorDefinition VenueClosedDef = new("VENUE_CLOSED", Conflict,
        "This venue is closed.", "สาขานี้ปิดแล้ว");
    public static readonly ErrorDefinition VenueHasOpenItemsDef = new("VENUE_HAS_OPEN_ITEMS", Conflict,
        "The venue still has {bookings} bookings, {recurring} recurring bookings, {editions} competition editions and {classes} academy classes to come: finish or cancel them first.",
        "สาขานี้ยังมีการจอง {bookings} รายการ จองประจำ {recurring} รายการ รายการแข่ง {editions} รายการ และคลาส {classes} คลาสที่ยังไม่จบ ต้องจบหรือยกเลิกก่อน");
    public static readonly ErrorDefinition VenueHasOpenBookingsDef = new("VENUE_HAS_OPEN_BOOKINGS", Conflict,
        "The venue still has {count} upcoming bookings. Complete or cancel them before closing.",
        "สถานที่ยังมีการจองล่วงหน้า {count} รายการ ให้เสร็จสิ้นหรือยกเลิกก่อนปิด");
    public static readonly ErrorDefinition LastOpenVenueDef = new("LAST_OPEN_VENUE", Conflict,
        "This is the only open venue: open or create another first.", "สาขานี้เป็นสาขาเดียวที่เปิดอยู่ ต้องเปิดหรือสร้างสาขาอื่นก่อน");
    // Turned off at the venue or for the whole system (A63): new things only.
    // Full tax invoices (A64): one error each, so staff at the counter read why not.
    public static readonly ErrorDefinition TaxInvoiceIssuedDef = new("TAX_INVOICE_ALREADY_ISSUED", Conflict,
        "This receipt already has its tax invoice {documentNo}.", "ใบเสร็จนี้ออกใบกำกับภาษีแล้ว เลขที่ {documentNo}");
    public static readonly ErrorDefinition TaxInvoiceNotVatDef = new("TAX_INVOICE_NOT_VAT", Conflict,
        "The venue wasn't VAT registered when this was paid, so there is no tax invoice to issue.",
        "ตอนชำระเงินรายการนี้ สนามยังไม่ได้จด VAT จึงออกใบกำกับภาษีไม่ได้");
    public static readonly ErrorDefinition TaxInvoiceRefundedDef = new("TAX_INVOICE_REFUNDED", Conflict,
        "Money of this payment was refunded: a tax invoice is issued before any refund.", "รายการนี้มีการคืนเงินแล้ว ใบกำกับภาษีต้องออกก่อนคืนเงิน");
    public static readonly ErrorDefinition TaxInvoiceMonthClosedDef = new("TAX_INVOICE_MONTH_CLOSED", Conflict,
        "A tax invoice is issued in the month the money was paid ({month}).", "ใบกำกับภาษีออกได้ภายในเดือนที่ชำระเงิน ({month}) เท่านั้น");
    public static readonly ErrorDefinition FeatureDisabledDef = new("FEATURE_DISABLED", Conflict,
        "{feature} is turned off at this venue.", "สถานที่นี้ปิดใช้ {feature} อยู่");
    public static readonly ErrorDefinition SportDisabledDef = new("SPORT_DISABLED", Conflict,
        "{sport} is turned off at this venue.", "สถานที่นี้ปิดกีฬา {sport} อยู่");
    public static readonly ErrorDefinition CodeAlreadyExistsDef = new("CODE_ALREADY_EXISTS", Conflict,
        "Code {code} already exists.", "รหัส {code} มีอยู่แล้ว");
    public static readonly ErrorDefinition InvalidParentFieldDef = new("INVALID_PARENT_FIELD", BadRequest,
        "The parent field must be another active field of the same venue, not one inside this field.",
        "สนามแม่ต้องเป็นสนามอื่นที่เปิดใช้งานในสถานที่เดียวกัน และไม่ใช่สนามที่อยู่ข้างในสนามนี้");
    public static readonly ErrorDefinition SurfaceNotForSportDef = new("SURFACE_NOT_FOR_SPORT", BadRequest,
        "A {fieldType} field can't have a {surface} surface.", "สนามประเภท {fieldType} ใช้พื้นผิว {surface} ไม่ได้");
    public static readonly ErrorDefinition FieldSportMismatchDef = new("FIELD_SPORT_MISMATCH", BadRequest,
        "A field inside another must be for the same sport.", "สนามที่อยู่ในสนามอื่นต้องเป็นกีฬาเดียวกัน");
    public static readonly ErrorDefinition FieldHasFutureBookingsDef = new("FIELD_HAS_FUTURE_BOOKINGS", Conflict,
        "The field has {count} upcoming bookings. Cancel or move them first.", "สนามนี้มีการจองล่วงหน้า {count} รายการ ให้ยกเลิกหรือย้ายก่อน");
    public static readonly ErrorDefinition OpeningHoursInvalidDef = new("OPENING_HOURS_INVALID", BadRequest,
        "Give each day of the week once, on :00 or :30, closing after it opens (00:00 = midnight).",
        "ใส่ทุกวันวันละหนึ่งครั้ง เวลาลงที่ :00 หรือ :30 และเวลาปิดต้องหลังเวลาเปิด (00:00 = เที่ยงคืน)");
    public static readonly ErrorDefinition PriceRuleInvalidDef = new("PRICE_RULE_INVALID", BadRequest,
        "Times must be on :00 or :30, the end after the start (00:00 = midnight), and effectiveTo not before effectiveFrom.",
        "เวลาต้องลงที่ :00 หรือ :30 เวลาจบต้องหลังเวลาเริ่ม (00:00 = เที่ยงคืน) และ effectiveTo ต้องไม่ก่อน effectiveFrom");
    public static readonly ErrorDefinition HolidayExistsDef = new("HOLIDAY_EXISTS", Conflict,
        "{date} is already a holiday.", "วันที่ {date} เป็นวันหยุดอยู่แล้ว");

    // ---------------------------------------------------------------- booking
    public static readonly ErrorDefinition SlotNotAlignedDef = new("SLOT_NOT_ALIGNED", BadRequest,
        "Times must start and end on :00 or :30.", "เวลาต้องเริ่มและจบที่ :00 หรือ :30");
    public static readonly ErrorDefinition BookingTooShortDef = new("BOOKING_TOO_SHORT", BadRequest,
        "Bookings must be at least {minutes} minutes.", "ต้องจองอย่างน้อย {minutes} นาที");
    public static readonly ErrorDefinition OutsideOpeningHoursDef = new("OUTSIDE_OPENING_HOURS", BadRequest,
        "The field is closed at that time.", "สนามปิดในช่วงเวลานั้น");
    public static readonly ErrorDefinition BookingInPastDef = new("BOOKING_IN_PAST", BadRequest,
        "That time has already passed.", "เวลานั้นผ่านไปแล้ว");
    public static readonly ErrorDefinition BookingTooFarAheadDef = new("BOOKING_TOO_FAR_AHEAD", BadRequest,
        "Bookings open {days} days ahead.", "จองล่วงหน้าได้ไม่เกิน {days} วัน");
    public static readonly ErrorDefinition NoPriceRuleDef = new("NO_PRICE_RULE", StatusCodes.Status422UnprocessableEntity,
        "No price is set for {time}.", "ยังไม่ได้ตั้งราคาสำหรับเวลา {time}");
    public static readonly ErrorDefinition SlotUnavailableDef = new("SLOT_UNAVAILABLE", Conflict,
        "The selected time is no longer available.", "ช่วงเวลานี้ไม่ว่างแล้ว");
    public static readonly ErrorDefinition InvalidStatusTransitionDef = new("INVALID_STATUS_TRANSITION", Conflict,
        "A {status} booking cannot become {target}.", "การจองสถานะ {status} เปลี่ยนเป็น {target} ไม่ได้");
    public static readonly ErrorDefinition CancellationNotAllowedDef = new("CANCELLATION_NOT_ALLOWED", Conflict,
        "This booking can no longer be cancelled.", "ยกเลิกการจองนี้ไม่ได้แล้ว");
    public static readonly ErrorDefinition CancelReasonNotAllowedDef = new("CANCEL_REASON_NOT_ALLOWED", StatusCodes.Status403Forbidden,
        "Only staff can cancel for {reason}.", "เหตุผล {reason} ใช้ได้เฉพาะพนักงาน");
    public static readonly ErrorDefinition PayAtVenueStaffOnlyDef = new("PAY_AT_VENUE_STAFF_ONLY", StatusCodes.Status403Forbidden,
        "Only staff can book to be paid at the venue.", "การจ่ายหน้าสนามจองได้เฉพาะพนักงาน");
    public static readonly ErrorDefinition PayAtVenueLimitDef = new("PAY_AT_VENUE_LIMIT", Conflict,
        "You have {limit} booking(s) to pay at the venue still to come: pay this one online, or book again after playing.",
        "คุณมีการจองจ่ายที่สนามที่ยังไม่ถึงเวลาครบ {limit} รายการแล้ว: จ่ายออนไลน์ หรือจองใหม่หลังเล่นแล้ว");
    public static readonly ErrorDefinition TooManyHoldsDef = new("TOO_MANY_HOLDS", Conflict,
        "You have {limit} booking(s) waiting for payment here: pay or cancel one of them first.",
        "คุณมีการจองที่รอจ่ายเงินที่สนามนี้ครบ {limit} รายการแล้ว: จ่ายหรือยกเลิกรายการเดิมก่อน");
    public static readonly ErrorDefinition RescheduleNotAllowedDef = new("RESCHEDULE_NOT_ALLOWED", Conflict,
        "This booking can't be moved: only a confirmed booking can, before it starts, when the cancellation policy allows it.",
        "เลื่อนการจองนี้ไม่ได้: เลื่อนได้เฉพาะการจองที่ยืนยันแล้ว ก่อนเวลาเริ่ม และเมื่อนโยบายการยกเลิกอนุญาต");
    public static readonly ErrorDefinition RescheduleShortPaidDef = new("RESCHEDULE_SHORT_PAID", Conflict,
        "The new time needs {amount} baht more than you have paid: ask the venue to move this booking.",
        "เวลาใหม่ต้องจ่ายเพิ่มอีก {amount} บาท: ติดต่อสนามเพื่อเลื่อนการจองนี้");
    public static readonly ErrorDefinition RescheduleOtherVenueDef = new("RESCHEDULE_OTHER_VENUE", BadRequest,
        "A booking can only move to a field of the same venue.", "เลื่อนได้เฉพาะไปสนามในสถานที่เดียวกัน");
    public static readonly ErrorDefinition CheckInCodeInvalidDef = new("CHECK_IN_CODE_INVALID", StatusCodes.Status404NotFound,
        "This QR code is not valid.", "QR นี้ไม่ถูกต้อง");
    public static readonly ErrorDefinition CheckInTooEarlyDef = new("CHECK_IN_TOO_EARLY", Conflict,
        "Check-in opens {minutes} minutes before the start.", "เช็คอินได้ก่อนเริ่ม {minutes} นาที");
    public static readonly ErrorDefinition CheckInTooLateDef = new("CHECK_IN_TOO_LATE", Conflict,
        "This booking has ended.", "การจองนี้จบไปแล้ว");
    public static readonly ErrorDefinition NoShowTooEarlyDef = new("NO_SHOW_TOO_EARLY", Conflict,
        "A no-show can be recorded once the booking has started.", "บันทึกว่าไม่มาได้เมื่อถึงเวลาเริ่มแล้ว");

    // ------------------------------------------------------- recurring bookings
    public static readonly ErrorDefinition RecurringInvalidDef = new("RECURRING_INVALID", BadRequest,
        "Give a day of the week (0 = Sunday), a start on :00 or :30, a length in 30 minutes that ends by midnight, a start date from today and an end date not before it.",
        "ระบุวันในสัปดาห์ (0 = อาทิตย์) เวลาเริ่มที่ :00 หรือ :30 ความยาวทีละ 30 นาทีที่จบไม่เกินเที่ยงคืน วันเริ่มตั้งแต่วันนี้ และวันสิ้นสุดไม่ก่อนวันเริ่ม");
    public static readonly ErrorDefinition RecurringStatusInvalidDef = new("RECURRING_STATUS_INVALID", Conflict,
        "A {status} recurring booking cannot become {target}.", "การจองประจำสถานะ {status} เปลี่ยนเป็น {target} ไม่ได้");

    // -------------------------------------------------- promo codes, memberships
    public static readonly ErrorDefinition PromoCodeWrongTimeDef = new("PROMO_CODE_WRONG_TIME", StatusCodes.Status422UnprocessableEntity,
        "Promo code {code} is only for some days and hours of play: not this time.", "โค้ด {code} ใช้ได้เฉพาะบางวันและเวลาเล่น: ใช้กับเวลานี้ไม่ได้");
    public static readonly ErrorDefinition PromoCodeInvalidDef = new("PROMO_CODE_INVALID", StatusCodes.Status422UnprocessableEntity,
        "Promo code {code} can't be used ({reason}).", "ใช้โค้ด {code} ไม่ได้ ({reason})");
    public static readonly ErrorDefinition DiscountRuleInvalidDef = new("DISCOUNT_RULE_INVALID", BadRequest,
        "A percent is above 0 and at most 100 (only it can have maxDiscount), an amount above 0, and the last date not before the first.",
        "ร้อยละต้องมากกว่า 0 และไม่เกิน 100 (ใส่ maxDiscount ได้เฉพาะแบบร้อยละ) จำนวนเงินต้องมากกว่า 0 และวันสุดท้ายต้องไม่ก่อนวันแรก");
    public static readonly ErrorDefinition MembershipOverlapDef = new("MEMBERSHIP_OVERLAP", Conflict,
        "The customer already has a membership of this venue from {validFrom} to {validTo}.",
        "ลูกค้ามีสมาชิกภาพของสถานที่นี้อยู่แล้ว ตั้งแต่ {validFrom} ถึง {validTo}");

    // ----------------------------------------------- competitions, registrations
    public static readonly ErrorDefinition EditionStatusInvalidDef = new("EDITION_STATUS_INVALID", Conflict,
        "A {status} edition cannot become {target}.", "รายการสถานะ {status} เปลี่ยนเป็น {target} ไม่ได้");
    public static readonly ErrorDefinition EditionLockedDef = new("EDITION_LOCKED", Conflict,
        "A {status} edition can't be changed.", "รายการสถานะ {status} แก้ไขไม่ได้");
    public static readonly ErrorDefinition EditionRulesInvalidDef = new("EDITION_RULES_INVALID", BadRequest,
        "Rules: a win more than a draw, a draw not less than a loss, a loss not below 0; tiebreakers start with POINTS, each once; walkover score, yellow cards for a ban and red card matches above 0.",
        "กติกา: แต้มชนะมากกว่าเสมอ เสมอไม่น้อยกว่าแพ้ แพ้ไม่ติดลบ; เกณฑ์อันดับเริ่มที่ POINTS ไม่ซ้ำ; สกอร์ walkover จำนวนใบเหลืองที่แบน และจำนวนนัดที่แบนเมื่อได้ใบแดง ต้องมากกว่า 0");
    public static readonly ErrorDefinition RegistrationNotAllowedDef = new("REGISTRATION_NOT_ALLOWED", Conflict,
        "Registration is not possible ({reason}).", "สมัครไม่ได้ ({reason})");
    public static readonly ErrorDefinition TeamAlreadyRegisteredDef = new("TEAM_ALREADY_REGISTERED", Conflict,
        "This team is already registered in this edition.", "ทีมนี้สมัครรายการนี้แล้ว");
    public static readonly ErrorDefinition RegistrationStatusInvalidDef = new("REGISTRATION_STATUS_INVALID", Conflict,
        "A {status} registration cannot become {target}.", "การสมัครสถานะ {status} เปลี่ยนเป็น {target} ไม่ได้");
    public static readonly ErrorDefinition ApprovalNotAllowedDef = new("APPROVAL_NOT_ALLOWED", Conflict,
        "The registration can't be approved yet ({reason}).", "ยังอนุมัติการสมัครไม่ได้ ({reason})");
    public static readonly ErrorDefinition RosterInvalidDef = new("ROSTER_INVALID", BadRequest,
        "Check the roster ({reason}).", "ตรวจรายชื่อผู้เล่นอีกครั้ง ({reason})");
    public static readonly ErrorDefinition RosterLockedDef = new("ROSTER_LOCKED", Conflict,
        "The roster can't change any more.", "แก้รายชื่อผู้เล่นไม่ได้แล้ว");
    public static readonly ErrorDefinition PlayerInOtherTeamDef = new("PLAYER_IN_OTHER_TEAM", Conflict,
        "{player} is already on another team in this edition.", "{player} อยู่ทีมอื่นในรายการนี้แล้ว");
    public static readonly ErrorDefinition InviteInvalidDef = new("INVITE_INVALID", StatusCodes.Status404NotFound,
        "This invite code is wrong, used or out of date. Ask your captain for a new one.", "รหัสเชิญไม่ถูกต้อง ใช้ไปแล้ว หรือหมดอายุ ขอรหัสใหม่จากกัปตัน");
    public static readonly ErrorDefinition AlreadyAPlayerDef = new("ALREADY_A_PLAYER", Conflict,
        "Your account is already the player {name}.", "บัญชีของคุณผูกกับผู้เล่น {name} อยู่แล้ว");
    public static readonly ErrorDefinition PlayerAlreadyLinkedDef = new("PLAYER_ALREADY_LINKED", Conflict,
        "This player is already linked to an account.", "ผู้เล่นคนนี้ผูกกับบัญชีแล้ว");

    // ------------------------------------------------------ stages and matches
    public static readonly ErrorDefinition DrawNotAllowedDef = new("DRAW_NOT_ALLOWED", Conflict,
        "Teams are drawn once registration has closed and before the matches are made (edition {status}, stage {stageStatus}).",
        "จับสลากได้หลังปิดรับสมัครและก่อนสร้างโปรแกรม (รายการ {status} รอบ {stageStatus})");
    public static readonly ErrorDefinition DrawInvalidDef = new("DRAW_INVALID", BadRequest,
        "The draw is not valid ({reason}).", "การจับสลากไม่ถูกต้อง ({reason})");
    public static readonly ErrorDefinition StageStatusInvalidDef = new("STAGE_STATUS_INVALID", Conflict,
        "The stage is {status}: it can't be {action}.", "รอบนี้สถานะ {status} จึง{action}ไม่ได้");
    public static readonly ErrorDefinition SportHasNoCompetitionsDef = new("SPORT_HAS_NO_COMPETITIONS", BadRequest,
        "Competitions on {fieldType} fields aren't supported yet.", "ยังจัดการแข่งขันบนสนามประเภท {fieldType} ไม่ได้");
    public static readonly ErrorDefinition FieldTypeMismatchDef = new("FIELD_TYPE_MISMATCH", BadRequest,
        "This edition is played on {fieldType} fields.", "รายการนี้แข่งบนสนามประเภท {fieldType}");
    public static readonly ErrorDefinition MatchStatusInvalidDef = new("MATCH_STATUS_INVALID", Conflict,
        "A {status} match can't be {action}.", "นัดสถานะ {status} {action}ไม่ได้");

    // ----------------------------------------------------------------- results
    public static readonly ErrorDefinition ResultInvalidDef = new("RESULT_INVALID", BadRequest,
        "The result is not valid ({reason}).", "ผลการแข่งไม่ถูกต้อง ({reason})");
    // The sets of a result (A62): one error each, so whoever enters them reads what to fix.
    public static readonly ErrorDefinition SetsRequiredDef = new("SETS_REQUIRED", BadRequest,
        "Enter the score of each set played.", "กรอกคะแนนของแต่ละเซ็ตที่แข่ง");
    public static readonly ErrorDefinition TooManySetsDef = new("TOO_MANY_SETS", BadRequest,
        "This match is best of {bestOf}: enter at most {bestOf} sets.", "นัดนี้แข่ง {bestOf} เซ็ต กรอกได้ไม่เกิน {bestOf} เซ็ต");
    public static readonly ErrorDefinition SetNotFinishedDef = new("SET_NOT_FINISHED", BadRequest,
        "Set {set} can't end {score} under the rules: check its score.", "เซ็ต {set} จบที่ {score} ไม่ได้ตามกติกา ตรวจคะแนนเซ็ตนี้อีกครั้ง");
    public static readonly ErrorDefinition SetAfterWinnerDef = new("SET_AFTER_WINNER", BadRequest,
        "The match was already won before set {set}: leave set {set} and the sets after it empty.",
        "มีผู้ชนะแล้วก่อนเซ็ต {set} เว้นเซ็ต {set} และเซ็ตหลังจากนั้นให้ว่าง");
    public static readonly ErrorDefinition SetsNoWinnerDef = new("SETS_NO_WINNER", BadRequest,
        "Nobody has won yet ({sets} in sets): enter every set played.", "ยังไม่มีผู้ชนะ (เซ็ต {sets}) กรอกให้ครบทุกเซ็ตที่แข่ง");
    public static readonly ErrorDefinition TiebreakNotAllowedDef = new("TIEBREAK_NOT_ALLOWED", BadRequest,
        "Set {set} ({score}) wasn't decided by a tiebreak: leave its tiebreak empty.", "เซ็ต {set} ({score}) ไม่ได้ตัดสินด้วย tiebreak เว้นช่อง tiebreak ให้ว่าง");
    public static readonly ErrorDefinition TiebreakRequiredDef = new("TIEBREAK_REQUIRED", BadRequest,
        "Set {set} ended {score}: enter its tiebreak points.", "เซ็ต {set} จบ {score} กรอกแต้ม tiebreak ด้วย");
    public static readonly ErrorDefinition TiebreakInvalidDef = new("TIEBREAK_INVALID", BadRequest,
        "The tiebreak of set {set} can't end {tiebreak}: it is won by two points, by the side that won the set.",
        "tiebreak ของเซ็ต {set} จบที่ {tiebreak} ไม่ได้ ต้องชนะห่าง 2 แต้ม และเป็นฝั่งที่ชนะเซ็ต");
    public static readonly ErrorDefinition MatchTiebreakRequiredDef = new("MATCH_TIEBREAK_REQUIRED", BadRequest,
        "Set {set} is a match tiebreak: enter its points as the tiebreak.", "เซ็ต {set} เป็น super tiebreak กรอกแต้มในช่อง tiebreak");
    public static readonly ErrorDefinition SportHasNoMatchEventsDef = new("SPORT_HAS_NO_MATCH_EVENTS", BadRequest,
        "{sport} matches have no goals, cards or bans: record the sets as the result.", "นัด {sport} ไม่มีประตู ใบเหลือง/แดง หรือการแบน: บันทึกผลเป็นเซ็ต");
    public static readonly ErrorDefinition ReasonRequiredDef = new("REASON_REQUIRED", BadRequest,
        "A result already recorded is changed only with a reason.", "แก้ผลที่บันทึกแล้วต้องระบุเหตุผล");
    public static readonly ErrorDefinition PlayerSuspendedDef = new("PLAYER_SUSPENDED", Conflict,
        "{player} is suspended for this match.", "{player} ถูกแบนในนัดนี้");
    public static readonly ErrorDefinition LineupInvalidDef = new("LINEUP_INVALID", BadRequest,
        "The lineup is not valid ({reason}).", "รายชื่อลงสนามไม่ถูกต้อง ({reason})");
    public static readonly ErrorDefinition SuspensionInvalidDef = new("SUSPENSION_INVALID", BadRequest,
        "The suspension is not valid ({reason}).", "การแบนไม่ถูกต้อง ({reason})");
    public static readonly ErrorDefinition SuspensionRevokedDef = new("SUSPENSION_REVOKED", Conflict,
        "The suspension is already revoked.", "การแบนนี้ถูกยกเลิกแล้ว");

    // --------------------------------------------------------------- knockouts
    public static readonly ErrorDefinition BracketInvalidDef = new("BRACKET_INVALID", BadRequest,
        "The bracket is not valid ({reason}).", "สายการแข่งไม่ถูกต้อง ({reason})");
    public static readonly ErrorDefinition AutoScheduleInvalidDef = new("AUTO_SCHEDULE_INVALID", BadRequest,
        "Give dates from today, at most {days} days, a start and end on :00 or :30 with the end after the start, a match length in 30 minutes, and days of the week 0-6.",
        "ระบุวันตั้งแต่วันนี้ ไม่เกิน {days} วัน เวลาเริ่มและจบที่ :00 หรือ :30 โดยจบหลังเริ่ม ความยาวนัดทีละ 30 นาที และวันในสัปดาห์ 0-6");
    public static readonly ErrorDefinition LaterResultsAffectedDef = new("LATER_RESULTS_AFFECTED", Conflict,
        "This changes who plays in {matches}, which already have results. Send resetLaterResults: true to clear them.",
        "การแก้นี้เปลี่ยนทีมใน {matches} ที่บันทึกผลแล้ว ส่ง resetLaterResults: true เพื่อล้างผลเหล่านั้น");

    // ------------------------------------------------------------------ reports
    public static readonly ErrorDefinition ReportRangeInvalidDef = new("REPORT_RANGE_INVALID", BadRequest,
        "to must not be before from, and the range is at most {days} days.", "to ต้องไม่ก่อน from และช่วงยาวไม่เกิน {days} วัน");

    // ------------------------------------------------------- calendar, blocks
    public static readonly ErrorDefinition CalendarRangeInvalidDef = new("CALENDAR_RANGE_INVALID", BadRequest,
        "to must be after from, at most {days} days later.", "to ต้องอยู่หลัง from และห่างกันไม่เกิน {days} วัน");
    public static readonly ErrorDefinition BlockTooLongDef = new("BLOCK_TOO_LONG", BadRequest,
        "A block can be at most {days} days long.", "ปิดสนามได้ครั้งละไม่เกิน {days} วัน");

    // ----------------------------------------------------------------- academy
    public static readonly ErrorDefinition AcademyScheduleInvalidDef = new("ACADEMY_SCHEDULE_INVALID", BadRequest,
        "Give one or more days of the week (0 = Sunday), a start on :00 or :30, a length in 30 minutes that ends by midnight, a start date from today and an end date not before it.",
        "ระบุวันในสัปดาห์อย่างน้อยหนึ่งวัน (0 = อาทิตย์) เวลาเริ่มที่ :00 หรือ :30 ความยาวทีละ 30 นาทีที่จบไม่เกินเที่ยงคืน วันเริ่มตั้งแต่วันนี้ และวันสิ้นสุดไม่ก่อนวันเริ่ม");
    public static readonly ErrorDefinition CoachInvalidDef = new("COACH_INVALID", BadRequest,
        "The coach must be an active user with the role COACH.", "โค้ชต้องเป็นผู้ใช้ที่ใช้งานอยู่และมีบทบาท COACH");
    public static readonly ErrorDefinition EnrollNotAllowedDef = new("ENROLL_NOT_ALLOWED", Conflict,
        "The child can't join this class ({reason}).", "สมัครคลาสนี้ไม่ได้ ({reason})");
    public static readonly ErrorDefinition AlreadyEnrolledDef = new("ALREADY_ENROLLED", Conflict,
        "{name} is already in this class.", "{name} อยู่ในคลาสนี้แล้ว");
    public static readonly ErrorDefinition AttendanceInvalidDef = new("ATTENDANCE_INVALID", BadRequest,
        "The attendance is not valid ({reason}).", "การเช็คชื่อไม่ถูกต้อง ({reason})");

    public static readonly ErrorDefinition SponsorLinkInvalidDef = new("SPONSOR_LINK_INVALID", BadRequest,
        "The link must be a web address starting with http:// or https://.", "ลิงก์ต้องเป็นที่อยู่เว็บที่ขึ้นต้นด้วย http:// หรือ https://");
    public static readonly ErrorDefinition LogoInvalidDef = new("LOGO_INVALID", BadRequest,
        "The logo must be a PNG, JPEG or WebP image of at most {maxKb} KB.", "โลโก้ต้องเป็นรูป PNG, JPEG หรือ WebP ขนาดไม่เกิน {maxKb} KB");
    public static readonly ErrorDefinition BrandColorInvalidDef = new("BRAND_COLOR_INVALID", BadRequest,
        "The colour must be #RRGGBB and dark enough for white text on it (contrast at least {minContrast}:1).",
        "สีต้องเป็น #RRGGBB และเข้มพอให้อ่านตัวหนังสือสีขาวบนสีนั้นได้ (contrast อย่างน้อย {minContrast}:1)");
    public static readonly ErrorDefinition TaxIdInvalidDef = new("TAX_ID_INVALID", BadRequest,
        "The taxpayer id must be 13 digits with a correct check digit; a VAT registered venue must have one.",
        "เลขประจำตัวผู้เสียภาษีต้องเป็นตัวเลข 13 หลักที่หลักสุดท้ายถูกต้อง และสนามที่จด VAT ต้องมีเลขนี้");
    public static readonly ErrorDefinition DocumentQueryInvalidDef = new("DOCUMENT_QUERY_INVALID", BadRequest,
        "Give exactly one of bookingId, registrationId and academyInvoiceId.",
        "ระบุอย่างใดอย่างหนึ่งเท่านั้น: bookingId, registrationId หรือ academyInvoiceId");
    public static readonly ErrorDefinition SponsorLimitDef = new("SPONSOR_LIMIT", Conflict,
        "There can be at most {limit} sponsors here.", "มีสปอนเซอร์ได้ไม่เกิน {limit} รายในที่นี้");
    public static readonly ErrorDefinition SponsorHiddenDef = new("SPONSOR_HIDDEN", Conflict,
        "The venue has hidden this sponsor: only its staff can show it again or delete it.",
        "สนามซ่อนสปอนเซอร์นี้ไว้: เฉพาะพนักงานของสนามที่แสดงอีกครั้งหรือลบได้");

    // ---------------------------------------------------------------- payments
    public static readonly ErrorDefinition HoldExpiredDef = new("HOLD_EXPIRED", Conflict,
        "The time to pay for this booking has run out. Book again.", "หมดเวลาชำระเงินของการจองนี้แล้ว กรุณาจองใหม่");
    // A73: open games.
    public static readonly ErrorDefinition OpenGameNotConfirmedDef = new("OPEN_GAME_NOT_CONFIRMED", Conflict,
        "Only a confirmed booking can be opened to others.", "เปิดให้คนอื่นร่วมได้เฉพาะการจองที่ยืนยันแล้ว");
    public static readonly ErrorDefinition OpenGameStartedDef = new("OPEN_GAME_STARTED", Conflict,
        "The game has started.", "ถึงเวลาเล่นแล้ว");
    public static readonly ErrorDefinition OpenGameClosedDef = new("OPEN_GAME_CLOSED", Conflict,
        "The organiser closed this game to new players.", "ผู้จัดปิดรับคนร่วมแล้ว");
    public static readonly ErrorDefinition OpenGameFullDef = new("OPEN_GAME_FULL", Conflict,
        "Every place is taken.", "ที่เต็มแล้ว");
    public static readonly ErrorDefinition OpenGameAlreadyOpenDef = new("OPEN_GAME_ALREADY_OPEN", Conflict,
        "This booking is already open to others: change it instead.", "การจองนี้เปิดให้ร่วมอยู่แล้ว ให้แก้แทน");
    public static readonly ErrorDefinition OpenGameInvalidDef = new("OPEN_GAME_INVALID", BadRequest,
        "Players: 1 to {maxSpots} places (an opponent: one), each at least 1 baht, together no more than the {balance} left to pay, and no fewer places than have joined.",
        "หาคนร่วม 1 ถึง {maxSpots} ที่ (หาทีมคู่แข่ง 1 ที่) ที่ละอย่างน้อย 1 บาท รวมกันไม่เกินยอดที่ยังต้องจ่าย {balance} บาท และไม่น้อยกว่าจำนวนคนที่ร่วมแล้ว");
    public static readonly ErrorDefinition OpenGameOwnDef = new("OPEN_GAME_OWN", Conflict,
        "This is your own booking.", "นี่คือการจองของคุณเอง");
    public static readonly ErrorDefinition OpenGameAlreadyJoinedDef = new("OPEN_GAME_ALREADY_JOINED", Conflict,
        "You already have a place in this game.", "คุณได้ที่ในเกมนี้แล้ว");
    public static readonly ErrorDefinition OpenGameRemovedDef = new("OPEN_GAME_REMOVED", Conflict,
        "The organiser took you off this game.", "ผู้จัดเอาคุณออกจากเกมนี้แล้ว");

    // A72: waiting for a taken time.
    public static readonly ErrorDefinition WaitlistTimeFreeDef = new("WAITLIST_TIME_FREE", Conflict,
        "{field} is free at that time: book it now instead of waiting.", "สนาม {field} ว่างเวลานั้นอยู่แล้ว จองได้เลยไม่ต้องรอ");
    public static readonly ErrorDefinition WaitlistLimitDef = new("WAITLIST_LIMIT", Conflict,
        "You can wait for at most {limit} times at a venue at once.", "รอคิวได้ไม่เกิน {limit} รายการต่อสาขาในเวลาเดียวกัน");
    public static readonly ErrorDefinition WaitlistAlreadyDef = new("WAITLIST_ALREADY", Conflict,
        "You are already waiting for this time.", "คุณรอเวลานี้อยู่แล้ว");
    public static readonly ErrorDefinition WaitlistClosedDef = new("WAITLIST_CLOSED", Conflict,
        "This wait is over ({status}).", "รายการรอนี้จบแล้ว ({status})");

    // A70: friends sharing a booking.
    public static readonly ErrorDefinition SplitNotConfirmedDef = new("SPLIT_NOT_CONFIRMED", Conflict,
        "Friends can share a booking only once it is confirmed.", "หารค่าสนามได้เมื่อการจองยืนยันแล้วเท่านั้น");
    public static readonly ErrorDefinition SplitStartedDef = new("SPLIT_STARTED", Conflict,
        "The booking has started: shares are paid before it starts.", "ถึงเวลาเล่นแล้ว ต้องจ่ายส่วนของตัวเองก่อนเวลาเริ่ม");
    public static readonly ErrorDefinition SplitPaidUpDef = new("SPLIT_PAID_UP", Conflict,
        "The booking is paid in full: nothing is left to share.", "การจองนี้จ่ายครบแล้ว ไม่มียอดให้หาร");
    public static readonly ErrorDefinition SplitClosedDef = new("SPLIT_CLOSED", Conflict,
        "The customer closed this link.", "ผู้จองปิดลิงก์นี้แล้ว");
    public static readonly ErrorDefinition SplitAlreadyOpenDef = new("SPLIT_ALREADY_OPEN", Conflict,
        "This booking already has a link to share it: change its shares instead.", "การจองนี้มีลิงก์หารอยู่แล้ว ให้แก้จำนวนคนแทน");
    public static readonly ErrorDefinition SplitSharesInvalidDef = new("SPLIT_SHARES_INVALID", BadRequest,
        "Split in {min} to {max} shares.", "หารได้ {min} ถึง {max} คน");
    public static readonly ErrorDefinition NothingToPayDef = new("NOTHING_TO_PAY", Conflict,
        "Nothing is owed on this booking.", "การจองนี้ไม่มียอดที่ต้องชำระ");
    public static readonly ErrorDefinition PaymentNotAcceptedDef = new("PAYMENT_NOT_ACCEPTED", Conflict,
        "A {method} payment can't be taken while it is {status}.", "รับชำระแบบ {method} ไม่ได้ในสถานะ {status}");
    public static readonly ErrorDefinition AmountExceedsBalanceDef = new("AMOUNT_EXCEEDS_BALANCE", BadRequest,
        "Only {balance} is still owed.", "ยอดคงค้างมีเพียง {balance}");
    public static readonly ErrorDefinition PaymentNotRefundableDef = new("PAYMENT_NOT_REFUNDABLE", Conflict,
        "A {status} payment cannot be refunded.", "การชำระเงินสถานะ {status} คืนเงินไม่ได้");
    public static readonly ErrorDefinition RefundExceedsPaymentDef = new("REFUND_EXCEEDS_PAYMENT", BadRequest,
        "At most {refundable} of this payment can still be refunded.", "คืนเงินจากรายการนี้ได้อีกไม่เกิน {refundable}");
    public static readonly ErrorDefinition RefundNotCompletableDef = new("REFUND_NOT_COMPLETABLE", Conflict,
        "Only a pending cash refund can be marked as handed back.", "บันทึกว่าคืนเงินแล้วได้เฉพาะการคืนเงินสดที่ยังรอคืน");
    public static readonly ErrorDefinition RefundSelfCompletionDef = new("REFUND_SELF_COMPLETION", StatusCodes.Status403Forbidden,
        "Someone else has to confirm the money was paid back: you asked for this refund.",
        "ต้องให้คนอื่นยืนยันว่าคืนเงินแล้ว เพราะคุณเป็นคนทำรายการคืนเงินนี้");
    public static readonly ErrorDefinition WebhookSignatureInvalidDef = new("WEBHOOK_SIGNATURE_INVALID", StatusCodes.Status401Unauthorized,
        "The callback's signature is not valid.", "ลายเซ็นของ callback ไม่ถูกต้อง");
    public static readonly ErrorDefinition WebhookPayloadInvalidDef = new("WEBHOOK_PAYLOAD_INVALID", BadRequest,
        "The callback's body could not be read.", "อ่านข้อมูลของ callback ไม่ได้");

    // ------------------------------------------------------------ safe retries
    public static readonly ErrorDefinition IdempotencyKeyInvalidDef = new("IDEMPOTENCY_KEY_INVALID", BadRequest,
        "Idempotency-Key must be 1-{maxLength} visible ASCII characters.", "Idempotency-Key ต้องเป็นอักขระ ASCII ที่มองเห็นได้ 1-{maxLength} ตัว");
    public static readonly ErrorDefinition IdempotencyKeyReusedDef = new("IDEMPOTENCY_KEY_REUSED", StatusCodes.Status422UnprocessableEntity,
        "Idempotency-Key {key} was already used for a different request.", "Idempotency-Key {key} ถูกใช้กับคำขออื่นไปแล้ว");
    public static readonly ErrorDefinition IdempotencyInProgressDef = new("IDEMPOTENCY_IN_PROGRESS", Conflict,
        "The first request with this Idempotency-Key is still running. Try again in a moment.",
        "คำขอแรกที่ใช้ Idempotency-Key นี้ยังทำงานอยู่ กรุณาลองใหม่อีกครู่");

    private static ApiException Create(ErrorDefinition definition, params (string Name, object? Value)[] args) =>
        CommonErrors.Create(definition, args);

    public static ApiException VenueNotAssigned() => Create(VenueNotAssignedDef);
    public static ApiException VenueClosed() => Create(VenueClosedDef);
    public static ApiException VenueHasOpenBookings(int count) => Create(VenueHasOpenBookingsDef, ("count", count));
    public static ApiException VenueHasOpenItems(int bookings, int recurring, int editions, int classes) =>
        Create(VenueHasOpenItemsDef, ("bookings", bookings), ("recurring", recurring), ("editions", editions), ("classes", classes));
    public static ApiException LastOpenVenue() => Create(LastOpenVenueDef);
    public static ApiException TaxInvoiceAlreadyIssued(string documentNo) => Create(TaxInvoiceIssuedDef, ("documentNo", documentNo));
    public static ApiException TaxInvoiceNotVat() => Create(TaxInvoiceNotVatDef);
    public static ApiException TaxInvoiceRefunded() => Create(TaxInvoiceRefundedDef);
    public static ApiException TaxInvoiceMonthClosed(string month) => Create(TaxInvoiceMonthClosedDef, ("month", month));
    public static ApiException FeatureDisabled(object feature) => Create(FeatureDisabledDef, ("feature", EnumName(feature)));
    public static ApiException SportDisabled(object sport) => Create(SportDisabledDef, ("sport", EnumName(sport)));
    public static ApiException InvalidCredentials() => Create(InvalidCredentialsDef);
    public static ApiException AccountLocked(int minutes) => Create(AccountLockedDef, ("minutes", minutes));
    public static ApiException RefreshTokenInvalid() => Create(RefreshTokenInvalidDef);
    public static ApiException PasswordIncorrect() => Create(PasswordIncorrectDef, ("field", "currentPassword"));
    public static ApiException UsernameInvalid() => Create(UsernameInvalidDef, ("field", "username"));
    public static ApiException PhoneInvalid(string value) => Create(PhoneInvalidDef, ("value", value), ("field", "phone"));
    public static ApiException UsernameTaken(string username) => Create(UsernameTakenDef, ("username", username), ("field", "username"));
    public static ApiException PhoneTaken() => Create(PhoneTakenDef, ("field", "phone"));
    public static ApiException EmailTaken() => Create(EmailTakenDef, ("field", "email"));
    public static ApiException RolesRequired() => Create(RolesRequiredDef, ("field", "roles"));
    public static ApiException CannotChangeOwnAdmin() => Create(CannotChangeOwnAdminDef);
    public static ApiException OwnerOnly() => Create(OwnerOnlyDef);
    public static ApiException OwnPassword() => Create(OwnPasswordDef);
    public static ApiException CodeAlreadyExists(string code) => Create(CodeAlreadyExistsDef, ("code", code), ("field", "code"));
    public static ApiException InvalidParentField() => Create(InvalidParentFieldDef, ("field", "parentFieldId"));
    public static ApiException SurfaceNotForSport(object fieldType, object surface) =>
        Create(SurfaceNotForSportDef, ("fieldType", EnumName(fieldType)), ("surface", EnumName(surface)), ("field", "surface"));
    public static ApiException FieldSportMismatch() => Create(FieldSportMismatchDef, ("field", "fieldType"));
    public static ApiException FieldHasFutureBookings(int count) => Create(FieldHasFutureBookingsDef, ("count", count));
    public static ApiException OpeningHoursInvalid() => Create(OpeningHoursInvalidDef, ("field", "days"));
    public static ApiException PriceRuleInvalid() => Create(PriceRuleInvalidDef);
    public static ApiException HolidayExists(DateOnly date) => Create(HolidayExistsDef, ("date", date.ToString("yyyy-MM-dd")), ("field", "date"));
    public static ApiException SlotNotAligned() => Create(SlotNotAlignedDef);
    public static ApiException BookingTooShort(int minutes) => Create(BookingTooShortDef, ("minutes", minutes));
    public static ApiException OutsideOpeningHours() => Create(OutsideOpeningHoursDef);
    public static ApiException BookingInPast() => Create(BookingInPastDef);
    public static ApiException BookingTooFarAhead(int days) => Create(BookingTooFarAheadDef, ("days", days));
    public static ApiException NoPriceRule(DateTime localTime) => Create(NoPriceRuleDef, ("time", localTime.ToString("yyyy-MM-dd HH:mm")));
    public static ApiException SlotUnavailable() => Create(SlotUnavailableDef);
    public static ApiException SlotUnavailable(object conflicts) => Create(SlotUnavailableDef, ("conflicts", conflicts));
    public static ApiException RecurringInvalid() => Create(RecurringInvalidDef);
    public static ApiException RecurringStatusInvalid(object status, object target) =>
        Create(RecurringStatusInvalidDef, ("status", EnumName(status)), ("target", EnumName(target)));
    public static ApiException PromoCodeWrongTime(string code) => Create(PromoCodeWrongTimeDef, ("code", code), ("field", "promoCode"));
    public static ApiException PromoCodeInvalid(string code, object reason) =>
        Create(PromoCodeInvalidDef, ("code", code), ("reason", EnumName(reason)), ("field", "promoCode"));
    public static ApiException DiscountRuleInvalid() => Create(DiscountRuleInvalidDef);
    public static ApiException MembershipOverlap(DateOnly from, DateOnly to) =>
        Create(MembershipOverlapDef, ("validFrom", from.ToString("yyyy-MM-dd")), ("validTo", to.ToString("yyyy-MM-dd")));
    public static ApiException EditionStatusInvalid(object status, object target) =>
        Create(EditionStatusInvalidDef, ("status", EnumName(status)), ("target", EnumName(target)));
    public static ApiException EditionLocked(object status) => Create(EditionLockedDef, ("status", EnumName(status)));
    public static ApiException EditionRulesInvalid() => Create(EditionRulesInvalidDef, ("field", "rules"));
    public static ApiException RegistrationNotAllowed(object reason) => Create(RegistrationNotAllowedDef, ("reason", EnumName(reason)));
    public static ApiException TeamAlreadyRegistered() => Create(TeamAlreadyRegisteredDef, ("field", "teamId"));
    public static ApiException RegistrationStatusInvalid(object status, object target) =>
        Create(RegistrationStatusInvalidDef, ("status", EnumName(status)), ("target", EnumName(target)));
    public static ApiException ApprovalNotAllowed(object reason) => Create(ApprovalNotAllowedDef, ("reason", EnumName(reason)));
    public static ApiException RosterInvalid(string reason) => Create(RosterInvalidDef, ("reason", reason), ("field", "players"));
    public static ApiException RosterLocked() => Create(RosterLockedDef);
    public static ApiException InviteInvalid() => Create(InviteInvalidDef, ("field", "code"));
    public static ApiException AlreadyAPlayer(string name) => Create(AlreadyAPlayerDef, ("name", name));
    public static ApiException PlayerAlreadyLinked() => Create(PlayerAlreadyLinkedDef);
    public static ApiException PlayerInOtherTeam(string player) => Create(PlayerInOtherTeamDef, ("player", player), ("field", "players"));
    public static ApiException DrawNotAllowed(object status, object stageStatus) =>
        Create(DrawNotAllowedDef, ("status", EnumName(status)), ("stageStatus", EnumName(stageStatus)));
    public static ApiException DrawInvalid(string reason) => Create(DrawInvalidDef, ("reason", reason));
    public static ApiException StageStatusInvalid(object status, string action) =>
        Create(StageStatusInvalidDef, ("status", EnumName(status)), ("action", action));
    public static ApiException SportHasNoCompetitions(object fieldType) => Create(SportHasNoCompetitionsDef, ("fieldType", EnumName(fieldType)), ("field", "fieldType"));
    public static ApiException FieldTypeMismatch(object fieldType) => Create(FieldTypeMismatchDef, ("fieldType", EnumName(fieldType)), ("field", "fieldId"));
    public static ApiException MatchStatusInvalid(object status, string action) =>
        Create(MatchStatusInvalidDef, ("status", EnumName(status)), ("action", action));
    public static ApiException ResultInvalid(string reason) => Create(ResultInvalidDef, ("reason", reason));
    public static ApiException SetsRequired() => Create(SetsRequiredDef, ("field", "sets"));
    public static ApiException TooManySets(int bestOf) => Create(TooManySetsDef, ("bestOf", bestOf), ("field", "sets"));
    public static ApiException SetNotFinished(int set, string score) => Create(SetNotFinishedDef, ("set", set), ("score", score), ("field", "sets"));
    public static ApiException SetAfterWinner(int set) => Create(SetAfterWinnerDef, ("set", set), ("field", "sets"));
    public static ApiException SetsNoWinner(string sets) => Create(SetsNoWinnerDef, ("sets", sets), ("field", "sets"));
    public static ApiException TiebreakNotAllowed(int set, string score) => Create(TiebreakNotAllowedDef, ("set", set), ("score", score), ("field", "sets"));
    public static ApiException TiebreakRequired(int set, string score) => Create(TiebreakRequiredDef, ("set", set), ("score", score), ("field", "sets"));
    public static ApiException TiebreakInvalid(int set, string tiebreak) => Create(TiebreakInvalidDef, ("set", set), ("tiebreak", tiebreak), ("field", "sets"));
    public static ApiException MatchTiebreakRequired(int set) => Create(MatchTiebreakRequiredDef, ("set", set), ("field", "sets"));
    public static ApiException SportHasNoMatchEvents(object sport) => Create(SportHasNoMatchEventsDef, ("sport", EnumName(sport)));
    public static ApiException ReasonRequired() => Create(ReasonRequiredDef, ("field", "reason"));
    public static ApiException PlayerSuspended(string player) => Create(PlayerSuspendedDef, ("player", player));
    public static ApiException LineupInvalid(string reason) => Create(LineupInvalidDef, ("reason", reason));
    public static ApiException SuspensionInvalid(string reason) => Create(SuspensionInvalidDef, ("reason", reason));
    public static ApiException SuspensionRevoked() => Create(SuspensionRevokedDef);
    public static ApiException BracketInvalid(string reason) => Create(BracketInvalidDef, ("reason", reason));
    public static ApiException AutoScheduleInvalid(int days) => Create(AutoScheduleInvalidDef, ("days", days));
    public static ApiException LaterResultsAffected(IReadOnlyList<string> matches) =>
        Create(LaterResultsAffectedDef, ("matches", string.Join(", ", matches)), ("field", "resetLaterResults"));
    public static ApiException AcademyScheduleInvalid() => Create(AcademyScheduleInvalidDef);
    public static ApiException CoachInvalid() => Create(CoachInvalidDef, ("field", "coachId"));
    public static ApiException EnrollNotAllowed(object reason) => Create(EnrollNotAllowedDef, ("reason", EnumName(reason)));
    public static ApiException AlreadyEnrolled(string name) => Create(AlreadyEnrolledDef, ("name", name), ("field", "studentId"));
    public static ApiException AttendanceInvalid(string reason) => Create(AttendanceInvalidDef, ("reason", reason));
    public static ApiException SponsorLinkInvalid() => Create(SponsorLinkInvalidDef, ("field", "linkUrl"));
    public static ApiException LogoInvalid(int maxKb) => Create(LogoInvalidDef, ("maxKb", maxKb), ("field", "file"));
    public static ApiException BrandColorInvalid(double minContrast) => Create(BrandColorInvalidDef, ("minContrast", minContrast), ("field", "brandColor"));
    public static ApiException TaxIdInvalid() => Create(TaxIdInvalidDef, ("field", "taxId"));
    public static ApiException DocumentQueryInvalid() => Create(DocumentQueryInvalidDef);
    public static ApiException SponsorLimit(int limit) => Create(SponsorLimitDef, ("limit", limit));
    public static ApiException SponsorHidden() => Create(SponsorHiddenDef);
    public static ApiException ReportRangeInvalid(int days) => Create(ReportRangeInvalidDef, ("days", days), ("field", "to"));
    public static ApiException CalendarRangeInvalid(int days) => Create(CalendarRangeInvalidDef, ("days", days), ("field", "to"));
    public static ApiException BlockTooLong(int days) => Create(BlockTooLongDef, ("days", days), ("field", "endAt"));
    public static ApiException InvalidStatusTransition(object status, object target) =>
        Create(InvalidStatusTransitionDef, ("status", EnumName(status)), ("target", EnumName(target)));
    public static ApiException CancellationNotAllowed() => Create(CancellationNotAllowedDef);
    public static ApiException CancelReasonNotAllowed(object reason) => Create(CancelReasonNotAllowedDef, ("reason", EnumName(reason)), ("field", "reason"));
    public static ApiException PayAtVenueStaffOnly() => Create(PayAtVenueStaffOnlyDef, ("field", "paymentOption"));
    public static ApiException PayAtVenueLimit(int limit) => Create(PayAtVenueLimitDef, ("limit", limit), ("field", "paymentOption"));
    public static ApiException TooManyHolds(int limit) => Create(TooManyHoldsDef, ("limit", limit));
    public static ApiException RescheduleNotAllowed() => Create(RescheduleNotAllowedDef);
    public static ApiException RescheduleShortPaid(decimal amount) => Create(RescheduleShortPaidDef, ("amount", amount));
    public static ApiException RescheduleOtherVenue() => Create(RescheduleOtherVenueDef, ("field", "fieldId"));
    public static ApiException CheckInCodeInvalid() => Create(CheckInCodeInvalidDef);
    public static ApiException CheckInTooEarly(int minutes) => Create(CheckInTooEarlyDef, ("minutes", minutes));
    public static ApiException CheckInTooLate() => Create(CheckInTooLateDef);
    public static ApiException NoShowTooEarly() => Create(NoShowTooEarlyDef);
    public static ApiException HoldExpired() => Create(HoldExpiredDef);
    public static ApiException NothingToPay() => Create(NothingToPayDef);
    public static ApiException PaymentNotAccepted(object status, object method) =>
        Create(PaymentNotAcceptedDef, ("status", EnumName(status)), ("method", EnumName(method)));
    public static ApiException AmountExceedsBalance(decimal balance) => Create(AmountExceedsBalanceDef, ("balance", balance), ("field", "amount"));
    public static ApiException PaymentNotRefundable(object status) => Create(PaymentNotRefundableDef, ("status", EnumName(status)));
    public static ApiException RefundExceedsPayment(decimal refundable) =>
        Create(RefundExceedsPaymentDef, ("refundable", refundable), ("field", "amount"));
    public static ApiException RefundNotCompletable() => Create(RefundNotCompletableDef);
    public static ApiException RefundSelfCompletion() => Create(RefundSelfCompletionDef);
    public static ApiException WebhookSignatureInvalid() => Create(WebhookSignatureInvalidDef);
    public static ApiException WebhookPayloadInvalid() => Create(WebhookPayloadInvalidDef);
    public static ApiException IdempotencyKeyInvalid(int maxLength) => Create(IdempotencyKeyInvalidDef, ("maxLength", maxLength));
    public static ApiException IdempotencyKeyReused(string key) => Create(IdempotencyKeyReusedDef, ("key", key));
    public static ApiException IdempotencyInProgress() => Create(IdempotencyInProgressDef);

    // Enum values in errors read as they do in the JSON: CONFIRMED, not Confirmed.
    private static string EnumName(object value) => System.Text.Json.JsonNamingPolicy.SnakeCaseUpper.ConvertName(value.ToString()!);
}
