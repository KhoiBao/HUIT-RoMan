using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HUIT_RoMan.Application.Common.Exceptions;
using HUIT_RoMan.Application.Modules.Booking.DTOs;
using HUIT_RoMan.Application.Common.Interfaces;
using HUIT_RoMan.Application.Common.Models;
using HUIT_RoMan.Application.Modules.Usage.DTOs;
using HUIT_RoMan.Application.Modules.Usage.Services;
using HUIT_RoMan.Application.Modules.WorkingHours.Services;
using HUIT_RoMan.Domain;
using HUIT_RoMan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HUIT_RoMan.Application.Modules.Booking.Services
{
    public class BookingService : IBookingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IRepository<Domain.Entities.Booking> _bookingRepo;
        private readonly IRepository<BookingDetail> _bookingDetailRepo;
        private readonly IRepository<Domain.Entities.Room> _roomRepo;
        private readonly IRepository<Period> _periodRepo;
        private readonly IRepository<Domain.Entities.User> _userRepo;
        private readonly IRepository<UserRestriction> _userRestrictionRepo;
        private readonly IRepository<Domain.Entities.Notification> _notificationRepo;
        private readonly IRepository<ApprovalHistory> _approvalHistoryRepo;
        private readonly IRepository<Employee> _employeeRepo;
        private readonly IRepository<UsageSession> _usageRepo;
        private readonly IUsageService _usageService;
        private readonly IEmailService? _emailService;
        private readonly ILibraryWorkingHoursProvider? _workingHours;
        private readonly IBookingApprovalSettingService _approvalSettings;

        public BookingService(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IUsageService usageService,
            IBookingApprovalSettingService approvalSettings,
            IEmailService? emailService = null,
            ILibraryWorkingHoursProvider? workingHours = null)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _usageService = usageService;
            _approvalSettings = approvalSettings;
            _emailService = emailService;
            _workingHours = workingHours;
            _bookingRepo = _unitOfWork.Repository<Domain.Entities.Booking>();
            _bookingDetailRepo = _unitOfWork.Repository<BookingDetail>();
            _roomRepo = _unitOfWork.Repository<Domain.Entities.Room>();
            _periodRepo = _unitOfWork.Repository<Period>();
            _userRepo = _unitOfWork.Repository<Domain.Entities.User>();
            _userRestrictionRepo = _unitOfWork.Repository<UserRestriction>();
            _notificationRepo = _unitOfWork.Repository<Domain.Entities.Notification>();
            _approvalHistoryRepo = _unitOfWork.Repository<ApprovalHistory>();
            _employeeRepo = _unitOfWork.Repository<Employee>();
            _usageRepo = _unitOfWork.Repository<UsageSession>();
        }

        // ─────────────────────────────────────────────────────────────────
        // CREATE BOOKING
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<BookingResponseDto>> CreateBookingAsync(CreateBookingDto request)
        {
            if (_currentUser.UserId == null)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Bạn cần đăng nhập để đặt phòng.");

            var isStaff = _currentUser.IsAdmin || _currentUser.Role == "Employee" || _currentUser.Role == "Manager";

            var targetUserId = isStaff && request.UserId.HasValue
                ? request.UserId.Value
                : _currentUser.UserId.Value;

            // Nếu thủ thư/nhân sự đặt hộ mà chưa có UserId nhưng gửi CardCode / MSSV
            if (isStaff && !request.UserId.HasValue && !string.IsNullOrWhiteSpace(request.CardCode))
            {
                var trimmedCode = request.CardCode.Trim();
                var userByCode = await _userRepo.FirstOrDefaultAsync(u => u.CardCode == trimmedCode || u.UserName == trimmedCode);
                if (userByCode != null)
                {
                    targetUserId = userByCode.Id;
                }
            }

            // Chống gửi trùng
            var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
                ? null
                : request.IdempotencyKey.Trim();
            if (idempotencyKey != null && idempotencyKey.Length > 64)
                return ApiResponse<BookingResponseDto>.ErrorResponse(
                    "Mã định danh yêu cầu (X-Idempotency-Key) tối đa 64 ký tự.", BookingReasonCodes.InvalidRequest);

            if (idempotencyKey != null)
            {
                var existingByKey = (await _bookingRepo.FindAsync(
                    b => b.UserId == targetUserId && b.IdempotencyKey == idempotencyKey)).FirstOrDefault();
                if (existingByKey != null)
                    return await GetBookingByIdAsync(existingByKey.Id);
            }

            // Kiểm tra lệnh cấm mượn phòng (UserRestriction)
            var now = DateTime.UtcNow;
            var activeRestrictions = await _userRestrictionRepo.FindAsync(
                ur => ur.UserId == targetUserId
                   && ur.Status == "Hoạt động"
                   && ur.StartAt <= now
                   && (ur.EndAt == null || ur.EndAt >= now)
            );
            if (activeRestrictions.Any())
            {
                var r = activeRestrictions.First();
                var endStr = r.EndAt.HasValue ? $" đến ngày {r.EndAt.Value.AddHours(7):dd/MM/yyyy HH:mm}" : "";
                return ApiResponse<BookingResponseDto>.ErrorResponse(
                    $"Tài khoản hiện đang bị cấm/hạn chế mượn phòng{endStr}. Lý do: {r.Reason}. Vui lòng liên hệ ban quản lý thư viện để được giải quyết biên bản vi phạm.", BookingReasonCodes.Restricted);
            }

            if (request.Details == null || !request.Details.Any())
                return ApiResponse<BookingResponseDto>.ErrorResponse("Vui lòng chọn ít nhất một phòng.", BookingReasonCodes.InvalidRequest);

            if (string.IsNullOrWhiteSpace(request.ActivityName) || string.IsNullOrWhiteSpace(request.Purpose))
                return ApiResponse<BookingResponseDto>.ErrorResponse("Tên hoạt động và mục đích sử dụng là bắt buộc.", BookingReasonCodes.InvalidRequest);
            if (request.GuestCount <= 0)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Số người tham dự phải lớn hơn 0.", BookingReasonCodes.InvalidRequest);

            // Validate rooms exist and are Available
            var totalRoomCapacity = 0;
            var rooms = new List<Domain.Entities.Room>();
            foreach (var detail in request.Details)
            {
                var room = await _roomRepo.GetByIdAsync(
                    detail.RoomId,
                    r => r.RoomType,
                    r => r.RoomEquipments,
                    r => r.RoomType.Department);
                if (room == null)
                    return ApiResponse<BookingResponseDto>.ErrorResponse($"Phòng ID {detail.RoomId} không tồn tại.", BookingReasonCodes.InvalidRequest);

                var hasMaintenanceEquip = room.RoomEquipments != null && room.RoomEquipments.Any(re =>
                    !re.IsDeleted && HUIT_RoMan.Application.Modules.Room.Services.RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status));

                if (IsRoomUnderMaintenance(room.Status) || hasMaintenanceEquip)
                    return ApiResponse<BookingResponseDto>.ErrorResponse($"Phòng {room.Name} đang bảo trì thiết bị, không thể đặt.", BookingReasonCodes.Maintenance);

                // Đặt nhiều phòng: sức chứa tối đa là TỔNG số chỗ của tất cả các phòng
                // đã chọn (nhóm người được chia giữa các phòng), nên không chặn theo
                // capacity từng phòng riêng và kiểm tổng sau vòng lặp.
                if (request.Details.Count == 1)
                {
                    var guestCount = detail.GuestCount > 0 ? detail.GuestCount : request.GuestCount;
                    if (guestCount <= 0 || guestCount > room.Capacity)
                        return ApiResponse<BookingResponseDto>.ErrorResponse(
                            $"Số người cho phòng {room.Name} phải từ 1 đến {room.Capacity}.", BookingReasonCodes.Capacity);
                }
                totalRoomCapacity += room.Capacity;
                rooms.Add(room);

                // Ma trận quyền theo vai trò: vai trò lấy từ token ở server,
                // không tin bất kỳ thông tin role nào do client gửi lên.
                var roleError = BookingRoomPermissionPolicy.ValidateRoleRoomType(
                    _currentUser.Role, room.RoomType?.Name);
                if (roleError != null)
                    return ApiResponse<BookingResponseDto>.ErrorResponse(roleError, BookingReasonCodes.RoleRoomMismatch);



                if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
                {
                    if (room.RoomType?.DepartmentId != _currentUser.DepartmentId.Value)
                    {
                        return ApiResponse<BookingResponseDto>.ErrorResponse("Bạn chỉ có quyền đặt phòng thuộc đơn vị/khoa do mình quản lý.", BookingReasonCodes.OutOfDepartmentScope);
                    }
                }

                var isBookingByPeriod = room.RoomType?.IsBookingByPeriod ?? false;
                if (isBookingByPeriod)
                {
                    if (!detail.StartPeriodId.HasValue || !detail.EndPeriodId.HasValue)
                        return ApiResponse<BookingResponseDto>.ErrorResponse($"Phòng {room.Name} yêu cầu phải đặt theo tiết học.", BookingReasonCodes.InvalidPeriod);

                    var startPeriod = await _periodRepo.GetByIdAsync(detail.StartPeriodId.Value);
                    var endPeriod = await _periodRepo.GetByIdAsync(detail.EndPeriodId.Value);

                    if (startPeriod == null || endPeriod == null)
                        return ApiResponse<BookingResponseDto>.ErrorResponse("Không tìm thấy thông tin tiết học.", BookingReasonCodes.InvalidPeriod);

                    // Mỗi loại phòng có bộ 16 tiết riêng; không cho trộn tiết của
                    // phòng lý thuyết với phòng thực hành.
                    if (startPeriod.RoomTypeId.HasValue && startPeriod.RoomTypeId != room.RoomTypeId)
                        return ApiResponse<BookingResponseDto>.ErrorResponse(
                            $"{startPeriod.Name} không thuộc lịch tiết của {room.RoomType?.Name}.", BookingReasonCodes.InvalidPeriod);
                    if (endPeriod.RoomTypeId.HasValue && endPeriod.RoomTypeId != room.RoomTypeId)
                        return ApiResponse<BookingResponseDto>.ErrorResponse(
                            $"{endPeriod.Name} không thuộc lịch tiết của {room.RoomType?.Name}.", BookingReasonCodes.InvalidPeriod);

                    // detail.StartAt sent by client is in UTC. Convert to UTC+7 (Vietnam local) to get the correct calendar date.
                    var localDate = detail.StartAt.ToUniversalTime().AddHours(7).Date;
                    detail.StartAt = System.DateTime.SpecifyKind(localDate.Add(startPeriod.StartTime).AddHours(-7), System.DateTimeKind.Utc);
                    detail.EndAt = System.DateTime.SpecifyKind(localDate.Add(endPeriod.EndTime).AddHours(-7), System.DateTimeKind.Utc);
                }
                else if (detail.StartPeriodId.HasValue || detail.EndPeriodId.HasValue)
                {
                    return ApiResponse<BookingResponseDto>.ErrorResponse(
                        $"Phòng {room.Name} đặt theo khung giờ, không theo tiết học.", BookingReasonCodes.InvalidPeriod);
                }

                if (detail.EndAt <= detail.StartAt)
                    return ApiResponse<BookingResponseDto>.ErrorResponse("Thời gian kết thúc phải sau thời gian bắt đầu.", BookingReasonCodes.InvalidTimeRange);

                // Không cho đặt giờ đã qua với mọi vai trò (sinh viên còn bị siết
                // thêm bởi StudentBookingPolicy bên dưới).
                if (detail.StartAt.ToUniversalTime() <= now)
                    return ApiResponse<BookingResponseDto>.ErrorResponse("Không thể đặt thời gian đã qua trong ngày.", BookingReasonCodes.InvalidTimeRange);

                // Giờ phục vụ do quản trị cấu hình chỉ áp dụng cho phòng Thư viện
                // (trừ phòng hội thảo/hội trường — không thuộc giờ phục vụ thư viện)
                // và cho mọi vai trò (sinh viên, giảng viên, nhân viên, admin).
                System.Collections.Generic.IReadOnlyDictionary<int, WorkingDayConfig>? libraryWeek = null;
                if (_workingHours != null
                    && IsLibraryRoom(room)
                    && !StudentBookingPolicy.IsHallRoomType(room.RoomType?.Name))
                {
                    libraryWeek = await _workingHours.GetWeekAsync();
                    var hoursError = _workingHours.Validate(libraryWeek, detail.StartAt, detail.EndAt);
                    if (hoursError != null)
                        return ApiResponse<BookingResponseDto>.ErrorResponse(hoursError, BookingReasonCodes.OutsideLibraryHours);
                }

                if (StudentBookingPolicy.IsStudent(_currentUser.Role))
                {
                    if (libraryWeek == null && _workingHours != null)
                    {
                        libraryWeek = await _workingHours.GetWeekAsync();
                    }

                    var windowError = StudentBookingPolicy.ValidateWindow(
                        detail.StartAt,
                        detail.EndAt,
                        DateTime.UtcNow,
                        libraryWeek);

                    if (windowError != null)
                        return ApiResponse<BookingResponseDto>.ErrorResponse(windowError, BookingReasonCodes.InvalidStudentWindow);

                    if (IsLibraryRoom(room))
                    {
                        var advanceError = StudentBookingPolicy.ValidateAdvanceWindow(detail.StartAt, now);
                        if (advanceError != null)
                            return ApiResponse<BookingResponseDto>.ErrorResponse(advanceError, BookingReasonCodes.InvalidTimeRange);
                    }
                }
            }

            // nhiều phòng: giới hạn tối đa = tổng sức chứa của các phòng đã chọn
            if (request.Details.Count > 1 && request.GuestCount > totalRoomCapacity)
                return ApiResponse<BookingResponseDto>.ErrorResponse(
                    $"Tổng sức chứa của {request.Details.Count} phòng đã chọn là {totalRoomCapacity} chỗ, không đủ cho {request.GuestCount} người. Vui lòng giảm số người hoặc chọn thêm phòng.", BookingReasonCodes.Capacity);

            // ── Transaction + advisory lock: 2 request đồng thời của cùng sinh viên
            // phải tuần tự qua bước kiểm hạn mức để không vượt 2 lượt/tuần.
            // SQLite (môi trường test) không có advisory lock nhưng vẫn chạy trong transaction.
            await _unitOfWork.BeginTransactionAsync();

            // Hạn mức áp dụng cho user ĐƯỢC ĐẶT HỘ (kể cả khi nhân sự tạo hộ): sinh viên
            // là user không có hồ sơ nhân sự (Employee); Admin/Employee/Giảng viên đều miễn.
            var quotaTarget = (await _employeeRepo.FindAsync(e => e.UserId == targetUserId)).Any()
                ? (int?)null
                : targetUserId;
            if (quotaTarget.HasValue)
            {
                await _unitOfWork.AcquireBookingQuotaLockAsync(quotaTarget.Value);
                var quotaError = await EnforceStudentWeeklyQuotaAsync(quotaTarget.Value, request.Details);
                if (quotaError != null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return ApiResponse<BookingResponseDto>.ErrorResponse(quotaError, BookingReasonCodes.QuotaExceeded);
                }
            }

            // FIFO: đơn tới sau thua. Kiểm trùng lịch sau khi đã chốt hạn mức.
            for (var i = 0; i < request.Details.Count; i++)
            {
                var detail = request.Details[i];
                var room = rooms[i];

                var conflicts = await _bookingDetailRepo.FindAsync(
                    bd => bd.RoomId == detail.RoomId
                       && bd.Status != "Từ chối"
                       && bd.Status != "Đã hủy"
                       && bd.StartAt < detail.EndAt
                       && bd.EndAt > detail.StartAt
                );

                if (conflicts.Any())
                {
                    var roomLabel = room.Name.StartsWith("Phòng", StringComparison.OrdinalIgnoreCase)
                        ? room.Name
                        : $"Phòng {room.Name}";
                    var conflictReason = $"{BookingReasonCodes.ScheduleConflict}: {roomLabel} đã có lịch đặt trùng trong khoảng thời gian này.";

                    // Khi nhân sự tạo đơn thủ công / đặt phòng tại quầy (isStaff hoặc AutoApprove):
                    // Báo lỗi trùng lịch ngay lập tức và rollback transaction, không phát sinh đơn "Từ chối" không cần thiết trong danh sách duyệt.
                    if (isStaff || request.AutoApprove == true)
                    {
                        await _unitOfWork.RollbackTransactionAsync();
                        return ApiResponse<BookingResponseDto>.ErrorResponse(conflictReason, BookingReasonCodes.ScheduleConflict);
                    }

                    // Lưu vết đơn "Từ chối" kèm mã luật, thông báo + email gợi ý chọn phòng/khung giờ khác cho sinh viên nộp online.
                    await RejectRequestForScheduleConflictAsync(targetUserId, request, conflictReason);
                    // Vết từ chối là dữ liệu có chủ đích → commit trước khi trả lỗi R01.
                    await _unitOfWork.CommitTransactionAsync();
                    return ApiResponse<BookingResponseDto>.ErrorResponse(conflictReason, BookingReasonCodes.ScheduleConflict);
                }
            }

            // Nhân sự tạo đơn hộ có thể duyệt ngay; sinh viên/giảng viên chỉ được duyệt
            // tự động khi quản lý đã bật chế độ tự động duyệt.
            var staffAutoApprove = isStaff && request.AutoApprove == true;
            var systemAutoApprove = !isStaff && await _approvalSettings.IsAutoApproveEnabledAsync();
            int? systemApproverId = null;
            if (systemAutoApprove)
            {
                systemApproverId = await GetSystemApproverUserIdAsync();
                // Thiếu tài khoản hệ thống thì không được tạo đơn "đã duyệt" vô chủ.
                if (systemApproverId == null) systemAutoApprove = false;
            }

            var autoApproved = staffAutoApprove || systemAutoApprove;
            var approvedByUserId = autoApproved
                ? (systemAutoApprove ? systemApproverId : _currentUser.UserId)
                : null;
            var approvalMode = autoApproved
                ? (systemAutoApprove ? ApprovalModes.Auto : ApprovalModes.Manual)
                : null;
            var approvedAt = autoApproved ? DateTime.UtcNow : (DateTime?)null;
            var initialStatus = autoApproved ? "Đã duyệt" : "Chờ duyệt";

            // Create Booking
            var bookingNote = request.Note ?? "";
            if (isStaff && targetUserId != _currentUser.UserId.Value)
            {
                var staffUser = await _userRepo.GetByIdAsync(_currentUser.UserId.Value);
                var staffName = staffUser?.FullName ?? _currentUser.Role ?? "Thủ thư";
                var tag = $"[Thủ thư {staffName} đặt hộ]";
                if (!bookingNote.Contains("đặt hộ", StringComparison.OrdinalIgnoreCase) && !bookingNote.Contains("đặt dùm", StringComparison.OrdinalIgnoreCase))
                {
                    bookingNote = string.IsNullOrWhiteSpace(bookingNote) ? tag : $"{tag} {bookingNote}";
                }
            }

            var booking = new Domain.Entities.Booking
            {
                ActivityName = request.ActivityName,
                Purpose = request.Purpose,
                GuestCount = request.GuestCount,
                Note = bookingNote,
                Status = initialStatus,
                RejectionReason = "",
                UserId = targetUserId,
                RequestedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                ApprovedByUserId = approvedByUserId,
                ApprovedAt = approvedAt,
                ApprovalMode = approvalMode,
                IdempotencyKey = idempotencyKey
            };

            await _bookingRepo.AddAsync(booking);

            // Create BookingDetails
            foreach (var detail in request.Details)
            {
                var bd = new BookingDetail
                {
                    Booking = booking,
                    RoomId = detail.RoomId,
                    StartAt = detail.StartAt,
                    EndAt = detail.EndAt,
                    StartPeriodId = detail.StartPeriodId,
                    EndPeriodId = detail.EndPeriodId,
                    GuestCount = detail.GuestCount > 0 ? detail.GuestCount : request.GuestCount,
                    Purpose = detail.Purpose ?? request.Purpose,
                    Status = initialStatus,
                    RejectionReason = "",
                    CreatedAt = DateTime.UtcNow,
                    ApprovedByUserId = approvedByUserId,
                    ApprovedAt = approvedAt,
                    ApprovalMode = approvalMode
                };
                await _bookingDetailRepo.AddAsync(bd);
            }

            try
            {
                // Một SaveChanges duy nhất: Booking + toàn bộ Details nằm trong cùng transaction.
                // Nếu request khác vừa đặt trùng, ràng buộc EX_BookingDetails_Room_NoOverlap ở DB
                // sẽ chặn và rollback toàn bộ, tránh tạo Booking rác.
                await _unitOfWork.SaveChangesAsync();
            }
            catch (ScheduleConflictException)
            {
                // Ràng buộc EX_BookingDetails_Room_NoOverlap ở DB chặn lịch trùng do
                // 2 request chạy đồng thời → rollback rồi trả lỗi thân thiện.
                await _unitOfWork.RollbackTransactionAsync();
                return ApiResponse<BookingResponseDto>.ErrorResponse(
                    "Một hoặc nhiều phòng vừa được người khác đặt trong cùng khung giờ. Vui lòng chọn khung giờ khác.", BookingReasonCodes.ScheduleConflict);
            }
            catch (DbUpdateException ex) when (idempotencyKey != null && IsIdempotencyKeyViolation(ex))
            {
                // 2 request cùng key vào sát nhau: request thắng đã commit, request này
                // trúng unique index (UserId, IdempotencyKey) → trả về đơn của request thắng.
                await _unitOfWork.RollbackTransactionAsync();
                var winner = (await _bookingRepo.FindAsync(
                    b => b.UserId == targetUserId && b.IdempotencyKey == idempotencyKey)).FirstOrDefault();
                if (winner != null)
                    return await GetBookingByIdAsync(winner.Id);
                throw;
            }

            if (autoApproved)
            {
                var saved = await _bookingRepo.GetByIdAsync(booking.Id, b => b.BookingDetails) ?? booking;
                var enabledByName = systemAutoApprove
                    ? await _approvalSettings.GetAutoApproveEnabledByNameAsync()
                    : null;
                var historyComment = systemAutoApprove
                    ? (string.IsNullOrWhiteSpace(enabledByName)
                        ? "Hệ thống tự động duyệt theo cấu hình."
                        : $"Hệ thống tự động duyệt (chế độ bật bởi {enabledByName}).")
                    : "Nhân sự duyệt ngay khi tạo đơn.";

                await ApplyApprovalSideEffectsAsync(
                    saved, "Đã duyệt", null,
                    approvedByUserId!.Value,
                    await GetEmployeeIdForUserAsync(approvedByUserId.Value),
                    approvalMode!, historyComment, approvedAt ?? DateTime.UtcNow);
            }

            await _unitOfWork.CommitTransactionAsync();

            var createdBooking = await _bookingRepo.GetByIdAsync(booking.Id, b => b.User, b => b.BookingDetails, b => b.ApprovedByUser) ?? booking;
            var createdDto = await MapBookingAsync(createdBooking);
            return ApiResponse<BookingResponseDto>.SuccessResponse(createdDto, "Khởi tạo đặt phòng thành công");
        }

        // ─────────────────────────────────────────────────────────────────
        // GET ALL BOOKINGS
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<IEnumerable<BookingResponseDto>>> GetAllBookingsAsync()
        {
            var bookings = await _bookingRepo.GetAllAsync(b => b.User, b => b.BookingDetails, b => b.ApprovedByUser);
            
            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                var deptRoomIds = rooms
                    .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                    .Select(r => r.Id)
                    .ToHashSet();

                bookings = bookings
                    .Where(b => b.BookingDetails != null && b.BookingDetails.Any(bd => deptRoomIds.Contains(bd.RoomId)))
                    .Select(b =>
                    {
                        b.BookingDetails = b.BookingDetails.Where(bd => deptRoomIds.Contains(bd.RoomId)).ToList();
                        return b;
                    })
                    .ToList();
            }

            var dtos = await MapBookingListAsync(bookings);
            return ApiResponse<IEnumerable<BookingResponseDto>>.SuccessResponse(dtos);
        }

        // ─────────────────────────────────────────────────────────────────
        // GET MY BOOKINGS
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<IEnumerable<BookingResponseDto>>> GetMyBookingsAsync()
        {
            if (_currentUser.UserId == null)
                return ApiResponse<IEnumerable<BookingResponseDto>>.ErrorResponse("Bạn cần đăng nhập.");

            var currentUserId = _currentUser.UserId.Value;
            var currentUser = await _userRepo.GetByIdAsync(currentUserId);
            var cardCode = currentUser?.CardCode?.Trim();
            var userName = currentUser?.UserName?.Trim();

            var bookings = (await _bookingRepo.FindAsync(
                b => b.UserId == currentUserId
                     || (!string.IsNullOrEmpty(cardCode) && b.Note != null && b.Note.Contains(cardCode))
                     || (!string.IsNullOrEmpty(userName) && b.Note != null && b.Note.Contains(userName)),
                b => b.User,
                b => b.BookingDetails,
                b => b.ApprovedByUser
            )).ToList();

            // Tự động chuẩn hóa UserId cho các đơn trước đây do nhân sự tạo hộ cho MSSV này nhưng bị gán UserId của nhân sự
            var needsSave = false;
            foreach (var b in bookings)
            {
                if (b.UserId != currentUserId)
                {
                    b.UserId = currentUserId;
                    _bookingRepo.Update(b);
                    needsSave = true;
                }
            }
            if (needsSave)
            {
                await _unitOfWork.SaveChangesAsync();
            }

            var dtos = await MapBookingListAsync(bookings);
            return ApiResponse<IEnumerable<BookingResponseDto>>.SuccessResponse(dtos);
        }

        // ─────────────────────────────────────────────────────────────────
        // GET BOOKING BY ID
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<BookingResponseDto>> GetBookingByIdAsync(int id)
        {
            var booking = await _bookingRepo.GetByIdAsync(id, b => b.User, b => b.BookingDetails, b => b.ApprovedByUser);
            if (booking == null)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Không tìm thấy đơn đặt phòng.");

            var isOwner = _currentUser.UserId.HasValue && booking.UserId == _currentUser.UserId.Value;
            var isApprover = _currentUser.UserId.HasValue && booking.ApprovedByUserId == _currentUser.UserId.Value;

            if (!_currentUser.IsStaff && !isOwner)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Bạn không có quyền xem đơn đặt phòng này.");

            if (!_currentUser.IsAdmin && (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                if (!isOwner && !isApprover)
                {
                    var permittedRoomIds = (await _roomRepo.GetAllAsync(r => r.RoomType))
                        .Where(r => r.RoomType?.DepartmentId == null || r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                        .Select(r => r.Id)
                        .ToHashSet();
                    if (booking.BookingDetails != null && booking.BookingDetails.Any() && !booking.BookingDetails.Any(d => permittedRoomIds.Contains(d.RoomId)))
                        return ApiResponse<BookingResponseDto>.ErrorResponse("Bạn không có quyền xem đơn thuộc đơn vị khác.");
                }
            }

            var dto = await MapBookingAsync(booking);
            return ApiResponse<BookingResponseDto>.SuccessResponse(dto);
        }

        // ─────────────────────────────────────────────────────────────────
        // APPROVE / REJECT BOOKING
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> ApproveBookingAsync(int id, ApproveBookingDto request)
        {
            if (!_currentUser.IsStaff)
                return ApiResponse<bool>.ErrorResponse("Bạn không có quyền duyệt đơn.");

            // Người duyệt luôn lấy từ tài khoản đang đăng nhập; không bao giờ suy đoán
            // hay gán đại một nhân sự nào khác.
            var actor = await GetCurrentApprovalActorAsync();
            if (actor == null)
                return ApiResponse<bool>.ErrorResponse("Không xác định được người duyệt. Vui lòng đăng nhập lại.");

            var booking = await _bookingRepo.GetByIdAsync(id, b => b.BookingDetails);
            if (booking == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy đơn đặt phòng.");

            if (booking.Status != "Chờ duyệt")
                return ApiResponse<bool>.ErrorResponse("Chỉ có thể duyệt đơn ở trạng thái Chờ duyệt.");

            var newStatus = request.Decision == "Đã duyệt" ? "Đã duyệt" : "Từ chối";

            HashSet<int>? deptRoomIds = null;
            if (!_currentUser.IsAdmin && _currentUser.DepartmentId.HasValue)
            {
                var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                deptRoomIds = rooms
                    .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                    .Select(r => r.Id)
                    .ToHashSet();
            }

            var targetDetails = deptRoomIds != null
                ? booking.BookingDetails.Where(bd => deptRoomIds.Contains(bd.RoomId)).ToList()
                : booking.BookingDetails.ToList();

            if (!targetDetails.Any())
            {
                return ApiResponse<bool>.ErrorResponse("Đơn này không có phòng nào thuộc đơn vị bạn quản lý.");
            }

            // Phòng đặc biệt (loại phòng yêu cầu duyệt cấp 2) chỉ được duyệt cấp 1 tại bước này.
            var targetRoomIds = targetDetails.Select(d => d.RoomId).Distinct().ToList();
            var roomsById = (await _roomRepo.GetAllAsync(r => r.RoomType))
                .Where(r => targetRoomIds.Contains(r.Id))
                .ToDictionary(r => r.Id);

            // Kiểm tra trùng lịch trước khi duyệt để thông báo lý do rõ ràng
            if (newStatus == "Đã duyệt")
            {
                foreach (var detail in targetDetails)
                {
                    var conflict = await _bookingDetailRepo.FirstOrDefaultAsync(
                        d => d.Id != detail.Id
                             && d.RoomId == detail.RoomId
                             && d.Status == "Đã duyệt"
                             && d.StartAt < detail.EndAt
                             && d.EndAt > detail.StartAt
                    );

                    if (conflict != null)
                    {
                        var room = await _roomRepo.GetByIdAsync(detail.RoomId);
                        var roomLabel = room?.RoomCode ?? $"Phòng #{detail.RoomId}";
                        return ApiResponse<bool>.ErrorResponse(
                            $"{roomLabel} đã có đơn khác (#{conflict.BookingId}) được duyệt trong khung giờ {detail.StartAt.AddHours(7):HH:mm dd/MM} - {detail.EndAt.AddHours(7):HH:mm}. Không thể duyệt trùng lịch.");
                    }
                }
            }

            foreach (var detail in targetDetails)
            {
                var isSpecial = roomsById.TryGetValue(detail.RoomId, out var detailRoom)
                    && detailRoom.RoomType?.RequiresSecondApproval == true;
                detail.Status = newStatus == "Đã duyệt" && isSpecial
                    ? BookingStatuses.PendingSecondApproval
                    : newStatus;
                detail.RejectionReason = request.RejectionReason ?? string.Empty;
                _bookingDetailRepo.Update(detail);
            }

            var allDetails = booking.BookingDetails.ToList();
            if (allDetails.All(d => d.Status == "Đã duyệt"))
                booking.Status = "Đã duyệt";
            else if (allDetails.All(d => d.Status == "Từ chối"))
                booking.Status = "Từ chối";
            else if (allDetails.Any(d => d.Status == BookingStatuses.PendingSecondApproval))
                booking.Status = BookingStatuses.PendingSecondApproval;
            else if (allDetails.Any(d => d.Status != "Chờ duyệt"))
                booking.Status = "Duyệt một phần";

            var decidedAt = DateTime.UtcNow;
            if (newStatus == "Đã duyệt")
            {
                // Ghi người quyết định lên từng phòng đã duyệt; đơn chỉ ghi khi toàn bộ phòng đã duyệt.
                // Chi tiết chờ duyệt cấp 2 ghi người duyệt cấp 1 (cấp 2 sẽ ghi đè khi chốt).
                foreach (var detail in booking.BookingDetails.Where(d => d.Status == "Đã duyệt" || d.Status == BookingStatuses.PendingSecondApproval))
                {
                    detail.ApprovedByUserId = actor.UserId;
                    detail.ApprovedAt = decidedAt;
                    detail.ApprovalMode = ApprovalModes.Manual;
                }

                if (booking.Status == "Đã duyệt")
                {
                    booking.ApprovedByUserId = actor.UserId;
                    booking.ApprovedAt = decidedAt;
                    booking.ApprovalMode = ApprovalModes.Manual;
                }
            }

            _bookingRepo.Update(booking);
            await _unitOfWork.SaveChangesAsync();

            var historyComment = string.IsNullOrWhiteSpace(request.RejectionReason)
                ? (newStatus == "Đã duyệt" ? "Duyệt đơn đặt phòng" : "Từ chối đơn đặt phòng")
                : request.RejectionReason!;

            await ApplyApprovalSideEffectsAsync(
                booking, newStatus, request.RejectionReason,
                actor.UserId, actor.EmployeeId, ApprovalModes.Manual, historyComment, decidedAt);

            var message = newStatus == "Đã duyệt"
                ? booking.Status == BookingStatuses.PendingSecondApproval
                    ? "Duyệt cấp 1 thành công. Đơn đang chờ phê duyệt cấp 2."
                    : "Duyệt đơn thành công."
                : "Từ chối đơn thành công.";
            return ApiResponse<bool>.SuccessResponse(true, message);
        }

        // ─────────────────────────────────────────────────────────────────
        // APPROVE / REJECT BOOKING DETAIL
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> ApproveBookingDetailAsync(int detailId, ApproveBookingDetailDto request)
        {
            if (!_currentUser.IsStaff)
                return ApiResponse<bool>.ErrorResponse("Bạn không có quyền duyệt chi tiết đơn.");

            var actor = await GetCurrentApprovalActorAsync();
            if (actor == null)
                return ApiResponse<bool>.ErrorResponse("Không xác định được người duyệt. Vui lòng đăng nhập lại.");

            var detail = await _bookingDetailRepo.GetByIdAsync(detailId, bd => bd.Booking);
            if (detail == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy chi tiết đặt phòng.");

            if (!_currentUser.IsAdmin && _currentUser.DepartmentId.HasValue)
            {
                var room = await _roomRepo.GetByIdAsync(detail.RoomId, r => r.RoomType);
                if (room?.RoomType?.DepartmentId != _currentUser.DepartmentId.Value)
                {
                    return ApiResponse<bool>.ErrorResponse("Bạn chỉ có quyền duyệt phòng thuộc đơn vị của mình.");
                }
            }

            var isSecondLevelPending = detail.Status == BookingStatuses.PendingSecondApproval;
            if (detail.Status != "Chờ duyệt" && !isSecondLevelPending)
                return ApiResponse<bool>.ErrorResponse("Chi tiết này đã được xử lý.");

            // Cấp 2 chỉ do Quản lý/Quản trị viên thực hiện.
            if (isSecondLevelPending && !_currentUser.IsAdmin && !_currentUser.IsManager)
                return ApiResponse<bool>.ErrorResponse("Chi tiết này đang chờ phê duyệt cấp 2, chỉ Quản lý hoặc Quản trị viên mới có thể xử lý.");

            var newStatus = request.Decision == "Đã duyệt" ? "Đã duyệt" : "Từ chối";

            // Người đã duyệt cấp 1 không thể tự chốt cấp 2.
            if (isSecondLevelPending && newStatus == "Đã duyệt" && detail.ApprovedByUserId == actor.UserId)
                return ApiResponse<bool>.ErrorResponse("Bạn đã duyệt cấp 1 cho chi tiết này. Cần người khác thực hiện phê duyệt cấp 2.");

            // Điều chỉnh phòng/thời gian khi duyệt (áp dụng cho cả cấp 1 và cấp 2).
            var effectiveRoomId = detail.RoomId;
            var effectiveStart = detail.StartAt;
            var effectiveEnd = detail.EndAt;

            if (newStatus == "Đã duyệt")
            {
                if (request.NewRoomId.HasValue && request.NewRoomId.Value != detail.RoomId)
                {
                    var adjustedRoom = await _roomRepo.GetByIdAsync(request.NewRoomId.Value);
                    if (adjustedRoom == null)
                        return ApiResponse<bool>.ErrorResponse("Phòng điều chỉnh không tồn tại.");
                    effectiveRoomId = adjustedRoom.Id;

                    if (!_currentUser.IsAdmin && _currentUser.DepartmentId.HasValue)
                    {
                        var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                        var deptRoomIds = rooms
                            .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                            .Select(r => r.Id)
                            .ToHashSet();
                        if (!deptRoomIds.Contains(effectiveRoomId))
                            return ApiResponse<bool>.ErrorResponse("Bạn chỉ có thể điều chỉnh sang phòng thuộc đơn vị của mình.");
                    }
                }

                if (request.NewStartAt.HasValue)
                    effectiveStart = request.NewStartAt.Value;
                if (request.NewEndAt.HasValue)
                    effectiveEnd = request.NewEndAt.Value;

                if (effectiveEnd <= effectiveStart)
                    return ApiResponse<bool>.ErrorResponse("Thời gian điều chỉnh không hợp lệ: giờ kết thúc phải sau giờ bắt đầu.");
            }

            // Kiểm tra trùng lịch trước khi duyệt để thông báo lý do rõ ràng
            if (newStatus == "Đã duyệt")
            {
                var conflict = await _bookingDetailRepo.FirstOrDefaultAsync(
                    d => d.Id != detail.Id
                         && d.RoomId == effectiveRoomId
                         && d.Status == "Đã duyệt"
                         && d.StartAt < effectiveEnd
                         && d.EndAt > effectiveStart
                );

                if (conflict != null)
                {
                    var room = await _roomRepo.GetByIdAsync(effectiveRoomId);
                    var roomLabel = room?.RoomCode ?? $"Phòng #{effectiveRoomId}";
                    return ApiResponse<bool>.ErrorResponse(
                        $"{roomLabel} đã có đơn khác (#{conflict.BookingId}) được duyệt trong khung giờ {conflict.StartAt.AddHours(7):HH:mm dd/MM} - {conflict.EndAt.AddHours(7):HH:mm}. Không thể duyệt trùng lịch.");
                }
            }

            if (newStatus == "Đã duyệt")
            {
                var adjusted = effectiveRoomId != detail.RoomId
                    || effectiveStart != detail.StartAt
                    || effectiveEnd != detail.EndAt;
                detail.RoomId = effectiveRoomId;
                detail.StartAt = effectiveStart;
                detail.EndAt = effectiveEnd;
                if (adjusted)
                {
                    // Phòng/giờ đã khác đăng ký gốc nên bỏ tham chiếu tiết học cũ.
                    detail.StartPeriodId = null;
                    detail.EndPeriodId = null;
                }
            }

            // Đọc loại phòng sau khi áp điều chỉnh: nếu đổi sang phòng thường thì còn đủ 1 cấp duyệt.
            var isSpecialRoom = (await _roomRepo.GetByIdAsync(detail.RoomId, r => r.RoomType))?.RoomType?.RequiresSecondApproval == true;
            if (newStatus == "Đã duyệt" && isSpecialRoom && !isSecondLevelPending)
            {
                // Cấp 1: chờ người khác (Quản lý/Quản trị viên) phê duyệt cấp 2.
                detail.Status = BookingStatuses.PendingSecondApproval;
                detail.RejectionReason = string.Empty;
                detail.ApprovedByUserId = actor.UserId;
                detail.ApprovedAt = DateTime.UtcNow;
                detail.ApprovalMode = ApprovalModes.Manual;
            }
            else
            {
                detail.Status = newStatus;
                detail.RejectionReason = request.RejectionReason ?? string.Empty;
                if (newStatus == "Đã duyệt")
                {
                    detail.ApprovedByUserId = actor.UserId;
                    detail.ApprovedAt = DateTime.UtcNow;
                    detail.ApprovalMode = ApprovalModes.Manual;
                }
            }
            _bookingDetailRepo.Update(detail);

            // Update parent booking status based on children
            var booking = await _bookingRepo.GetByIdAsync(detail.BookingId, b => b.BookingDetails);
            if (booking != null)
            {
                var allDetails = booking.BookingDetails.ToList();
                if (allDetails.All(d => d.Status == "Đã duyệt"))
                    booking.Status = "Đã duyệt";
                else if (allDetails.All(d => d.Status == "Từ chối"))
                    booking.Status = "Từ chối";
                else if (allDetails.Any(d => d.Status == BookingStatuses.PendingSecondApproval))
                    booking.Status = BookingStatuses.PendingSecondApproval;
                else if (allDetails.Any(d => d.Status != "Chờ duyệt"))
                    booking.Status = "Duyệt một phần";

                if (booking.Status == "Đã duyệt")
                {
                    booking.ApprovedByUserId = actor.UserId;
                    booking.ApprovedAt = DateTime.UtcNow;
                    booking.ApprovalMode = ApprovalModes.Manual;
                }

                _bookingRepo.Update(booking);
            }

            await _unitOfWork.SaveChangesAsync();

            if (booking != null)
            {
                var room = await _roomRepo.GetByIdAsync(detail.RoomId);
                var roomName = room?.Name ?? $"phòng #{detail.RoomId}";
                var waitingSecondLevel = detail.Status == BookingStatuses.PendingSecondApproval;
                var notifTitle = waitingSecondLevel
                    ? $"Chi tiết {roomName} đã qua duyệt cấp 1"
                    : newStatus == "Đã duyệt"
                        ? $"Chi tiết {roomName} đã được duyệt"
                        : $"Chi tiết {roomName} bị từ chối";
                var notifContent = waitingSecondLevel
                    ? $"Yêu cầu sử dụng {roomName} trong đơn #{booking.Id} đã được duyệt cấp 1 và đang chờ phê duyệt cấp 2."
                    : newStatus == "Đã duyệt"
                        ? $"Yêu cầu sử dụng {roomName} trong đơn #{booking.Id} đã được duyệt."
                        : $"Yêu cầu sử dụng {roomName} trong đơn #{booking.Id} đã bị từ chối. Lý do: {request.RejectionReason ?? "Không có lý do cụ thể"}.";

                var detailStatus = newStatus == "Đã duyệt" ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
                var approvalLevel = waitingSecondLevel ? 1 : isSecondLevelPending ? 2 : (int?)null;
                await _approvalHistoryRepo.AddAsync(new ApprovalHistory
                {
                    BookingId = detail.BookingId,
                    EmployeeId = actor.EmployeeId,
                    ActorUserId = actor.UserId,
                    ApprovalMode = ApprovalModes.Manual,
                    Status = detailStatus,
                    Level = approvalLevel,
                    Comment = $"[Chi tiết #{detail.Id}] {detail.Status}. {request.RejectionReason ?? ""}".Trim(),
                    DecidedAt = DateTime.UtcNow
                });

            await _notificationRepo.AddAsync(new Domain.Entities.Notification
                {
                    UserId = booking.UserId,
                    Title = notifTitle,
                    Content = notifContent,
                    Type = 1,
                    IsRead = false,
                    SentAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });

                string? detailCode = null;
                if (newStatus == "Đã duyệt" && !waitingSecondLevel)
                {
                    var existingSessions = await _usageRepo.FindAsync(s => s.BookingDetailId == detail.Id);
                    var session = existingSessions.FirstOrDefault();
                    if (session == null)
                    {
                        do
                        {
                            detailCode = $"HUIT-{new Random().Next(10000, 99999)}";
                        } while (await _usageRepo.FirstOrDefaultAsync(s => s.ConfirmationCode == detailCode) != null);

                        session = new UsageSession
                        {
                            BookingDetailId = detail.Id,
                            UserId = booking.UserId,
                            Status = "Chờ nhận phòng",
                            ConfirmationCode = detailCode,
                            CreatedAt = DateTime.UtcNow
                        };
                        await _usageRepo.AddAsync(session);
                    }
                    else
                    {
                        detailCode = session.ConfirmationCode;
                    }
                }

                await _unitOfWork.SaveChangesAsync();

                // Cấp 1 chưa chốt thì chưa gửi email kết quả; cấp 2 chốt mới gửi.
                if (!waitingSecondLevel)
                {
                    await SendApprovalDetailEmailSafelyAsync(booking, detail, newStatus, request.RejectionReason, detailCode);
                }
            }

            var message = detail.Status == BookingStatuses.PendingSecondApproval
                ? "Duyệt cấp 1 thành công. Chi tiết đang chờ phê duyệt cấp 2."
                : newStatus == "Đã duyệt" ? "Duyệt chi tiết thành công." : "Từ chối chi tiết thành công.";
            return ApiResponse<bool>.SuccessResponse(true, message);
        }

        // ─────────────────────────────────────────────────────────────────
        // CANCEL BOOKING (hủy đơn — sinh viên hủy có lý do, quản trị hủy tùy ý)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> CancelBookingAsync(int id, CancelBookingRequest? request = null, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;
            var booking = await _bookingRepo.GetByIdAsync(id, b => b.BookingDetails);
            if (booking == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy đơn đặt phòng.");

            var isOwner = _currentUser.UserId.HasValue && booking.UserId == _currentUser.UserId.Value;
            var isStaff = _currentUser.IsStaff;

            if (!isStaff && !isOwner)
                return ApiResponse<bool>.ErrorResponse("Bạn không có quyền hủy đơn này.");

            if (booking.Status == "Đã hủy")
                return ApiResponse<bool>.ErrorResponse("Đơn đã bị hủy trước đó.");

            string? reasonCode = null;
            string? reasonDetail = null;
            string cancelSource;
            HashSet<int>? deptRoomIds = null;

            if (isStaff && !isOwner)
            {
                // Kiểm tra phạm vi đơn vị quản lý đối với Nhân sự / Quản lý
                if (!_currentUser.IsAdmin && (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
                {
                    var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                    deptRoomIds = rooms
                        .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                        .Select(r => r.Id)
                        .ToHashSet();

                    var hasDeptRoom = booking.BookingDetails != null && booking.BookingDetails.Any(bd => deptRoomIds.Contains(bd.RoomId));
                    if (!hasDeptRoom)
                    {
                        return ApiResponse<bool>.ErrorResponse("Đơn này không có phòng nào thuộc đơn vị bạn quản lý.");
                    }
                }

                // Quản trị viên / nhân sự hủy đơn: lý do là tùy chọn (giữ nguyên hành vi cũ).
                cancelSource = BookingCancelPolicy.SourceStaff;
                reasonCode = string.IsNullOrWhiteSpace(request?.Reason) ? null : request!.Reason!.Trim().ToUpperInvariant();
                reasonDetail = string.IsNullOrWhiteSpace(request?.ReasonDetail) ? null : request!.ReasonDetail!.Trim();
            }
            else
            {
                // Sinh viên hủy trực tuyến: bắt buộc có lý do hợp lệ và còn hạn 3 giờ trước giờ bắt đầu.
                var reasonError = BookingCancelPolicy.ValidateReason(request?.Reason, request?.ReasonDetail);
                if (reasonError != null)
                    return ApiResponse<bool>.ErrorResponse(reasonError);

                if (booking.CheckedInAt != null)
                    return ApiResponse<bool>.ErrorResponse("Đơn đã được nhận phòng, không thể hủy trực tuyến.");

                var isApproved = booking.Status == "Đã duyệt" || booking.Status == "Duyệt một phần";
                if (!isApproved)
                    return ApiResponse<bool>.ErrorResponse("Chỉ đơn đã được duyệt mới có thể hủy trực tuyến. Vui lòng liên hệ quản lý thư viện nếu cần hỗ trợ.");

                var startAt = GetBookingStartAt(booking);
                if (!BookingCancelPolicy.IsWithinDeadline(startAt, now))
                {
                    var deadlineLocal = startAt.AddHours(-BookingCancelPolicy.MinLeadTime.TotalHours).AddHours(7);
                    return ApiResponse<bool>.ErrorResponse(
                        $"Đã quá hạn hủy trực tuyến (hạn cuối: {deadlineLocal:dd/MM/yyyy HH:mm}). Vui lòng liên hệ quản lý thư viện.");
                }

                cancelSource = BookingCancelPolicy.SourceStudent;
                reasonCode = request!.Reason!.Trim().ToUpperInvariant();
                reasonDetail = string.IsNullOrWhiteSpace(request!.ReasonDetail) ? null : request!.ReasonDetail!.Trim();
            }

            // Atomic claim: chỉ một request thành công khi đơn chưa bị hủy (và sinh viên thì chưa check-in).
            var claimPredicate = (isStaff && !isOwner)
                ? (System.Linq.Expressions.Expression<Func<Domain.Entities.Booking, bool>>)(b => b.Id == id && b.Status != "Đã hủy")
                : b => b.Id == id && b.Status != "Đã hủy" && b.CheckedInAt == null;

            var claimed = await _bookingRepo.UpdateIfAsync(claimPredicate, set => set
                .SetProperty(b => b.Status, "Đã hủy")
                .SetProperty(b => b.CancelReason, reasonCode)
                .SetProperty(b => b.CancelReasonDetail, reasonDetail)
                .SetProperty(b => b.CancelSource, cancelSource)
                .SetProperty(b => b.UpdatedAt, now));

            if (claimed == 0)
                return ApiResponse<bool>.ErrorResponse("Không thể hủy đơn: đơn đã được xử lý bởi thao tác khác (đã hủy hoặc đã nhận phòng).");

            // Đồng bộ entity đang theo dõi với kết quả claim rồi hủy các chi tiết (giải phóng khung giờ).
            booking.CancelReason = reasonCode;
            booking.CancelReasonDetail = reasonDetail;
            booking.CancelSource = cancelSource;

            var detailsToCancel = (deptRoomIds != null)
                ? booking.BookingDetails.Where(d => deptRoomIds.Contains(d.RoomId)).ToList()
                : booking.BookingDetails.ToList();

            var cancelNote = BuildDetailCancelNote(reasonCode ?? "OTHER", reasonDetail);
            foreach (var detail in detailsToCancel)
            {
                detail.Status = "Đã hủy";
                detail.RejectionReason = cancelNote;
                detail.UpdatedAt = now;
                _bookingDetailRepo.Update(detail);

                // Đồng bộ trạng thái phòng: Nếu phòng đang được gán là Đang sử dụng thì trả về Trống
                var room = detail.Room ?? await _roomRepo.GetByIdAsync(detail.RoomId);
                if (room != null && room.Status == "Đang sử dụng")
                {
                    room.Status = "Trống";
                    room.UpdatedAt = now;
                    _roomRepo.Update(room);
                }
            }

            var allDetails = booking.BookingDetails.ToList();
            if (allDetails.All(d => d.Status == "Đã hủy"))
            {
                booking.Status = "Đã hủy";
            }
            else
            {
                booking.Status = "Duyệt một phần";
            }
            booking.UpdatedAt = now;

            // Phiên nhận phòng chưa hoàn thành phải hủy theo chi tiết bị hủy, nếu không phiên sẽ
            // "mồ côi" và vẫn hiện trên banner/lịch nhân sự dù chi tiết đã bị hủy.
            var cancelledDetailIds = detailsToCancel.Select(d => d.Id).ToList();
            if (cancelledDetailIds.Count > 0)
            {
                var relatedSessions = await _usageRepo.FindAsync(
                    s => cancelledDetailIds.Contains(s.BookingDetailId) && (s.Status == "Chờ nhận phòng" || s.Status == "Đang sử dụng"));
                foreach (var session in relatedSessions)
                {
                    session.Status = "Đã hủy";
                    session.UpdatedAt = now;
                    _usageRepo.Update(session);
                }
            }

            _bookingRepo.Update(booking);
            await _unitOfWork.SaveChangesAsync();

            if (isStaff && !isOwner)
            {
                var cancelActor = await GetCurrentApprovalActorAsync();
                if (cancelActor != null)
                {
                    await _approvalHistoryRepo.AddAsync(new ApprovalHistory
                    {
                        BookingId = booking.Id,
                        EmployeeId = cancelActor.EmployeeId,
                        ActorUserId = cancelActor.UserId,
                        ApprovalMode = ApprovalModes.Manual,
                        Status = ApprovalStatus.CancelledByStaff,
                        Comment = $"Quản lý hủy đơn: {reasonDetail ?? reasonCode ?? "Không có lý do cụ thể"}",
                        DecidedAt = now
                    });
                }

                await _notificationRepo.AddAsync(new Domain.Entities.Notification
                {
                    UserId = booking.UserId,
                    Title = "Đơn đặt phòng bị hủy bởi quản lý/nhân sự",
                    Content = $"Đơn #{booking.Id} cho hoạt động '{booking.ActivityName}' đã bị hủy bởi nhân sự/quản trị viên. Lý do: {reasonDetail ?? reasonCode ?? "Không có lý do cụ thể"}.",
                    Type = 1,
                    IsRead = false,
                    SentAt = now,
                    CreatedAt = now
                });
                await _unitOfWork.SaveChangesAsync();

                // Gửi email thông báo hủy bởi quản lý (chạy an toàn trên cùng luồng)
                await SendCancellationEmailSafelyAsync(booking, reasonDetail ?? reasonCode ?? "Không có lý do cụ thể");
            }

            return ApiResponse<bool>.SuccessResponse(true, "Hủy đơn thành công.");
        }

        /// <summary>
        /// Sinh viên tự hủy TỪNG phòng trong đơn đặt nhiều phòng.
        /// Áp cùng quy định hủy trực tuyến của chủ đơn: lý do bắt buộc theo hợp lệ,
        /// còn hạn ≥ 3 giờ trước giờ bắt đầu của phòng đó, chưa nhận phòng.
        /// Đơn còn phòng lẻ sau khi hủy sẽ chuyển sang "Duyệt một phần" thay vì "Đã hủy".
        /// </summary>
        public async Task<ApiResponse<bool>> CancelBookingDetailAsync(int detailId, CancelBookingRequest? request = null, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;

            if (_currentUser.UserId == null)
                return ApiResponse<bool>.ErrorResponse("Bạn cần đăng nhập để hủy phòng.");

            var detail = await _bookingDetailRepo.GetByIdAsync(detailId, d => d.Booking);
            if (detail == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy phòng trong đơn đặt phòng.");

            var booking = detail.Booking;
            if (booking == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy đơn đặt phòng tương ứng.");

            var isOwner = _currentUser.UserId.HasValue && booking.UserId == _currentUser.UserId.Value;
            var isStaff = _currentUser.IsStaff;

            if (!isStaff && !isOwner)
                return ApiResponse<bool>.ErrorResponse(
                    "Bạn không có quyền hủy phòng trong đơn này. Vui lòng liên hệ quản lý thư viện nếu cần hỗ trợ.");

            if (detail.Status == "Đã hủy")
                return ApiResponse<bool>.ErrorResponse("Phòng này đã bị hủy trước đó.");

            if (detail.Status == "Từ chối")
                return ApiResponse<bool>.ErrorResponse("Phòng này đã bị từ chối duyệt, không thể hủy.");

            if (booking.Status == "Đã hủy")
                return ApiResponse<bool>.ErrorResponse("Đơn đã bị hủy trước đó.");

            if (!isStaff && booking.CheckedInAt != null)
                return ApiResponse<bool>.ErrorResponse("Đơn đã được nhận phòng, không thể hủy trực tuyến.");

            string reasonCode;
            string? reasonDetail;
            string cancelSource;

            if (isStaff && !isOwner)
            {
                if (!_currentUser.IsAdmin && (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
                {
                    var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                    var deptRoomIds = rooms
                        .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                        .Select(r => r.Id)
                        .ToHashSet();

                    if (!deptRoomIds.Contains(detail.RoomId))
                    {
                        return ApiResponse<bool>.ErrorResponse("Phòng này không thuộc đơn vị bạn quản lý.");
                    }
                }

                cancelSource = BookingCancelPolicy.SourceStaff;
                reasonCode = string.IsNullOrWhiteSpace(request?.Reason) ? "OTHER" : request!.Reason!.Trim().ToUpperInvariant();
                reasonDetail = string.IsNullOrWhiteSpace(request?.ReasonDetail) ? "Quản lý hủy duyệt phòng" : request!.ReasonDetail!.Trim();
            }
            else
            {
                var bookingApproved = booking.Status == "Đã duyệt" || booking.Status == "Duyệt một phần";
                if (!bookingApproved)
                    return ApiResponse<bool>.ErrorResponse(
                        "Chỉ đơn đã được duyệt mới có thể hủy trực tuyến. Vui lòng liên hệ quản lý thư viện nếu cần hỗ trợ.");

                var reasonError = BookingCancelPolicy.ValidateReason(request?.Reason, request?.ReasonDetail);
                if (reasonError != null)
                    return ApiResponse<bool>.ErrorResponse(reasonError);

                var startAt = detail.StartAt.Kind == DateTimeKind.Utc
                    ? detail.StartAt
                    : DateTime.SpecifyKind(detail.StartAt, DateTimeKind.Utc);
                if (!BookingCancelPolicy.IsWithinDeadline(startAt, now))
                {
                    var deadlineLocal = startAt.AddHours(-BookingCancelPolicy.MinLeadTime.TotalHours).AddHours(7);
                    return ApiResponse<bool>.ErrorResponse(
                        $"Đã quá hạn hủy trực tuyến phòng này (hạn cuối: {deadlineLocal:dd/MM/yyyy HH:mm}). Vui lòng liên hệ quản lý thư viện.");
                }

                cancelSource = BookingCancelPolicy.SourceStudent;
                reasonCode = request!.Reason!.Trim().ToUpperInvariant();
                reasonDetail = string.IsNullOrWhiteSpace(request!.ReasonDetail) ? null : request!.ReasonDetail!.Trim();
            }

            var cancelNote = BuildDetailCancelNote(reasonCode, reasonDetail);

            // Claim nguyên tử cho từng phòng: chỉ request đầu tiên hủy được chi tiết này.
            var claimed = await _bookingDetailRepo.UpdateIfAsync(
                d => d.Id == detailId && d.Status != "Đã hủy",
                set => set
                    .SetProperty(d => d.Status, "Đã hủy")
                    .SetProperty(d => d.RejectionReason, cancelNote)
                    .SetProperty(d => d.UpdatedAt, now));

            if (claimed == 0)
                return ApiResponse<bool>.ErrorResponse(
                    "Không thể hủy phòng: phòng đã được xử lý bởi thao tác khác hoặc đã bị hủy.");

            // Đồng bộ entity đang theo dõi với kết quả claim.
            detail.Status = "Đã hủy";
            detail.RejectionReason = cancelNote;
            detail.UpdatedAt = now;

            // Hủy phiên "Chờ nhận phòng" của phòng vừa hủy để giải phóng banner/lịch nhân sự.
            var pendingSessions = await _usageRepo.FindAsync(
                s => s.BookingDetailId == detailId && s.Status == "Chờ nhận phòng");
            foreach (var session in pendingSessions)
            {
                session.Status = "Đã hủy";
                session.UpdatedAt = now;
                _usageRepo.Update(session);
            }

            // Đồng bộ trạng thái phòng: Nếu phòng đang được gán là Đang sử dụng thì trả về Trống
            var room = detail.Room ?? await _roomRepo.GetByIdAsync(detail.RoomId);
            if (room != null && room.Status == "Đang sử dụng")
            {
                room.Status = "Trống";
                room.UpdatedAt = now;
                _roomRepo.Update(room);
            }

            // Tổng hợp lại trạng thái đơn sau khi bỏ một phòng.
            var latestBooking = await _bookingRepo.GetByIdAsync(booking.Id, b => b.BookingDetails) ?? booking;
            var allDetails = latestBooking.BookingDetails?.ToList() ?? new List<BookingDetail>();
            var activeDetails = allDetails.Where(d => d.Status != "Đã hủy" && d.Status != "Từ chối").ToList();

            if (activeDetails.Count == 0)
            {
                // Hủy cả nhóm phòng cuối cùng → đơn thành "Đã hủy".
                latestBooking.Status = "Đã hủy";
                latestBooking.CancelReason = reasonCode;
                latestBooking.CancelReasonDetail = reasonDetail;
                latestBooking.CancelSource = cancelSource;
                _bookingRepo.Update(latestBooking);
            }
            else if (latestBooking.Status != "Chờ duyệt")
            {
                latestBooking.Status = "Duyệt một phần";
                _bookingRepo.Update(latestBooking);
            }

            await _unitOfWork.SaveChangesAsync();

            if (isStaff && !isOwner)
            {
                var cancelActor = await GetCurrentApprovalActorAsync();
                var roomNameDisplay = room?.RoomCode != null ? $"phòng {room.RoomCode}" : $"phòng #{detail.RoomId}";
                if (cancelActor != null)
                {
                    await _approvalHistoryRepo.AddAsync(new ApprovalHistory
                    {
                        BookingId = booking.Id,
                        EmployeeId = cancelActor.EmployeeId,
                        ActorUserId = cancelActor.UserId,
                        ApprovalMode = ApprovalModes.Manual,
                        Status = ApprovalStatus.CancelledByStaff,
                        Comment = $"Quản lý hủy {roomNameDisplay}: {reasonDetail ?? reasonCode}",
                        DecidedAt = now
                    });
                }

                await _notificationRepo.AddAsync(new Domain.Entities.Notification
                {
                    UserId = booking.UserId,
                    Title = "Phòng trong đơn đặt bị hủy bởi quản lý/nhân sự",
                    Content = $"Phòng {room?.RoomCode ?? $"#{detail.RoomId}"} trong đơn #{booking.Id} cho hoạt động '{booking.ActivityName}' đã bị hủy bởi quản lý. Lý do: {reasonDetail ?? reasonCode}.",
                    Type = 1,
                    IsRead = false,
                    SentAt = now,
                    CreatedAt = now
                });
                await _unitOfWork.SaveChangesAsync();

                // Gửi email thông báo hủy phòng chi tiết tới người đặt
                await SendApprovalDetailEmailSafelyAsync(booking, detail, "Đã hủy bởi quản trị", reasonDetail ?? reasonCode);
            }

            return ApiResponse<bool>.SuccessResponse(
                true,
                activeDetails.Count == 0
                    ? $"Đã hủy cả đơn #{booking.Id} (không còn phòng nào còn hiệu lực)."
                    : $"Đã hủy 1 phòng trong đơn #{booking.Id}. Đơn còn {activeDetails.Count} phòng đang hiệu lực.");
        }

        private static string BuildDetailCancelNote(string reasonCode, string? reasonDetail)
        {
            var label = BookingCancelPolicy.GetReasonLabel(reasonCode);
            return string.IsNullOrWhiteSpace(reasonDetail) ? label : $"{label}: {reasonDetail}";
        }

        // ─────────────────────────────────────────────────────────────────
        // CHECK-IN (NHẬN PHÒNG)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<BookingResponseDto>> CheckInBookingAsync(int id, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;

            if (_currentUser.UserId == null)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Bạn cần đăng nhập để nhận phòng.");

            var booking = await _bookingRepo.GetByIdAsync(id, b => b.BookingDetails);
            if (booking == null)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Không tìm thấy đơn đặt phòng.");

            if (booking.UserId != _currentUser.UserId)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Bạn chỉ có thể nhận phòng cho đơn đặt của chính mình.");

            if (booking.CheckedInAt != null)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Đơn đã được nhận phòng trước đó.");

            if (booking.Status == "Đã hủy")
                return ApiResponse<BookingResponseDto>.ErrorResponse("Đơn đã bị hủy, không thể nhận phòng.");

            var isApproved = booking.Status == "Đã duyệt" || booking.Status == "Duyệt một phần";
            if (!isApproved)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Đơn chưa được duyệt, chưa thể nhận phòng.");

            var activeDetails = (booking.BookingDetails ?? new List<BookingDetail>())
                .Where(d => d.Status == "Đã duyệt" || d.Status == "Đang sử dụng")
                .ToList();
            if (activeDetails.Count == 0)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Đơn không còn chi tiết phòng nào ở trạng thái có thể nhận.");

            var startAt = GetBookingStartAt(booking);
            var windowError = BookingCheckInPolicy.ValidateWindow(startAt, now);
            if (windowError != null)
                return ApiResponse<BookingResponseDto>.ErrorResponse(windowError);

            // Atomic claim: chỉ một request check-in thành công (chống double check-in khi chạy đồng thời),
            // đồng thời tranh đua với tác vụ tự động hủy (no-show) đang chạy nền.
            var claimed = await _bookingRepo.UpdateIfAsync(
                b => b.Id == id
                   && b.CheckedInAt == null
                   && (b.Status == "Đã duyệt" || b.Status == "Duyệt một phần"),
                set => set
                    .SetProperty(b => b.CheckedInAt, now)
                    .SetProperty(b => b.UpdatedAt, now));

            if (claimed == 0)
                return ApiResponse<BookingResponseDto>.ErrorResponse("Không thể nhận phòng: đơn đã được xử lý bởi thao tác khác.");

            booking.CheckedInAt = now;

            // Khởi tạo phiên sử dụng cho từng chi tiết đã duyệt (tái sử dụng toàn bộ logic check-in hiện có:
            // cập nhật trạng thái chi tiết/đơn/phòng và tạo UsageSession kèm mã xác nhận).
            foreach (var detail in activeDetails.Where(d => d.Status == "Đã duyệt"))
            {
                await _usageService.CheckInAsync(new CheckInRequestDto
                {
                    BookingDetailId = detail.Id,
                    ActualCheckIn = now,
                    ActualGuestCount = detail.GuestCount,
                    StaffNote = "Sinh viên nhận phòng qua nút Nhận phòng",
                    InternalBookingCheckIn = true
                });
            }

            var fresh = await _bookingRepo.GetByIdAsync(id, b => b.BookingDetails);
            var dto = fresh != null ? await MapBookingAsync(fresh) : await MapBookingAsync(booking);

            return ApiResponse<BookingResponseDto>.SuccessResponse(dto, "Nhận phòng thành công!");
        }

        // ─────────────────────────────────────────────────────────────────
        // GET ROOM SCHEDULE
        // ─────────────────────────────────────────────────────────────────
        /// <summary>
        /// Tìm kiếm lịch phòng theo 2 chế độ dựa vào IsBookingByPeriod của loại phòng:
        ///   IsBookingByPeriod = true  → lọc theo ngày + StartPeriodId + EndPeriodId (tra bảng Periods lấy giờ).
        ///   IsBookingByPeriod = false → lọc theo ngày + StartTime + EndTime (TimeSpan).
        ///   Nếu không cung cấp filter → trả toàn bộ lịch trong ngày.
        /// </summary>
        public async Task<ApiResponse<RoomScheduleDto>> GetRoomScheduleAsync(int roomId, RoomScheduleQueryDto query)
        {
            // Load room kèm RoomType để đọc IsBookingByPeriod
            var room = await _roomRepo.GetByIdAsync(roomId, r => r.RoomType);
            if (room == null)
                return ApiResponse<RoomScheduleDto>.ErrorResponse("Không tìm thấy phòng.");

            var isBookingByPeriod = room.RoomType?.IsBookingByPeriod ?? false;
            // Ngày người dùng chọn là giờ Việt Nam (UTC+7); DB lưu UTC nên cửa sổ ngày
            // phải dịch về UTC để không lệch 7 giờ so với các API khác.
            var localDate = query.Date.Date;
            var startOfDay = DateTime.SpecifyKind(localDate.AddHours(-7), DateTimeKind.Utc);
            var endOfDay   = DateTime.SpecifyKind(localDate.AddDays(1).AddHours(-7), DateTimeKind.Utc);

            // Khung thời gian mặc định = cả ngày
            DateTime windowStart = startOfDay;
            DateTime windowEnd   = endOfDay;
            string   filterDesc  = "Toàn ngày";

            if (isBookingByPeriod)
            {
                // ── Chế độ theo Tiết ──────────────────────────────────────
                if (query.StartPeriodId.HasValue && query.EndPeriodId.HasValue)
                {
                    var startPeriod = await _periodRepo.GetByIdAsync(query.StartPeriodId.Value);
                    var endPeriod   = await _periodRepo.GetByIdAsync(query.EndPeriodId.Value);

                    if (startPeriod == null)
                        return ApiResponse<RoomScheduleDto>.ErrorResponse(
                            $"Không tìm thấy tiết học ID {query.StartPeriodId}.");
                    if (endPeriod == null)
                        return ApiResponse<RoomScheduleDto>.ErrorResponse(
                            $"Không tìm thấy tiết học ID {query.EndPeriodId}.");
                    if (startPeriod.StartTime > endPeriod.EndTime)
                        return ApiResponse<RoomScheduleDto>.ErrorResponse(
                            "Tiết bắt đầu phải trước tiết kết thúc.");

                    if (startPeriod.RoomTypeId.HasValue && startPeriod.RoomTypeId != room.RoomTypeId)
                        return ApiResponse<RoomScheduleDto>.ErrorResponse(
                            $"{startPeriod.Name} không thuộc lịch tiết của phòng này.");
                    if (endPeriod.RoomTypeId.HasValue && endPeriod.RoomTypeId != room.RoomTypeId)
                        return ApiResponse<RoomScheduleDto>.ErrorResponse(
                            $"{endPeriod.Name} không thuộc lịch tiết của phòng này.");

                    // Chuyển giờ tiết → datetime thực (UTC)
                    windowStart = DateTime.SpecifyKind(localDate.Add(startPeriod.StartTime).AddHours(-7), DateTimeKind.Utc);
                    windowEnd   = DateTime.SpecifyKind(localDate.Add(endPeriod.EndTime).AddHours(-7), DateTimeKind.Utc);
                    filterDesc  = $"{startPeriod.Name} → {endPeriod.Name}";
                }
                // Nếu không truyền period → giữ nguyên toàn ngày
            }
            else
            {
                // ── Chế độ theo Giờ ───────────────────────────────────────
                if (query.StartTime.HasValue && query.EndTime.HasValue)
                {
                    if (query.StartTime >= query.EndTime)
                        return ApiResponse<RoomScheduleDto>.ErrorResponse(
                            "Giờ bắt đầu phải trước giờ kết thúc.");

                    windowStart = DateTime.SpecifyKind(localDate.Add(query.StartTime.Value).AddHours(-7), DateTimeKind.Utc);
                    windowEnd   = DateTime.SpecifyKind(localDate.Add(query.EndTime.Value).AddHours(-7), DateTimeKind.Utc);
                    filterDesc  = $"{query.StartTime:hh\\:mm} → {query.EndTime:hh\\:mm}";
                }
                // Nếu không truyền time → giữ nguyên toàn ngày
            }

            // Truy vấn BookingDetails có lịch trùng với [windowStart, windowEnd)
            var details = await _bookingDetailRepo.FindAsync(
                bd => bd.RoomId == roomId
                   && bd.Status != "Từ chối"
                   && bd.Status != "Đã hủy"
                   && bd.StartAt < windowEnd
                   && bd.EndAt   > windowStart,
                bd => bd.Booking,
                bd => bd.Booking.User,
                bd => bd.StartPeriod,
                bd => bd.EndPeriod
            );

            var scheduleItems = details.Select(bd => new RoomScheduleItemDto
            {
                BookingDetailId = bd.Id,
                BookingId       = bd.BookingId,
                RoomId          = room.Id,
                RoomName        = room.Name,
                RoomCode        = room.RoomCode,
                ActivityName    = bd.Booking?.ActivityName,
                Purpose         = bd.Purpose ?? bd.Booking?.Purpose,
                StartAt         = bd.StartAt,
                EndAt           = bd.EndAt,
                StartPeriodId   = bd.StartPeriodId,
                StartPeriodName = bd.StartPeriod?.Name,
                EndPeriodId     = bd.EndPeriodId,
                EndPeriodName   = bd.EndPeriod?.Name,
                GuestCount      = bd.GuestCount,
                Status          = bd.Status,
                BookedByName    = bd.Booking?.User?.FullName ?? bd.Booking?.User?.UserName,
                RepresentativeName = ExtractRepresentativeName(bd.Booking)
            }).OrderBy(s => s.StartAt).ToList();

            var dto = new RoomScheduleDto
            {
                RoomId           = room.Id,
                RoomName         = room.Name,
                RoomCode         = room.RoomCode,
                RoomStatus       = room.Status,
                IsBookingByPeriod = isBookingByPeriod,
                QueryDate        = localDate,
                Schedules        = scheduleItems
            };

            return ApiResponse<RoomScheduleDto>.SuccessResponse(dto,
                $"Lịch phòng {room.Name} ngày {localDate:dd/MM/yyyy} | {filterDesc}");
        }


        // ─────────────────────────────────────────────────────────────────
        // GET SCHEDULES FOR A DATE RANGE (day / week / month view)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<IEnumerable<RoomScheduleItemDto>>> GetSchedulesAsync(
            DateTime fromDate, DateTime toDate)
        {
            var from = fromDate.Date;
            var to = toDate.Date;
            if (to < from) (from, to) = (to, from);
            // Giới hạn khoảng truy vấn để tránh tải quá nhiều dữ liệu trong một request.
            if ((to - from).TotalDays > 62) to = from.AddDays(62);

            var windowStart = DateTime.SpecifyKind(from.AddHours(-7), DateTimeKind.Utc);
            var windowEnd   = DateTime.SpecifyKind(to.AddDays(1).AddHours(-7), DateTimeKind.Utc);

            var details = await _bookingDetailRepo.FindAsync(
                bd => bd.Status != "Từ chối"
                   && bd.Status != "Đã hủy"
                   && bd.StartAt < windowEnd
                   && bd.EndAt   > windowStart,
                bd => bd.Room,
                bd => bd.Booking,
                bd => bd.Booking.User,
                bd => bd.StartPeriod,
                bd => bd.EndPeriod
            );

            var items = details
                .Where(bd => bd.Room != null)
                .Select(bd => new RoomScheduleItemDto
                {
                    BookingDetailId = bd.Id,
                    BookingId       = bd.BookingId,
                    RoomId          = bd.RoomId,
                    RoomName        = bd.Room.Name,
                    RoomCode        = bd.Room.RoomCode,
                    ActivityName    = bd.Booking?.ActivityName,
                    Purpose         = bd.Purpose ?? bd.Booking?.Purpose,
                    StartAt         = bd.StartAt,
                    EndAt           = bd.EndAt,
                    StartPeriodId   = bd.StartPeriodId,
                    StartPeriodName = bd.StartPeriod?.Name,
                    EndPeriodId     = bd.EndPeriodId,
                    EndPeriodName   = bd.EndPeriod?.Name,
                    GuestCount      = bd.GuestCount,
                    Status          = bd.Status,
                    BookedByName    = bd.Booking?.User?.FullName ?? bd.Booking?.User?.UserName,
                    RepresentativeName = ExtractRepresentativeName(bd.Booking)
                })
                .OrderBy(s => s.StartAt)
                .ThenBy(s => s.RoomCode)
                .ToList();

            return ApiResponse<IEnumerable<RoomScheduleItemDto>>.SuccessResponse(
                items,
                $"Lịch đặt phòng từ {from:dd/MM/yyyy} đến {to:dd/MM/yyyy}");
        }

        private static string? ExtractRepresentativeName(Domain.Entities.Booking? booking)
        {
            if (booking == null) return null;

            // 1. Kiểm tra Note: "Đăng ký thủ công tại quầy cho Nguyễn Văn D (2001230004)"
            if (!string.IsNullOrWhiteSpace(booking.Note))
            {
                var match = System.Text.RegularExpressions.Regex.Match(booking.Note, @"(?:cho|dùm|hộ)\s+([^\(\r\n]+?)(?:\s*\(|\s*$)");
                if (match.Success)
                {
                    var name = match.Groups[1].Value.Trim();
                    if (!string.IsNullOrEmpty(name)) return name;
                }
            }

            // 2. Kiểm tra ActivityName: "Đặt phòng trực tiếp (Nguyễn Văn D)"
            if (!string.IsNullOrWhiteSpace(booking.ActivityName))
            {
                var match = System.Text.RegularExpressions.Regex.Match(booking.ActivityName, @"\(([^)]+)\)");
                if (match.Success)
                {
                    var name = match.Groups[1].Value.Trim();
                    if (!string.IsNullOrEmpty(name) && !name.Equals("Thư viện", StringComparison.OrdinalIgnoreCase))
                    {
                        return name;
                    }
                }
            }

            // 3. Mặc định là tên người dùng của đơn đặt phòng
            return booking.User?.FullName ?? booking.User?.UserName;
        }

        // ─────────────────────────────────────────────────────────────────
        // UPDATE ROOM STATUS
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> UpdateRoomStatusAsync(int roomId, UpdateRoomStatusDto request)
        {
            var isStaff = _currentUser.IsAdmin
                || (_currentUser.Role == "Employee" || _currentUser.Role == "Manager")
                || _currentUser.Role == "quan-tri"
                || _currentUser.Role == "Quản trị viên";

            if (!isStaff)
                return ApiResponse<bool>.ErrorResponse("Bạn không có quyền cập nhật trạng thái phòng.");

            if (string.IsNullOrWhiteSpace(request?.Status))
                return ApiResponse<bool>.ErrorResponse("Trạng thái phòng không được để trống.");

            var rawStatus = request.Status.Trim();
            var allowedStatuses = new[] { "Trống", "Đang sử dụng", "Bảo trì", "Available", "InUse", "Maintenance" };
            var matchedStatus = allowedStatuses.FirstOrDefault(s => string.Equals(s, rawStatus, StringComparison.OrdinalIgnoreCase));
            if (matchedStatus == null)
                return ApiResponse<bool>.ErrorResponse(
                    "Trạng thái không hợp lệ. Chỉ chấp nhận: Trống, Đang sử dụng, Bảo trì.");

            var room = await _roomRepo.GetByIdAsync(roomId, r => r.RoomType);
            if (room == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy phòng.");

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                if (room.RoomType?.DepartmentId != _currentUser.DepartmentId.Value)
                {
                    return ApiResponse<bool>.ErrorResponse("Bạn chỉ có quyền cập nhật trạng thái phòng thuộc đơn vị của mình.");
                }
            }

            var standardizedStatus = matchedStatus switch
            {
                "Trống" or "Available" => RoomStatuses.Available,
                "Đang sử dụng" or "InUse" => RoomStatuses.InUse,
                "Bảo trì" or "Maintenance" => RoomStatuses.Maintenance,
                _ => RoomStatuses.Available
            };

            if (standardizedStatus == RoomStatuses.Available || standardizedStatus == RoomStatuses.InUse)
            {
                var roomEquips = await _unitOfWork.Repository<RoomEquipment>().FindAsync(
                    re => re.RoomId == roomId && !re.IsDeleted,
                    re => re.Equipment
                );
                var maintEquips = roomEquips.Where(re =>
                    HUIT_RoMan.Application.Modules.Room.Services.RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                    (re.Equipment != null && HUIT_RoMan.Application.Modules.Room.Services.EquipmentService.IsUnderMaintenance(re.Equipment.Status))
                ).ToList();

                if (maintEquips.Any())
                {
                    var names = string.Join(", ", maintEquips.Select(e => e.Equipment?.Name ?? "Thiết bị").Distinct());
                    return ApiResponse<bool>.ErrorResponse(
                        $"Không thể chuyển phòng sang trạng thái Sẵn sàng vì phòng đang có thiết bị bảo trì/hỏng hóc ({names}). Vui lòng sửa chữa hoặc thu hồi thiết bị trước khi mở lại phòng.");
                }
            }

            if (standardizedStatus == RoomStatuses.Available)
            {
                var activeSessions = await _usageRepo.FindAsync(
                    s => !s.IsDeleted
                      && s.Status == "Đang sử dụng"
                      && s.BookingDetail != null
                      && s.BookingDetail.RoomId == roomId,
                    s => s.BookingDetail);

                if (activeSessions.Any())
                {
                    standardizedStatus = RoomStatuses.InUse;
                }
            }

            room.Status = standardizedStatus;

            _roomRepo.Update(room);
            await _unitOfWork.SaveChangesAsync();

            var statusLabel = standardizedStatus switch
            {
                RoomStatuses.Available => "Sẵn sàng",
                RoomStatuses.InUse => "Đang sử dụng",
                RoomStatuses.Maintenance => "Đang bảo trì",
                _ => standardizedStatus
            };

            return ApiResponse<bool>.SuccessResponse(true, $"Cập nhật trạng thái phòng thành '{statusLabel}' thành công.");
        }

        // ─────────────────────────────────────────────────────────────────
        // GET PERIODS
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<IEnumerable<PeriodDto>>> GetPeriodsAsync(int? roomTypeId = null)
        {
            var periods = await _periodRepo.GetAllAsync(p => p.RoomType);
            var dtos = periods
                .Where(p => !roomTypeId.HasValue || p.RoomTypeId == roomTypeId)
                .Select(p => new PeriodDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    StartTime = p.StartTime,
                    EndTime = p.EndTime,
                    RoomTypeId = p.RoomTypeId,
                    RoomTypeName = p.RoomType?.Name
                })
                .OrderBy(p => p.RoomTypeId)
                .ThenBy(p => p.StartTime)
                .ToList();

            return ApiResponse<IEnumerable<PeriodDto>>.SuccessResponse(dtos);
        }

        // ─────────────────────────────────────────────────────────────────
        // PRIVATE HELPERS
        // ─────────────────────────────────────────────────────────────────
        /// <summary>Phòng thuộc đơn vị Thư viện (áp dụng giờ phục vụ cấu hình).</summary>
        private static bool IsLibraryRoom(Domain.Entities.Room room) =>
            string.Equals(room.RoomType?.Department?.Type, "Library", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// DB có thể lưu trạng thái phòng bằng tiếng Việt hoặc tiếng Anh
        /// (dữ liệu seed và API cập nhật trạng thái dùng cả hai).
        /// </summary>
        private static bool IsRoomUnderMaintenance(string? status)
        {
            if (string.IsNullOrWhiteSpace(status)) return false;
            var normalized = status.Trim();
            return normalized.Equals("Bảo trì", StringComparison.OrdinalIgnoreCase)
                || normalized.Equals("Maintenance", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Thời điểm bắt đầu đặt phòng T = StartAt sớm nhất trong các chi tiết còn hiệu lực
        /// (không tính chi tiết đã từ chối / đã hủy).
        /// </summary>
        private static DateTime GetBookingStartAt(Domain.Entities.Booking booking)
        {
            var activeStarts = (booking.BookingDetails ?? new List<BookingDetail>())
                .Where(d => d.Status != "Từ chối" && d.Status != "Đã hủy")
                .Select(d => d.StartAt)
                .ToList();

            if (activeStarts.Count == 0)
            {
                activeStarts = (booking.BookingDetails ?? new List<BookingDetail>())
                    .Select(d => d.StartAt)
                    .ToList();
            }

            var start = activeStarts.Count > 0 ? activeStarts.Min() : booking.RequestedAt;
            return DateTime.SpecifyKind(start, DateTimeKind.Utc);
        }

        private async Task<BookingResponseDto> MapBookingAsync(Domain.Entities.Booking booking)
        {
            var detailDtos = new List<BookingDetailResponseDto>();

            foreach (var bd in booking.BookingDetails ?? new List<BookingDetail>())
            {
                var room = await _roomRepo.GetByIdAsync(bd.RoomId);
                var startPeriod = bd.StartPeriodId.HasValue ? await _periodRepo.GetByIdAsync(bd.StartPeriodId.Value) : null;
                var endPeriod = bd.EndPeriodId.HasValue ? await _periodRepo.GetByIdAsync(bd.EndPeriodId.Value) : null;

                detailDtos.Add(new BookingDetailResponseDto
                {
                    Id = bd.Id,
                    RoomId = bd.RoomId,
                    RoomName = room?.Name,
                    RoomCode = room?.RoomCode,
                    StartAt = bd.StartAt,
                    EndAt = bd.EndAt,
                    StartPeriodId = bd.StartPeriodId,
                    StartPeriodName = startPeriod?.Name,
                    EndPeriodId = bd.EndPeriodId,
                    EndPeriodName = endPeriod?.Name,
                    GuestCount = bd.GuestCount,
                    Purpose = bd.Purpose,
                    Status = bd.Status,
                    RejectionReason = bd.RejectionReason,
                    CreatedAt = bd.CreatedAt,
                    ApprovedByUserId = bd.ApprovedByUserId,
                    ApprovedByName = await ResolveApproverNameAsync(
                        bd.ApprovedByUserId, bd.ApprovalMode, booking),
                    ApprovedAt = bd.ApprovedAt,
                    ApprovalMode = bd.ApprovalMode
                });
            }

            var startAt = GetBookingStartAt(booking);
            var isCheckedIn = booking.CheckedInAt != null;
            var isApproved = booking.Status == "Đã duyệt" || booking.Status == "Duyệt một phần";

            CheckInWindowDto? checkInWindow = null;
            if (isApproved && !isCheckedIn && booking.Status != "Đã hủy")
            {
                checkInWindow = new CheckInWindowDto
                {
                    StartAt = startAt,
                    OpensAt = startAt - BookingCheckInPolicy.OpenBeforeStart,
                    DeadlineAt = startAt,
                    State = BookingCheckInPolicy.Evaluate(startAt, DateTime.UtcNow).ToString(),
                    ServerTime = DateTime.UtcNow
                };
            }

            return new BookingResponseDto
            {
                Id = booking.Id,
                ActivityName = booking.ActivityName,
                Purpose = booking.Purpose,
                GuestCount = booking.GuestCount,
                Status = booking.Status,
                RejectionReason = booking.RejectionReason,
                Note = booking.Note,
                RequestedAt = booking.RequestedAt,
                CreatedAt = booking.CreatedAt,
                UserId = booking.UserId,
                UserName = booking.User?.UserName,
                UserFullName = booking.User?.FullName ?? booking.User?.UserName,
                CheckedInAt = booking.CheckedInAt,
                CancelReason = booking.CancelReason,
                CancelReasonDetail = booking.CancelReasonDetail,
                CancelSource = booking.CancelSource,
                CheckInWindow = checkInWindow,
                ApprovedByUserId = booking.ApprovedByUserId,
                ApprovedByName = await ResolveApproverNameAsync(
                    booking.ApprovedByUserId, booking.ApprovalMode, booking),
                ApprovedAt = booking.ApprovedAt,
                ApprovalMode = booking.ApprovalMode,
                Details = detailDtos
            };
        }

        /// <summary>
        /// Tên người duyệt để hiển thị: tài khoản hệ thống luôn dùng tên cố định,
        /// tài khoản thật lấy theo hồ sơ đã nạp — không suy đoán người khác.
        /// </summary>
        private async Task<string?> ResolveApproverNameAsync(
            int? approvedByUserId,
            string? approvalMode,
            Domain.Entities.Booking booking)
        {
            if (!approvedByUserId.HasValue) return null;
            if (approvalMode == ApprovalModes.Auto) return SystemAccounts.AutoApproveDisplayName;

            if (booking.ApprovedByUserId == approvedByUserId && booking.ApprovedByUser != null)
                return booking.ApprovedByUser.FullName ?? booking.ApprovedByUser.UserName;

            var user = await _userRepo.GetByIdAsync(approvedByUserId.Value);
            return user?.FullName ?? user?.UserName;
        }

        private async Task<List<BookingResponseDto>> MapBookingListAsync(IEnumerable<Domain.Entities.Booking> bookings)
        {
            var result = new List<BookingResponseDto>();
            foreach (var b in bookings.OrderByDescending(b => b.CreatedAt))
                result.Add(await MapBookingAsync(b));
            return result;
        }

        public async Task<ApiResponse<IEnumerable<BookingResponseDto>>> SearchBookingsAsync(
            string? keyword,
            string? status,
            DateTime? fromDate,
            DateTime? toDate,
            int? roomId)
        {
            var bookings = await _bookingRepo.GetAllAsync(
                b => b.User,
                b => b.BookingDetails,
                b => b.ApprovedByUser);

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                var deptId = _currentUser.DepartmentId.Value;
                var deptRooms = (await _roomRepo.FindAsync(r => r.RoomType != null && r.RoomType.DepartmentId == deptId))
                    .Select(r => r.Id).ToHashSet();

                bookings = bookings.Where(b =>
                    b.BookingDetails != null && b.BookingDetails.Any(d => deptRooms.Contains(d.RoomId))).ToList();
            }

            var query = bookings.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
            {
                query = query.Where(b => string.Equals(b.Status, status, StringComparison.OrdinalIgnoreCase));
            }

            if (fromDate.HasValue)
            {
                var f = fromDate.Value.ToUniversalTime();
                query = query.Where(b => b.RequestedAt >= f);
            }

            if (toDate.HasValue)
            {
                var t = toDate.Value.ToUniversalTime();
                query = query.Where(b => b.RequestedAt <= t);
            }

            if (roomId.HasValue && roomId.Value > 0)
            {
                query = query.Where(b => b.BookingDetails != null && b.BookingDetails.Any(d => d.RoomId == roomId.Value));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim().ToLower();
                query = query.Where(b =>
                    b.Id.ToString() == term ||
                    $"#{b.Id}".Contains(term) ||
                    (b.ActivityName != null && b.ActivityName.ToLower().Contains(term)) ||
                    (b.Purpose != null && b.Purpose.ToLower().Contains(term)) ||
                    (b.User != null && (
                        (b.User.FullName != null && b.User.FullName.ToLower().Contains(term)) ||
                        (b.User.CardCode != null && b.User.CardCode.ToLower().Contains(term)) ||
                        (b.User.UserName != null && b.User.UserName.ToLower().Contains(term)) ||
                        (b.User.Email != null && b.User.Email.ToLower().Contains(term))
                    ))
                );
            }

            var dtos = await MapBookingListAsync(query);
            return ApiResponse<IEnumerable<BookingResponseDto>>.SuccessResponse(dtos);
        }

        /// <summary>Người đang đăng nhập + hồ sơ nhân sự của họ (nếu có). Không suy đoán người khác.</summary>
        private sealed record ApprovalActor(int UserId, int? EmployeeId);

        private async Task<ApprovalActor?> GetCurrentApprovalActorAsync()
        {
            if (!_currentUser.UserId.HasValue) return null;

            var emp = (await _employeeRepo.FindAsync(e => e.UserId == _currentUser.UserId.Value)).FirstOrDefault();
            return new ApprovalActor(_currentUser.UserId.Value, emp?.Id);
        }

        /// <summary>Nhận diện lỗi unique index (UserId, IdempotencyKey) từ bất kỳ provider nào.</summary>
        private static bool IsIdempotencyKeyViolation(DbUpdateException ex)
        {
            var cursor = ex.InnerException ?? (Exception)ex;
            while (cursor != null)
            {
                if (cursor.Message.Contains("IX_Bookings_UserId_IdempotencyKey", StringComparison.OrdinalIgnoreCase)
                    || cursor.Message.Contains("IdempotencyKey"))
                    return true;
                cursor = cursor.InnerException;
            }
            return false;
        }

        /// <summary>
        /// Hạn mức 2 lượt mượn/tuần cho sinh viên: đếm các đơn (trừ "Từ chối"/"Đã hủy")
        /// có lượt mượn rơi vào cùng tuần Thứ Hai–Chủ Nhật giờ VN với yêu cầu mới,
        /// tính theo user được đặt hộ (targetUserId). Trả về thông báo lỗi, hoặc null nếu còn hạn mức.
        /// </summary>
        private async Task<string?> EnforceStudentWeeklyQuotaAsync(int targetUserId, List<BookingDetailItemDto> details)
        {
            var (weekStartUtc, weekEndUtc) = BookingQuotaPolicy.GetVietnamWeekRangeUtc(details.Min(d => d.StartAt));

            var usedDetails = await _bookingDetailRepo.FindAsync(bd =>
                bd.Booking.UserId == targetUserId
                && bd.Status != "Từ chối"
                && bd.Status != "Đã hủy"
                && bd.StartAt >= weekStartUtc
                && bd.StartAt < weekEndUtc);

            var usedBookings = usedDetails.Select(bd => bd.BookingId).Distinct().Count();
            if (usedBookings < BookingQuotaPolicy.MaxBookingsPerWeek)
                return null;

            var wsLocal = weekStartUtc.AddHours(BookingQuotaPolicy.VietnamUtcOffsetHours);
            var weLocal = weekEndUtc.AddHours(BookingQuotaPolicy.VietnamUtcOffsetHours);
            return $"Hạn mức của sinh viên là {BookingQuotaPolicy.MaxBookingsPerWeek} lượt mượn mỗi tuần. " +
                   $"Bạn đã dùng hết hạn mức cho tuần từ {wsLocal:dd/MM} đến {weLocal.AddDays(-1):dd/MM}. Vui lòng chọn khung giờ ở tuần sau.";
        }

        /// <summary>
        /// FIFO: yêu cầu trùng lịch với đơn có trước bị từ chối — lưu thành đơn "Từ chối"
        /// kèm mã luật trong RejectionReason, gửi notification và email gợi ý.
        /// Không ghi ApprovalHistory vì đây là chặn validate đầu vào, không phải quyết định duyệt.
        /// </summary>
        private async Task RejectRequestForScheduleConflictAsync(
            int targetUserId,
            CreateBookingDto request,
            string conflictReason)
        {
            var now = DateTime.UtcNow;
            var booking = new Domain.Entities.Booking
            {
                ActivityName = request.ActivityName,
                Purpose = request.Purpose,
                GuestCount = request.GuestCount,
                Note = request.Note ?? "",
                Status = "Từ chối",
                RejectionReason = conflictReason,
                UserId = targetUserId,
                RequestedAt = now,
                CreatedAt = now
            };
            await _bookingRepo.AddAsync(booking);

            foreach (var detail in request.Details)
            {
                await _bookingDetailRepo.AddAsync(new BookingDetail
                {
                    Booking = booking,
                    RoomId = detail.RoomId,
                    StartAt = detail.StartAt,
                    EndAt = detail.EndAt,
                    StartPeriodId = detail.StartPeriodId,
                    EndPeriodId = detail.EndPeriodId,
                    GuestCount = detail.GuestCount > 0 ? detail.GuestCount : request.GuestCount,
                    Purpose = detail.Purpose ?? request.Purpose,
                    Status = "Từ chối",
                    RejectionReason = conflictReason,
                    CreatedAt = now
                });
            }
            await _unitOfWork.SaveChangesAsync();

            var suggestion = "Vui lòng chọn phòng hoặc khung giờ khác không trùng lịch.";
            await _notificationRepo.AddAsync(new Domain.Entities.Notification
            {
                UserId = targetUserId,
                Title = "Đơn đặt phòng bị từ chối",
                Content = $"Đơn '{request.ActivityName}' bị từ chối do trùng lịch ({conflictReason}). {suggestion}",
                Type = 1,
                IsRead = false,
                SentAt = now,
                CreatedAt = now
            });
            await _unitOfWork.SaveChangesAsync();

            await SendConflictRejectionEmailAsync(booking, $"{conflictReason} {suggestion}");
        }

        private async Task SendConflictRejectionEmailAsync(Domain.Entities.Booking booking, string reason)
        {
            if (_emailService == null) return;

            try
            {
                var user = booking.User ?? await _userRepo.GetByIdAsync(booking.UserId);
                if (user == null || string.IsNullOrWhiteSpace(user.Email)) return;

                var details = booking.BookingDetails?.ToList()
                    ?? (await _bookingDetailRepo.FindAsync(d => d.BookingId == booking.Id, d => d.Room)).ToList();
                var rooms = details
                    .Select(d => d.Room?.Name ?? $"Phòng #{d.RoomId}")
                    .Distinct()
                    .ToList();
                var roomSummary = rooms.Count > 0 ? string.Join(", ", rooms) : null;
                var startAt = details.OrderBy(d => d.StartAt).Select(d => (DateTime?)d.StartAt).FirstOrDefault();
                var endAt = details.OrderByDescending(d => d.EndAt).Select(d => (DateTime?)d.EndAt).FirstOrDefault();

                await _emailService.SendBookingApprovalEmailAsync(
                    user.Email,
                    user.FullName ?? user.UserName ?? "Quý người dùng",
                    booking.Id,
                    booking.ActivityName,
                    "Từ chối",
                    reason,
                    roomSummary,
                    startAt,
                    endAt,
                    null);
            }
            catch
            {
                // Email lỗi không được làm hỏng phản hồi từ chối
            }
        }

        private async Task<int?> GetEmployeeIdForUserAsync(int userId)
        {
            var emp = (await _employeeRepo.FindAsync(e => e.UserId == userId)).FirstOrDefault();
            return emp?.Id;
        }

        private async Task<int?> GetSystemApproverUserIdAsync()
        {
            var user = await _userRepo.FirstOrDefaultAsync(u => u.UserName == SystemAccounts.AutoApproveUserName);
            return user?.Id;
        }

        /// <summary>
        /// Phần việc sau khi trạng thái duyệt đã lưu: ghi lịch sử, thông báo người đặt,
        /// tạo phiên nhận phòng kèm mã xác nhận và gửi email. Dùng chung cho duyệt tay
        /// và duyệt tự động để hai luồng luôn cho ra cùng một kết quả.
        /// </summary>
        private async Task ApplyApprovalSideEffectsAsync(
            Domain.Entities.Booking booking,
            string decision,
            string? rejectionReason,
            int actorUserId,
            int? actorEmployeeId,
            string approvalMode,
            string historyComment,
            DateTime decidedAt)
        {
            var notifTitle = booking.Status switch
            {
                "Đã duyệt" => "Đơn đặt phòng đã được duyệt",
                "Từ chối" => "Đơn đặt phòng bị từ chối",
                "Duyệt một phần" => "Đơn đặt phòng được duyệt một phần",
                BookingStatuses.PendingSecondApproval => "Đơn đặt phòng đã qua duyệt cấp 1",
                _ => "Cập nhật trạng thái đơn đặt phòng"
            };
            var notifContent = booking.Status switch
            {
                "Đã duyệt" => $"Đơn #{booking.Id} cho hoạt động '{booking.ActivityName}' đã được duyệt thành công.",
                "Từ chối" => $"Đơn #{booking.Id} cho hoạt động '{booking.ActivityName}' đã bị từ chối. Lý do: {rejectionReason ?? "Không có lý do cụ thể"}",
                "Duyệt một phần" => $"Đơn #{booking.Id} cho hoạt động '{booking.ActivityName}' đã được duyệt một số phòng yêu cầu.",
                BookingStatuses.PendingSecondApproval => $"Đơn #{booking.Id} cho hoạt động '{booking.ActivityName}' đã được duyệt cấp 1 và đang chờ phê duyệt cấp 2.",
                _ => $"Đơn #{booking.Id} đã chuyển sang trạng thái '{booking.Status}'."
            };

            var historyStatus = booking.Status switch
            {
                "Đã duyệt" => ApprovalStatus.Approved,
                "Từ chối" => ApprovalStatus.Rejected,
                "Duyệt một phần" => ApprovalStatus.PartiallyApproved,
                _ => ApprovalStatus.Approved
            };

            await _approvalHistoryRepo.AddAsync(new ApprovalHistory
            {
                BookingId = booking.Id,
                EmployeeId = actorEmployeeId,
                ActorUserId = actorUserId,
                ApprovalMode = approvalMode,
                Status = historyStatus,
                Comment = historyComment,
                Level = booking.Status == BookingStatuses.PendingSecondApproval ? 1 : (int?)null,
                DecidedAt = decidedAt
            });

            await _notificationRepo.AddAsync(new Domain.Entities.Notification
            {
                UserId = booking.UserId,
                Title = notifTitle,
                Content = notifContent,
                Type = 1,
                IsRead = false,
                SentAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
            await _unitOfWork.SaveChangesAsync();

            // Tạo UsageSession với ConfirmationCode ngay khi duyệt để người dùng có mã nhận phòng ngay lập tức.
            // Đơn chờ duyệt cấp 2 vẫn tạo phiên cho các phòng đã được duyệt hẳn.
            var generatedCodes = new List<string>();
            if (booking.Status == "Đã duyệt" || booking.Status == "Duyệt một phần" || booking.Status == BookingStatuses.PendingSecondApproval)
            {
                foreach (var detail in booking.BookingDetails.Where(d => d.Status == "Đã duyệt"))
                {
                    var existingSessions = await _usageRepo.FindAsync(s => s.BookingDetailId == detail.Id);
                    var session = existingSessions.FirstOrDefault();
                    if (session == null)
                    {
                        string code;
                        do
                        {
                            code = $"HUIT-{new Random().Next(10000, 99999)}";
                        } while (await _usageRepo.FirstOrDefaultAsync(s => s.ConfirmationCode == code) != null);

                        session = new UsageSession
                        {
                            BookingDetailId = detail.Id,
                            UserId = booking.UserId,
                            Status = "Chờ nhận phòng",
                            ConfirmationCode = code,
                            CreatedAt = DateTime.UtcNow
                        };
                        await _usageRepo.AddAsync(session);
                        generatedCodes.Add(code);
                    }
                    else if (!string.IsNullOrWhiteSpace(session.ConfirmationCode))
                    {
                        generatedCodes.Add(session.ConfirmationCode);
                    }
                }
                await _unitOfWork.SaveChangesAsync();
            }

            var checkInCodeSummary = generatedCodes.Count > 0 ? string.Join(", ", generatedCodes.Distinct()) : null;

            // Gửi email thông báo kết quả duyệt (chạy an toàn trên cùng luồng)
            await SendApprovalEmailSafelyAsync(booking, decision, rejectionReason, checkInCodeSummary);
        }

        /// <summary>Duyệt toàn bộ đơn đang chờ trong phạm vi quản lý (dùng sau khi bật tự động duyệt hoặc duyệt thủ công).</summary>
        public async Task<ApiResponse<BulkApproveResultDto>> ApprovePendingBookingsAsync()
        {
            if (!_currentUser.IsStaff)
                return ApiResponse<BulkApproveResultDto>.ErrorResponse("Chỉ quản lý hoặc quản trị viên/nhân sự được duyệt hàng loạt.");

            var pending = (await _bookingRepo.FindAsync(
                b => b.Status == "Chờ duyệt", b => b.BookingDetails)).ToList();

            if (!_currentUser.IsAdmin && _currentUser.DepartmentId.HasValue)
            {
                var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                var deptRoomIds = rooms
                    .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                    .Select(r => r.Id)
                    .ToHashSet();

                pending = pending
                    .Where(b => b.BookingDetails.Any(d => deptRoomIds.Contains(d.RoomId)))
                    .ToList();
            }

            var result = new BulkApproveResultDto();
            foreach (var booking in pending.OrderBy(b => b.Id))
            {
                try
                {
                    var response = await ApproveBookingAsync(booking.Id, new ApproveBookingDto { Decision = "Đã duyệt" });
                    if (response.Success)
                    {
                        result.ApprovedCount++;
                    }
                    else
                    {
                        result.FailedCount++;
                        result.Failures.Add(new BulkApproveItemFailureDto
                        {
                            BookingId = booking.Id,
                            ActivityName = booking.ActivityName,
                            Reason = response.Message ?? "Lỗi không xác định khi duyệt đơn."
                        });
                    }
                }
                catch (Exception ex)
                {
                    result.FailedCount++;
                    result.Failures.Add(new BulkApproveItemFailureDto
                    {
                        BookingId = booking.Id,
                        ActivityName = booking.ActivityName,
                        Reason = ex.Message
                    });
                }
            }

            return ApiResponse<BulkApproveResultDto>.SuccessResponse(
                result, $"Đã duyệt {result.ApprovedCount} đơn đang chờ{(result.FailedCount > 0 ? $", {result.FailedCount} đơn lỗi/không thể duyệt." : ".")}");
        }

        /// <summary>Từ chối / Hủy toàn bộ đơn đang chờ trong phạm vi quản lý.</summary>
        public async Task<ApiResponse<BulkRejectResultDto>> RejectPendingBookingsAsync(BulkRejectPendingRequestDto request)
        {
            if (!_currentUser.IsStaff)
                return ApiResponse<BulkRejectResultDto>.ErrorResponse("Bạn không có quyền từ chối đơn hàng loạt.");

            var reason = string.IsNullOrWhiteSpace(request?.Reason)
                ? "Quản lý từ chối duyệt toàn bộ đơn đang chờ"
                : request.Reason.Trim();

            var pending = (await _bookingRepo.FindAsync(
                b => b.Status == "Chờ duyệt", b => b.BookingDetails)).ToList();

            if (!_currentUser.IsAdmin && _currentUser.DepartmentId.HasValue)
            {
                var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
                var deptRoomIds = rooms
                    .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                    .Select(r => r.Id)
                    .ToHashSet();

                pending = pending
                    .Where(b => b.BookingDetails.Any(d => deptRoomIds.Contains(d.RoomId)))
                    .ToList();
            }

            var result = new BulkRejectResultDto();
            foreach (var booking in pending.OrderBy(b => b.Id))
            {
                try
                {
                    var response = await ApproveBookingAsync(booking.Id, new ApproveBookingDto
                    {
                        Decision = "Từ chối",
                        RejectionReason = reason
                    });
                    if (response.Success)
                    {
                        result.RejectedCount++;
                    }
                    else
                    {
                        result.FailedCount++;
                        result.Failures.Add(new BulkApproveItemFailureDto
                        {
                            BookingId = booking.Id,
                            ActivityName = booking.ActivityName,
                            Reason = response.Message ?? "Lỗi không xác định khi từ chối đơn."
                        });
                    }
                }
                catch (Exception ex)
                {
                    result.FailedCount++;
                    result.Failures.Add(new BulkApproveItemFailureDto
                    {
                        BookingId = booking.Id,
                        ActivityName = booking.ActivityName,
                        Reason = ex.Message
                    });
                }
            }

            return ApiResponse<BulkRejectResultDto>.SuccessResponse(
                result, $"Đã từ chối/hủy {result.RejectedCount} đơn đang chờ{(result.FailedCount > 0 ? $", {result.FailedCount} đơn lỗi." : ".")}");
        }

        /// <summary>Hủy duyệt hàng loạt các đơn đã chọn (dành cho quản lý/nhân sự).</summary>
        public async Task<ApiResponse<BulkCancelResultDto>> BulkCancelBookingsAsync(BulkCancelBookingsRequestDto request)
        {
            if (!_currentUser.IsStaff)
                return ApiResponse<BulkCancelResultDto>.ErrorResponse("Bạn không có quyền hủy đơn hàng loạt.");

            if (request == null || request.BookingIds == null || request.BookingIds.Count == 0)
                return ApiResponse<BulkCancelResultDto>.ErrorResponse("Vui lòng chọn ít nhất một đơn để hủy.");

            var reason = string.IsNullOrWhiteSpace(request.Reason)
                ? "Quản lý hủy duyệt đơn đặt phòng"
                : request.Reason.Trim();

            var result = new BulkCancelResultDto();
            foreach (var id in request.BookingIds.Distinct())
            {
                try
                {
                    var response = await CancelBookingAsync(id, new CancelBookingRequest
                    {
                        Reason = "OTHER",
                        ReasonDetail = reason
                    });
                    if (response.Success)
                    {
                        result.CancelledCount++;
                    }
                    else
                    {
                        result.FailedCount++;
                        result.Failures.Add(new BulkApproveItemFailureDto
                        {
                            BookingId = id,
                            Reason = response.Message ?? "Lỗi không xác định khi hủy đơn."
                        });
                    }
                }
                catch (Exception ex)
                {
                    result.FailedCount++;
                    result.Failures.Add(new BulkApproveItemFailureDto
                    {
                        BookingId = id,
                        Reason = ex.Message
                    });
                }
            }

            return ApiResponse<BulkCancelResultDto>.SuccessResponse(
                result, $"Đã hủy {result.CancelledCount} đơn đặt phòng{(result.FailedCount > 0 ? $", {result.FailedCount} đơn lỗi." : ".")}");
        }

        /// <summary>Duyệt hàng loạt các đơn đã chọn (dành cho quản lý/nhân sự).</summary>
        public async Task<ApiResponse<BulkApproveResultDto>> BulkApproveBookingsAsync(BulkApproveBookingsRequestDto request)
        {
            if (!_currentUser.IsStaff)
                return ApiResponse<BulkApproveResultDto>.ErrorResponse("Bạn không có quyền duyệt đơn hàng loạt.");

            if (request == null || request.BookingIds == null || request.BookingIds.Count == 0)
                return ApiResponse<BulkApproveResultDto>.ErrorResponse("Vui lòng chọn ít nhất một đơn để duyệt.");

            var result = new BulkApproveResultDto();
            foreach (var id in request.BookingIds.Distinct())
            {
                try
                {
                    var response = await ApproveBookingAsync(id, new ApproveBookingDto
                    {
                        Decision = "Đã duyệt"
                    });
                    if (response.Success)
                    {
                        result.ApprovedCount++;
                    }
                    else
                    {
                        var b = await _bookingRepo.GetByIdAsync(id);
                        result.FailedCount++;
                        result.Failures.Add(new BulkApproveItemFailureDto
                        {
                            BookingId = id,
                            ActivityName = b?.ActivityName,
                            Reason = response.Message ?? "Lỗi không xác định khi duyệt đơn."
                        });
                    }
                }
                catch (Exception ex)
                {
                    result.FailedCount++;
                    result.Failures.Add(new BulkApproveItemFailureDto
                    {
                        BookingId = id,
                        Reason = ex.Message
                    });
                }
            }

            return ApiResponse<BulkApproveResultDto>.SuccessResponse(
                result, $"Đã duyệt {result.ApprovedCount} đơn đặt phòng{(result.FailedCount > 0 ? $", {result.FailedCount} đơn lỗi." : ".")}");
        }

        public async Task<ApiResponse<List<ApprovalHistoryDto>>> GetApprovalHistoryAsync(int bookingId)
        {
            var booking = await _bookingRepo.GetByIdAsync(bookingId);
            if (booking == null)
            {
                return ApiResponse<List<ApprovalHistoryDto>>.ErrorResponse("Không tìm thấy đơn đặt phòng.");
            }

            var isOwner = _currentUser.UserId.HasValue && booking.UserId == _currentUser.UserId.Value;
            var isStaff = _currentUser.IsAdmin || (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") || _currentUser.Role == "quan-tri" || _currentUser.Role == "Quản trị viên";
            if (!isOwner && !isStaff)
            {
                return ApiResponse<List<ApprovalHistoryDto>>.ErrorResponse("Bạn không có quyền xem lịch sử duyệt đơn này.");
            }

            var histories = await _approvalHistoryRepo.FindAsync(
                h => h.BookingId == bookingId,
                h => h.Employee,
                h => h.Employee.User,
                h => h.ActorUser
            );

            var dtos = histories
                .OrderBy(h => h.DecidedAt)
                .Select(h => new ApprovalHistoryDto
                {
                    Id = h.Id,
                    BookingId = h.BookingId,
                    Status = h.Status,
                    StatusName = h.Status switch
                    {
                        ApprovalStatus.Approved => "Đã duyệt",
                        ApprovalStatus.Rejected => "Từ chối",
                        ApprovalStatus.PartiallyApproved => "Duyệt một phần",
                        ApprovalStatus.CancelledByStaff => "Đã hủy bởi quản trị",
                        _ => "Không xác định"
                    },
                    Comment = h.Comment ?? string.Empty,
                    DecidedAt = h.DecidedAt,
                    EmployeeId = h.EmployeeId,
                    EmployeeName = h.Employee?.User?.FullName ?? h.Employee?.User?.UserName ?? string.Empty,
                    EmployeeCode = h.Employee?.Code ?? string.Empty,
                    EmployeePosition = h.Employee?.Position ?? string.Empty,
                    ActorUserId = h.ActorUserId,
                    ApprovalMode = h.ApprovalMode,
                    Level = h.Level,
                    ActorName = h.ApprovalMode == ApprovalModes.Auto
                        ? SystemAccounts.AutoApproveDisplayName
                        : (h.ActorUser?.FullName ?? h.ActorUser?.UserName
                           ?? h.Employee?.User?.FullName ?? h.Employee?.User?.UserName
                           ?? "Không xác định")
                })
                .ToList();

            if (!dtos.Any() && booking.Status != "Chờ duyệt")
            {
                dtos.Add(new ApprovalHistoryDto
                {
                    Id = 0,
                    BookingId = booking.Id,
                    Status = booking.Status switch
                    {
                        "Đã duyệt" => ApprovalStatus.Approved,
                        "Từ chối" => ApprovalStatus.Rejected,
                        "Duyệt một phần" => ApprovalStatus.PartiallyApproved,
                        "Đã hủy" => ApprovalStatus.CancelledByStaff,
                        _ => ApprovalStatus.Approved
                    },
                    StatusName = booking.Status,
                    Comment = "Đơn được xử lý trước khi hệ thống ghi nhận người phê duyệt.",
                    DecidedAt = booking.UpdatedAt ?? booking.CreatedAt,
                    EmployeeName = "Không xác định",
                    ActorName = "Không xác định",
                    EmployeeCode = string.Empty,
                    EmployeePosition = string.Empty
                });
            }

            return ApiResponse<List<ApprovalHistoryDto>>.SuccessResponse(dtos);
        }

        private async Task SendApprovalEmailSafelyAsync(Domain.Entities.Booking booking, string decision, string? reason, string? checkInCode = null)
        {
            if (_emailService == null) return;

            try
            {
                var user = booking.User ?? await _userRepo.GetByIdAsync(booking.UserId);
                if (user == null || string.IsNullOrWhiteSpace(user.Email)) return;

                var details = booking.BookingDetails?.ToList() ?? (await _bookingDetailRepo.FindAsync(d => d.BookingId == booking.Id, d => d.Room)).ToList();
                var roomNames = new List<string>();
                foreach (var d in details)
                {
                    if (d.Room != null && !string.IsNullOrWhiteSpace(d.Room.Name))
                    {
                        roomNames.Add(d.Room.Name);
                    }
                    else if (d.RoomId > 0)
                    {
                        var r = await _roomRepo.GetByIdAsync(d.RoomId);
                        if (r != null && !string.IsNullOrWhiteSpace(r.Name))
                            roomNames.Add(r.Name);
                        else
                            roomNames.Add($"Phòng #{d.RoomId}");
                    }
                }
                var roomSummary = roomNames.Count > 0 ? string.Join(", ", roomNames.Distinct()) : null;
                var startAt = details.OrderBy(d => d.StartAt).Select(d => (DateTime?)d.StartAt).FirstOrDefault();
                var endAt = details.OrderByDescending(d => d.EndAt).Select(d => (DateTime?)d.EndAt).FirstOrDefault();

                // Nếu checkInCode chưa truyền vào và đơn được duyệt, tra cứu mã nhận phòng từ UsageSession
                if (string.IsNullOrWhiteSpace(checkInCode) && (decision == "Đã duyệt" || decision == "Duyệt một phần"))
                {
                    var detailIds = details.Where(d => d.Status == "Đã duyệt").Select(d => d.Id).ToList();
                    if (detailIds.Count > 0)
                    {
                        var sessions = await _usageRepo.FindAsync(s => detailIds.Contains(s.BookingDetailId));
                        var codes = sessions.Select(s => s.ConfirmationCode).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
                        if (codes.Count > 0)
                        {
                            checkInCode = string.Join(", ", codes);
                        }
                    }
                }

                await _emailService.SendBookingApprovalEmailAsync(
                    user.Email,
                    user.FullName ?? user.UserName ?? "Quý người dùng",
                    booking.Id,
                    booking.ActivityName,
                    decision,
                    reason,
                    roomSummary,
                    startAt,
                    endAt,
                    checkInCode);
            }
            catch
            {
                // Bỏ qua lỗi gửi email để không chặn luồng duyệt chính
            }
        }

        private async Task SendApprovalDetailEmailSafelyAsync(Domain.Entities.Booking booking, BookingDetail detail, string detailDecision, string? reason, string? checkInCode = null)
        {
            if (_emailService == null) return;

            try
            {
                var user = booking.User ?? await _userRepo.GetByIdAsync(booking.UserId);
                if (user == null || string.IsNullOrWhiteSpace(user.Email)) return;

                var room = detail.Room ?? await _roomRepo.GetByIdAsync(detail.RoomId);
                var roomName = room != null ? (room.Name.Contains(room.RoomCode) ? room.Name : $"{room.Name} ({room.RoomCode})") : $"Phòng #{detail.RoomId}";

                // Nếu checkInCode chưa truyền vào và chi tiết được duyệt, tra cứu mã nhận phòng
                if (string.IsNullOrWhiteSpace(checkInCode) && detailDecision == "Đã duyệt")
                {
                    var sessions = await _usageRepo.FindAsync(s => s.BookingDetailId == detail.Id);
                    checkInCode = sessions.FirstOrDefault()?.ConfirmationCode;
                }

                await _emailService.SendBookingApprovalEmailAsync(
                    user.Email,
                    user.FullName ?? user.UserName ?? "Quý người dùng",
                    booking.Id,
                    $"{booking.ActivityName} ({roomName})",
                    detailDecision,
                    reason,
                    roomName,
                    detail.StartAt,
                    detail.EndAt,
                    checkInCode);
            }
            catch
            {
                // Bỏ qua lỗi gửi email
            }
        }

        private async Task SendCancellationEmailSafelyAsync(Domain.Entities.Booking booking, string? reason)
        {
            if (_emailService == null) return;

            try
            {
                var user = booking.User ?? await _userRepo.GetByIdAsync(booking.UserId);
                if (user == null || string.IsNullOrWhiteSpace(user.Email)) return;

                var details = booking.BookingDetails?.ToList() ?? (await _bookingDetailRepo.FindAsync(d => d.BookingId == booking.Id, d => d.Room)).ToList();
                var roomNames = new List<string>();
                foreach (var d in details)
                {
                    if (d.Room != null && !string.IsNullOrWhiteSpace(d.Room.Name))
                    {
                        roomNames.Add(d.Room.Name);
                    }
                    else if (d.RoomId > 0)
                    {
                        var r = await _roomRepo.GetByIdAsync(d.RoomId);
                        if (r != null && !string.IsNullOrWhiteSpace(r.Name))
                            roomNames.Add(r.Name);
                        else
                            roomNames.Add($"Phòng #{d.RoomId}");
                    }
                }
                var roomSummary = roomNames.Count > 0 ? string.Join(", ", roomNames.Distinct()) : null;
                var startAt = details.OrderBy(d => d.StartAt).Select(d => (DateTime?)d.StartAt).FirstOrDefault();
                var endAt = details.OrderByDescending(d => d.EndAt).Select(d => (DateTime?)d.EndAt).FirstOrDefault();

                await _emailService.SendBookingApprovalEmailAsync(
                    user.Email,
                    user.FullName ?? user.UserName ?? "Quý người dùng",
                    booking.Id,
                    booking.ActivityName,
                    "Đã hủy bởi quản trị",
                    reason,
                    roomSummary,
                    startAt,
                    endAt);
            }
            catch
            {
                // Bỏ qua lỗi gửi email
            }
        }
    }
}
