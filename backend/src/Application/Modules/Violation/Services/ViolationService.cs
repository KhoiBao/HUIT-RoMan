using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HUIT_RoMan.Application.Common.Interfaces;
using HUIT_RoMan.Application.Common.Models;
using HUIT_RoMan.Application.Modules.Violation.DTOs;
using HUIT_RoMan.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HUIT_RoMan.Application.Modules.Violation.Services
{
    public class ViolationService : IViolationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IRepository<ViolationType> _violationTypeRepo;
        private readonly IRepository<ViolationRecord> _violationRecordRepo;
        private readonly IRepository<UserRestriction> _userRestrictionRepo;
        private readonly IRepository<UsageSession> _usageSessionRepo;
        private readonly IRepository<Domain.Entities.Room> _roomRepo;
        private readonly IRepository<Domain.Entities.Booking> _bookingRepo;
        private readonly IRepository<Domain.Entities.Notification> _notificationRepo;
        private readonly IRepository<SessionReminder> _sessionReminderRepo;
        private readonly UserManager<User> _userManager;
        private readonly ICurrentUserService _currentUser;
        private readonly IEmailService _emailService;
        private readonly IStorageService _storageService;
        private readonly IRepository<ViolationAttachment> _violationAttachmentRepo;

        public ViolationService(
            IUnitOfWork unitOfWork,
            UserManager<User> userManager,
            ICurrentUserService currentUser,
            IEmailService emailService,
            IStorageService storageService)
        {
            _unitOfWork = unitOfWork;
            _violationTypeRepo = _unitOfWork.Repository<ViolationType>();
            _violationRecordRepo = _unitOfWork.Repository<ViolationRecord>();
            _userRestrictionRepo = _unitOfWork.Repository<UserRestriction>();
            _usageSessionRepo = _unitOfWork.Repository<UsageSession>();
            _roomRepo = _unitOfWork.Repository<Domain.Entities.Room>();
            _bookingRepo = _unitOfWork.Repository<Domain.Entities.Booking>();
            _notificationRepo = _unitOfWork.Repository<Domain.Entities.Notification>();
            _sessionReminderRepo = _unitOfWork.Repository<SessionReminder>();
            _violationAttachmentRepo = _unitOfWork.Repository<ViolationAttachment>();
            _userManager = userManager;
            _currentUser = currentUser;
            _emailService = emailService;
            _storageService = storageService;
        }

        private static string GetSeverityText(int severity) => severity switch
        {
            1 => "1 - Nhẹ",
            2 => "2 - Vừa",
            3 => "3 - Nghiêm trọng",
            4 => "4 - Rất nghiêm trọng",
            _ => $"{severity}"
        };

        // ─────────────────────────────────────────────────────────────────
        // VIOLATION TYPES
        // ─────────────────────────────────────────────────────────────────

        public async Task<ApiResponse<IEnumerable<ViolationTypeDto>>> GetViolationTypesAsync()
        {
            var types = await _violationTypeRepo.GetAllAsync(vt => vt.ViolationRecords);
            var dtos = types.Select(vt => new ViolationTypeDto
            {
                Id = vt.Id,
                Code = vt.Code,
                Name = vt.Name,
                Description = vt.Description,
                Severity = vt.Severity,
                DefaultPenalty = vt.DefaultPenalty,
                RecordCount = vt.ViolationRecords?.Count(vr => !vr.IsDeleted) ?? 0
            }).OrderBy(vt => vt.Severity).ThenBy(vt => vt.Code).ToList();

            return ApiResponse<IEnumerable<ViolationTypeDto>>.SuccessResponse(dtos);
        }

        public async Task<ApiResponse<ViolationTypeDto>> GetViolationTypeByIdAsync(int id)
        {
            var vt = await _violationTypeRepo.GetByIdAsync(id, v => v.ViolationRecords);
            if (vt == null) return ApiResponse<ViolationTypeDto>.ErrorResponse("Không tìm thấy loại vi phạm.");

            return ApiResponse<ViolationTypeDto>.SuccessResponse(new ViolationTypeDto
            {
                Id = vt.Id,
                Code = vt.Code,
                Name = vt.Name,
                Description = vt.Description,
                Severity = vt.Severity,
                DefaultPenalty = vt.DefaultPenalty,
                RecordCount = vt.ViolationRecords?.Count(vr => !vr.IsDeleted) ?? 0
            });
        }

        public async Task<ApiResponse<ViolationTypeDto>> CreateViolationTypeAsync(CreateViolationTypeDto request)
        {
            var existing = await _violationTypeRepo.FindAsync(vt => vt.Code.ToUpper() == request.Code.ToUpper());
            if (existing.Any())
                return ApiResponse<ViolationTypeDto>.ErrorResponse($"Mã loại vi phạm '{request.Code}' đã tồn tại.");

            var vt = new ViolationType
            {
                Code = request.Code.Trim().ToUpper(),
                Name = request.Name.Trim(),
                Description = request.Description ?? "",
                Severity = request.Severity,
                DefaultPenalty = request.DefaultPenalty ?? "",
                CreatedAt = DateTime.UtcNow
            };

            await _violationTypeRepo.AddAsync(vt);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<ViolationTypeDto>.SuccessResponse(new ViolationTypeDto
            {
                Id = vt.Id,
                Code = vt.Code,
                Name = vt.Name,
                Description = vt.Description,
                Severity = vt.Severity,
                DefaultPenalty = vt.DefaultPenalty,
                RecordCount = 0
            }, "Tạo loại vi phạm thành công.");
        }

        public async Task<ApiResponse<ViolationTypeDto>> UpdateViolationTypeAsync(int id, UpdateViolationTypeDto request)
        {
            var vt = await _violationTypeRepo.GetByIdAsync(id);
            if (vt == null) return ApiResponse<ViolationTypeDto>.ErrorResponse("Không tìm thấy loại vi phạm.");

            vt.Name = request.Name.Trim();
            vt.Description = request.Description ?? vt.Description;
            vt.Severity = request.Severity;
            vt.DefaultPenalty = request.DefaultPenalty ?? vt.DefaultPenalty;
            vt.UpdatedAt = DateTime.UtcNow;

            _violationTypeRepo.Update(vt);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<ViolationTypeDto>.SuccessResponse(new ViolationTypeDto
            {
                Id = vt.Id,
                Code = vt.Code,
                Name = vt.Name,
                Description = vt.Description,
                Severity = vt.Severity,
                DefaultPenalty = vt.DefaultPenalty
            }, "Cập nhật loại vi phạm thành công.");
        }

        public async Task<ApiResponse<bool>> DeleteViolationTypeAsync(int id)
        {
            var vt = await _violationTypeRepo.GetByIdAsync(id, v => v.ViolationRecords);
            if (vt == null) return ApiResponse<bool>.ErrorResponse("Không tìm thấy loại vi phạm.");

            if (vt.ViolationRecords != null && vt.ViolationRecords.Any(vr => !vr.IsDeleted))
                return ApiResponse<bool>.ErrorResponse("Không thể xóa loại vi phạm đang có biên bản ghi nhận liên kết.");

            _violationTypeRepo.Remove(vt);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Xóa loại vi phạm thành công.");
        }

        // ─────────────────────────────────────────────────────────────────
        // VIOLATION RECORDS
        // ─────────────────────────────────────────────────────────────────

        public async Task<ApiResponse<IEnumerable<ViolationRecordDto>>> GetViolationRecordsAsync(ViolationFilterDto filter)
        {
            var records = await _violationRecordRepo.GetAllAsync(
                vr => vr.User,
                vr => vr.User.Department,
                vr => vr.ViolationType,
                vr => vr.UsageSession,
                vr => vr.UsageSession.BookingDetail,
                vr => vr.UsageSession.BookingDetail.Room,
                vr => vr.UsageSession.BookingDetail.Room.RoomType,
                vr => vr.Attachments);

            var query = records.AsEnumerable();

            // Department filter: Admin with departmentId filter or staff/manager locked to their DepartmentId
            var targetDeptId = filter.DepartmentId;
            if (!_currentUser.IsAdmin && (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                targetDeptId = _currentUser.DepartmentId.Value;
            }

            if (targetDeptId.HasValue)
            {
                query = query.Where(vr =>
                    vr.UsageSession != null
                        ? vr.UsageSession.BookingDetail?.Room?.RoomType?.DepartmentId == targetDeptId.Value
                        : (targetDeptId.Value == 3 || vr.User?.DepartmentId == targetDeptId.Value));
            }

            // Keyword Search
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim().ToLower();
                query = query.Where(vr =>
                    (vr.Code != null && vr.Code.ToLower().Contains(term)) ||
                    (vr.Description != null && vr.Description.ToLower().Contains(term)) ||
                    (vr.PenaltyApplied != null && vr.PenaltyApplied.ToLower().Contains(term)) ||
                    (vr.User != null && (
                        (vr.User.FullName != null && vr.User.FullName.ToLower().Contains(term)) ||
                        (vr.User.CardCode != null && vr.User.CardCode.ToLower().Contains(term)) ||
                        (vr.User.UserName != null && vr.User.UserName.ToLower().Contains(term)) ||
                        (vr.User.Email != null && vr.User.Email.ToLower().Contains(term))
                    )) ||
                    (vr.ViolationType != null && vr.ViolationType.Name.ToLower().Contains(term)) ||
                    (vr.UsageSession?.BookingDetail?.Room != null && (
                        vr.UsageSession.BookingDetail.Room.Name.ToLower().Contains(term) ||
                        vr.UsageSession.BookingDetail.Room.RoomCode.ToLower().Contains(term)
                    ))
                );
            }

            if (filter.ViolationTypeId.HasValue)
                query = query.Where(vr => vr.ViolationTypeId == filter.ViolationTypeId.Value);

            if (filter.UserId.HasValue)
                query = query.Where(vr => vr.UserId == filter.UserId.Value);

            if (filter.Severity.HasValue)
                query = query.Where(vr => vr.Severity == filter.Severity.Value);

            if (!string.IsNullOrWhiteSpace(filter.Status) && filter.Status != "ALL")
            {
                if (filter.Status.Equals("Đang xử lý", StringComparison.OrdinalIgnoreCase) ||
                    filter.Status.Equals("Chờ xử lý", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(vr => vr.Status == "Đang xử lý" || vr.Status == "Chờ xử lý");
                }
                else
                {
                    query = query.Where(vr => string.Equals(vr.Status, filter.Status, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (filter.FromDate.HasValue)
                query = query.Where(vr => vr.IncidentTime >= filter.FromDate.Value.ToUniversalTime());

            if (filter.ToDate.HasValue)
                query = query.Where(vr => vr.IncidentTime <= filter.ToDate.Value.ToUniversalTime());

            // Active restrictions lookup
            var activeRestrictions = (await _userRestrictionRepo.FindAsync(
                ur => ur.Status == "Hoạt động" && ur.StartAt <= DateTime.UtcNow && (ur.EndAt == null || ur.EndAt >= DateTime.UtcNow)
            )).GroupBy(ur => ur.UserId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.EndAt).First());

            var result = query
                .OrderByDescending(vr => vr.IncidentTime)
                .Select(vr =>
                {
                    var hasRestr = activeRestrictions.TryGetValue(vr.UserId, out var r);
                    var room = vr.UsageSession?.BookingDetail?.Room;
                    return new ViolationRecordDto
                    {
                        Id = vr.Id,
                        Code = vr.Code ?? $"VP-{vr.Id:D4}",
                        IncidentTime = vr.IncidentTime,
                        Description = vr.Description,
                        Severity = vr.Severity,
                        SeverityText = GetSeverityText(vr.Severity),
                        PenaltyApplied = vr.PenaltyApplied,
                        Status = vr.Status,
                        UserId = vr.UserId,
                        UserName = vr.User?.UserName ?? "",
                        UserFullName = vr.User?.FullName ?? "",
                        UserCardCode = vr.User?.CardCode ?? "",
                        UserEmail = vr.User?.Email ?? "",
                        UserPhoneNumber = vr.User?.PhoneNumber,
                        DepartmentName = vr.User?.Department?.Name,
                        UsageSessionId = vr.UsageSessionId,
                        RoomId = room?.Id,
                        RoomCode = room?.RoomCode,
                        RoomName = room?.Name,
                        ViolationTypeId = vr.ViolationTypeId,
                        ViolationTypeCode = vr.ViolationType?.Code ?? "",
                        ViolationTypeName = vr.ViolationType?.Name ?? "",
                        IsRestricted = hasRestr,
                        RestrictDays = hasRestr && r?.EndAt != null ? Math.Max(0, (int)Math.Ceiling((r.EndAt.Value - DateTime.UtcNow).TotalDays)) : 0,
                        RestrictionEndAt = hasRestr ? r?.EndAt : null,
                        Attachments = MapAttachments(vr.Attachments),
                        CreatedAt = vr.CreatedAt
                    };
                }).ToList();

            return ApiResponse<IEnumerable<ViolationRecordDto>>.SuccessResponse(result);
        }

        public async Task<ApiResponse<IEnumerable<ViolationRecordDto>>> GetMyViolationRecordsAsync(int userId)
        {
            var records = await _violationRecordRepo.GetAllAsync(
                vr => vr.User,
                vr => vr.User.Department,
                vr => vr.ViolationType,
                vr => vr.UsageSession,
                vr => vr.UsageSession.BookingDetail,
                vr => vr.UsageSession.BookingDetail.Room,
                vr => vr.UsageSession.BookingDetail.Room.RoomType,
                vr => vr.Attachments);

            var query = records.Where(vr => vr.UserId == userId && !vr.IsDeleted);

            var activeRestrictions = (await _userRestrictionRepo.FindAsync(
                ur => ur.UserId == userId && ur.Status == "Hoạt động" && ur.StartAt <= DateTime.UtcNow && (ur.EndAt == null || ur.EndAt >= DateTime.UtcNow)
            )).OrderByDescending(x => x.EndAt).FirstOrDefault();

            var result = query
                .OrderByDescending(vr => vr.IncidentTime)
                .Select(vr =>
                {
                    var room = vr.UsageSession?.BookingDetail?.Room;
                    var hasRestr = activeRestrictions != null;
                    return new ViolationRecordDto
                    {
                        Id = vr.Id,
                        Code = vr.Code ?? $"VP-{vr.Id:D4}",
                        IncidentTime = vr.IncidentTime,
                        Description = vr.Description,
                        Severity = vr.Severity,
                        SeverityText = GetSeverityText(vr.Severity),
                        PenaltyApplied = vr.PenaltyApplied,
                        Status = vr.Status,
                        UserId = vr.UserId,
                        UserName = vr.User?.UserName ?? "",
                        UserFullName = vr.User?.FullName ?? "",
                        UserCardCode = vr.User?.CardCode ?? "",
                        UserEmail = vr.User?.Email ?? "",
                        UserPhoneNumber = vr.User?.PhoneNumber,
                        DepartmentName = vr.User?.Department?.Name,
                        UsageSessionId = vr.UsageSessionId,
                        RoomId = room?.Id,
                        RoomCode = room?.RoomCode,
                        RoomName = room?.Name,
                        ViolationTypeId = vr.ViolationTypeId,
                        ViolationTypeCode = vr.ViolationType?.Code ?? "",
                        ViolationTypeName = vr.ViolationType?.Name ?? "",
                        IsRestricted = hasRestr,
                        RestrictDays = hasRestr && activeRestrictions?.EndAt != null ? Math.Max(0, (int)Math.Ceiling((activeRestrictions.EndAt.Value - DateTime.UtcNow).TotalDays)) : 0,
                        RestrictionEndAt = hasRestr ? activeRestrictions?.EndAt : null,
                        Attachments = MapAttachments(vr.Attachments),
                        CreatedAt = vr.CreatedAt
                    };
                }).ToList();

            return ApiResponse<IEnumerable<ViolationRecordDto>>.SuccessResponse(result);
        }

        public async Task<ApiResponse<ViolationRecordDto>> GetViolationRecordByIdAsync(int id)
        {
            var vr = await _violationRecordRepo.GetByIdAsync(
                id,
                v => v.User,
                v => v.User.Department,
                v => v.ViolationType,
                v => v.UsageSession,
                v => v.UsageSession.BookingDetail,
                v => v.UsageSession.BookingDetail.Room,
                v => v.Attachments);

            if (vr == null) return ApiResponse<ViolationRecordDto>.ErrorResponse("Không tìm thấy biên bản vi phạm.");

            var activeRestriction = (await _userRestrictionRepo.FindAsync(
                ur => ur.UserId == vr.UserId && ur.Status == "Hoạt động" && ur.StartAt <= DateTime.UtcNow && (ur.EndAt == null || ur.EndAt >= DateTime.UtcNow)
            )).OrderByDescending(ur => ur.EndAt).FirstOrDefault();

            var room = vr.UsageSession?.BookingDetail?.Room;
            var dto = new ViolationRecordDto
            {
                Id = vr.Id,
                Code = vr.Code ?? $"VP-{vr.Id:D4}",
                IncidentTime = vr.IncidentTime,
                Description = vr.Description,
                Severity = vr.Severity,
                SeverityText = GetSeverityText(vr.Severity),
                PenaltyApplied = vr.PenaltyApplied,
                Status = vr.Status,
                UserId = vr.UserId,
                UserName = vr.User?.UserName ?? "",
                UserFullName = vr.User?.FullName ?? "",
                UserCardCode = vr.User?.CardCode ?? "",
                UserEmail = vr.User?.Email ?? "",
                UserPhoneNumber = vr.User?.PhoneNumber,
                DepartmentName = vr.User?.Department?.Name,
                UsageSessionId = vr.UsageSessionId,
                RoomId = room?.Id,
                RoomCode = room?.RoomCode,
                RoomName = room?.Name,
                ViolationTypeId = vr.ViolationTypeId,
                ViolationTypeCode = vr.ViolationType?.Code ?? "",
                ViolationTypeName = vr.ViolationType?.Name ?? "",
                IsRestricted = activeRestriction != null,
                RestrictDays = activeRestriction?.EndAt != null ? Math.Max(0, (int)Math.Ceiling((activeRestriction.EndAt.Value - DateTime.UtcNow).TotalDays)) : 0,
                RestrictionEndAt = activeRestriction?.EndAt,
                Attachments = MapAttachments(vr.Attachments),
                CreatedAt = vr.CreatedAt
            };

            return ApiResponse<ViolationRecordDto>.SuccessResponse(dto);
        }

        public async Task<ApiResponse<ViolationRecordDto>> RecordViolationAsync(RecordViolationDto request)
        {
            // 1. Validate User
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
                return ApiResponse<ViolationRecordDto>.ErrorResponse("Người dùng không tồn tại.");

            // 2. Validate Violation Type
            var vt = await _violationTypeRepo.GetByIdAsync(request.ViolationTypeId);
            if (vt == null)
                return ApiResponse<ViolationRecordDto>.ErrorResponse("Loại vi phạm không tồn tại.");

            // 3. Validate Session if provided
            UsageSession? session = null;
            if (request.UsageSessionId.HasValue && request.UsageSessionId.Value > 0)
            {
                session = await _usageSessionRepo.GetByIdAsync(request.UsageSessionId.Value, s => s.BookingDetail, s => s.BookingDetail.Room);
            }

            // 4. Generate unique violation code: VP-yyyyMMdd-XXX
            var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
            var codePrefix = $"VP-{todayStr}-";
            var existingCodes = (await _violationRecordRepo.FindAsync(
                r => r.Code != null && r.Code.StartsWith(codePrefix)
            )).Select(r => r.Code).ToHashSet();

            int nextNum = existingCodes.Count + 1;
            while (existingCodes.Contains($"{codePrefix}{nextNum:D3}"))
            {
                nextNum++;
            }
            var newCode = $"{codePrefix}{nextNum:D3}";

            // 5. Create Violation Record
            DateTime incidentTime;
            if (request.IncidentTime.HasValue)
            {
                var dt = request.IncidentTime.Value;
                incidentTime = dt.Kind switch
                {
                    DateTimeKind.Utc => dt,
                    DateTimeKind.Local => dt.ToUniversalTime(),
                    _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                };
            }
            else
            {
                incidentTime = DateTime.UtcNow;
            }

            var severity = request.Severity > 0 ? request.Severity : vt.Severity;
            // Mức độ cao (>= 3) mặc định 'Đang xử lý', mức độ nhẹ/trung bình (<= 2) mặc định 'Đã xử lý'
            var defaultStatus = severity >= 3 ? "Đang xử lý" : "Đã xử lý";
            var record = new ViolationRecord
            {
                Code = newCode,
                UserId = request.UserId,
                ViolationTypeId = request.ViolationTypeId,
                UsageSessionId = session?.Id,
                IncidentTime = incidentTime,
                Description = request.Description.Trim(),
                Severity = severity,
                PenaltyApplied = !string.IsNullOrWhiteSpace(request.PenaltyApplied) ? request.PenaltyApplied.Trim() : vt.DefaultPenalty ?? "Cảnh cáo",
                Status = string.IsNullOrWhiteSpace(request.Status) || request.Status == "Chờ xử lý" ? defaultStatus : request.Status,
                CreatedAt = DateTime.UtcNow
            };

            await _violationRecordRepo.AddAsync(record);
            await _unitOfWork.SaveChangesAsync();

            // 6. Handle User Restriction if restrictDays > 0
            bool isRestricted = false;
            DateTime? restrictionEndAt = null;
            int restrictDays = request.RestrictDays;

            // Đồng bộ & chuẩn hóa số ngày cấm:
            // Nếu hình phạt ghi rõ số ngày cấm (VD: "Cấm mượn phòng 30 ngày"),
            // hoặc vi phạm Mức 4 (rất nghiêm trọng) nhưng client gửi restrictDays lệch (hoặc 14 ngày do frontend cũ),
            // ưu tiên số ngày được nêu rõ trong hình thức phạt hoặc quy định của mức phạt.
            var penaltyText = record.PenaltyApplied ?? "";
            var matchDays = System.Text.RegularExpressions.Regex.Match(penaltyText, @"(?:cấm|khóa|khoá)?.*?(\d+)\s*ngày", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (matchDays.Success && int.TryParse(matchDays.Groups[1].Value, out var parsedDays) && parsedDays > 0)
            {
                if (restrictDays != parsedDays && (restrictDays == 0 || restrictDays == 14 || record.Severity >= 4))
                {
                    restrictDays = parsedDays;
                }
            }
            else if (restrictDays == 0 && record.Severity >= 4)
            {
                restrictDays = 30;
            }
            else if (restrictDays == 0 && record.Severity == 3)
            {
                restrictDays = 14;
            }

            if (restrictDays > 0)
            {
                var startDate = DateTime.UtcNow;
                restrictionEndAt = startDate.AddDays(restrictDays);

                var restriction = new UserRestriction
                {
                    UserId = request.UserId,
                    RestrictionType = "Cấm mượn phòng",
                    Reason = $"[Biên bản #{newCode}] {record.PenaltyApplied}: {record.Description}",
                    StartAt = startDate,
                    EndAt = restrictionEndAt,
                    Status = "Hoạt động",
                    CreatedAt = DateTime.UtcNow
                };

                await _userRestrictionRepo.AddAsync(restriction);
                await _unitOfWork.SaveChangesAsync();
                isRestricted = true;
            }

            var room = session?.BookingDetail?.Room;
            var roomLabel = room == null ? null :
                !string.IsNullOrWhiteSpace(room.Name) && !string.IsNullOrWhiteSpace(room.RoomCode) && room.Name != room.RoomCode
                    ? $"{room.RoomCode} — {room.Name}" : (room.Name ?? room.RoomCode);

            // Thông báo in-app + email cho người bị lập biên bản (bọc try-catch để sự cố gửi mail/notif không ảnh hưởng việc lưu biên bản)
            try
            {
                var restrictionNote = restrictionEndAt.HasValue
                    ? $" Bạn bị tạm cấm mượn phòng đến {restrictionEndAt.Value.ToUniversalTime().AddHours(7):HH:mm dd/MM/yyyy}."
                    : "";
                await _notificationRepo.AddAsync(new Domain.Entities.Notification
                {
                    UserId = request.UserId,
                    Title = $"Biên bản vi phạm {record.Code}",
                    Content = $"{vt.Name} — mức {GetSeverityText(record.Severity)}, hình thức xử lý: {record.PenaltyApplied}.{restrictionNote}",
                    Type = 1,
                    IsRead = false,
                    SentAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
                await _unitOfWork.SaveChangesAsync();
            }
            catch
            {
                // Thông báo in-app thất bại không chặn lưu biên bản
            }

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                try
                {
                    await _emailService.SendViolationNotificationEmailAsync(
                        user.Email,
                        user.FullName ?? user.UserName ?? "người dùng",
                        record.Code,
                        vt.Name,
                        record.Description,
                        GetSeverityText(record.Severity),
                        record.PenaltyApplied,
                        roomLabel,
                        record.IncidentTime,
                        autoRecorded: false);
                }
                catch
                {
                    // Gửi email thất bại không chặn lưu biên bản
                }
            }

            var dto = new ViolationRecordDto
            {
                Id = record.Id,
                Code = record.Code,
                IncidentTime = record.IncidentTime,
                Description = record.Description,
                Severity = record.Severity,
                SeverityText = GetSeverityText(record.Severity),
                PenaltyApplied = record.PenaltyApplied,
                Status = record.Status,
                UserId = record.UserId,
                UserName = user.UserName ?? "",
                UserFullName = user.FullName ?? "",
                UserCardCode = user.CardCode ?? "",
                UserEmail = user.Email ?? "",
                UserPhoneNumber = user.PhoneNumber,
                UsageSessionId = record.UsageSessionId,
                RoomId = room?.Id,
                RoomCode = room?.RoomCode,
                RoomName = room?.Name,
                ViolationTypeId = vt.Id,
                ViolationTypeCode = vt.Code,
                ViolationTypeName = vt.Name,
                IsRestricted = isRestricted,
                RestrictDays = restrictDays,
                RestrictionEndAt = restrictionEndAt,
                CreatedAt = record.CreatedAt
            };

            return ApiResponse<ViolationRecordDto>.SuccessResponse(dto, $"Đã ghi nhận biên bản vi phạm {record.Code} thành công!");
        }

        public async Task<ApiResponse<ViolationRecordDto>> UpdateViolationRecordAsync(int id, UpdateViolationRecordDto request)
        {
            var record = await _violationRecordRepo.GetByIdAsync(
                id,
                v => v.User,
                v => v.ViolationType,
                v => v.UsageSession,
                v => v.UsageSession.BookingDetail,
                v => v.UsageSession.BookingDetail.Room,
                v => v.Attachments);

            if (record == null) return ApiResponse<ViolationRecordDto>.ErrorResponse("Không tìm thấy biên bản vi phạm.");

            if (!string.IsNullOrWhiteSpace(request.Status))
                record.Status = request.Status;

            if (!string.IsNullOrWhiteSpace(request.PenaltyApplied))
                record.PenaltyApplied = request.PenaltyApplied.Trim();

            if (!string.IsNullOrWhiteSpace(request.Description))
                record.Description = request.Description.Trim();

            if (request.Severity.HasValue && request.Severity.Value > 0)
                record.Severity = request.Severity.Value;

            record.UpdatedAt = DateTime.UtcNow;

            _violationRecordRepo.Update(record);
            await _unitOfWork.SaveChangesAsync();

            return await GetViolationRecordByIdAsync(id);
        }

        public async Task<ApiResponse<bool>> DeleteViolationRecordAsync(int id)
        {
            var record = await _violationRecordRepo.GetByIdAsync(id);
            if (record == null) return ApiResponse<bool>.ErrorResponse("Không tìm thấy biên bản vi phạm.");

            _violationRecordRepo.Remove(record);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Đã xóa biên bản vi phạm.");
        }

        // ─────────────────────────────────────────────────────────────────
        // USER RESTRICTIONS
        // ─────────────────────────────────────────────────────────────────

        public async Task<ApiResponse<IEnumerable<UserRestrictionDto>>> GetRestrictionsAsync(string? status = null, string? search = null, int? departmentId = null)
        {
            var targetDeptId = departmentId;
            if (!_currentUser.IsAdmin && (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                targetDeptId = _currentUser.DepartmentId.Value;
            }

            var list = await _userRestrictionRepo.GetAllAsync(ur => ur.User, ur => ur.User.Department);
            var now = DateTime.UtcNow;

            var query = list.AsEnumerable();

            if (targetDeptId.HasValue)
            {
                var deptViolations = await _violationRecordRepo.GetAllAsync(
                    vr => vr.User,
                    vr => vr.UsageSession,
                    vr => vr.UsageSession.BookingDetail,
                    vr => vr.UsageSession.BookingDetail.Room,
                    vr => vr.UsageSession.BookingDetail.Room.RoomType
                );
                var deptUserIds = deptViolations
                    .Where(vr => vr.UsageSession != null
                        ? vr.UsageSession.BookingDetail?.Room?.RoomType?.DepartmentId == targetDeptId.Value
                        : (targetDeptId.Value == 3 || vr.User?.DepartmentId == targetDeptId.Value))
                    .Select(vr => vr.UserId)
                    .ToHashSet();

                query = query.Where(ur => deptUserIds.Contains(ur.UserId) || (targetDeptId.Value == 3 && ur.Reason != null && ur.Reason.StartsWith("[Biên bản #")) || ur.User?.DepartmentId == targetDeptId.Value);
            }

            // Filter status
            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
            {
                if (status == "ACTIVE")
                {
                    query = query.Where(ur => ur.Status == "Hoạt động" && ur.StartAt <= now && (ur.EndAt == null || ur.EndAt >= now));
                }
                else if (status == "EXPIRED")
                {
                    query = query.Where(ur => ur.Status != "Đã gỡ" && ur.EndAt != null && ur.EndAt < now);
                }
                else
                {
                    query = query.Where(ur => string.Equals(ur.Status, status, StringComparison.OrdinalIgnoreCase));
                }
            }

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim().ToLower();
                query = query.Where(ur =>
                    (ur.Reason != null && ur.Reason.ToLower().Contains(q)) ||
                    (ur.RestrictionType != null && ur.RestrictionType.ToLower().Contains(q)) ||
                    (ur.User != null && (
                        (ur.User.FullName != null && ur.User.FullName.ToLower().Contains(q)) ||
                        (ur.User.CardCode != null && ur.User.CardCode.ToLower().Contains(q)) ||
                        (ur.User.Email != null && ur.User.Email.ToLower().Contains(q)) ||
                        (ur.User.UserName != null && ur.User.UserName.ToLower().Contains(q))
                    ))
                );
            }

            var dtos = query
                .OrderByDescending(ur => ur.CreatedAt)
                .Select(ur =>
                {
                    bool isActive = ur.Status == "Hoạt động" && ur.StartAt <= now && (ur.EndAt == null || ur.EndAt >= now);
                    int? remainingDays = null;
                    if (isActive && ur.EndAt.HasValue)
                    {
                        remainingDays = Math.Max(0, (int)Math.Ceiling((ur.EndAt.Value - now).TotalDays));
                    }

                    string displayStatus = ur.Status;
                    if (ur.Status == "Hoạt động" && ur.EndAt.HasValue && ur.EndAt.Value < now)
                    {
                        displayStatus = "Hết hạn";
                    }

                    return new UserRestrictionDto
                    {
                        Id = ur.Id,
                        UserId = ur.UserId,
                        UserName = ur.User?.UserName ?? "",
                        UserFullName = ur.User?.FullName ?? "",
                        UserCardCode = ur.User?.CardCode ?? "",
                        UserEmail = ur.User?.Email ?? "",
                        DepartmentName = ur.User?.Department?.Name,
                        RestrictionType = ur.RestrictionType,
                        Reason = ur.Reason,
                        StartAt = ur.StartAt,
                        EndAt = ur.EndAt,
                        Status = displayStatus,
                        IsActive = isActive,
                        RemainingDays = remainingDays,
                        CreatedAt = ur.CreatedAt
                    };
                }).ToList();

            return ApiResponse<IEnumerable<UserRestrictionDto>>.SuccessResponse(dtos);
        }

        public async Task<ApiResponse<UserRestrictionDto>> CreateRestrictionAsync(CreateUserRestrictionDto request)
        {
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
                return ApiResponse<UserRestrictionDto>.ErrorResponse("Người dùng không tồn tại.");

            var startAt = DateTime.UtcNow;
            var endAt = startAt.AddDays(request.Days);

            var restriction = new UserRestriction
            {
                UserId = request.UserId,
                RestrictionType = string.IsNullOrWhiteSpace(request.RestrictionType) ? "Cấm mượn phòng" : request.RestrictionType.Trim(),
                Reason = request.Reason.Trim(),
                StartAt = startAt,
                EndAt = endAt,
                Status = "Hoạt động",
                CreatedAt = DateTime.UtcNow
            };

            await _userRestrictionRepo.AddAsync(restriction);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<UserRestrictionDto>.SuccessResponse(new UserRestrictionDto
            {
                Id = restriction.Id,
                UserId = user.Id,
                UserName = user.UserName ?? "",
                UserFullName = user.FullName ?? "",
                UserCardCode = user.CardCode ?? "",
                UserEmail = user.Email ?? "",
                RestrictionType = restriction.RestrictionType,
                Reason = restriction.Reason,
                StartAt = restriction.StartAt,
                EndAt = restriction.EndAt,
                Status = "Hoạt động",
                IsActive = true,
                RemainingDays = request.Days,
                CreatedAt = restriction.CreatedAt
            }, $"Đã áp dụng lệnh cấm mượn phòng {request.Days} ngày đối với {user.FullName}.");
        }

        public async Task<ApiResponse<bool>> LiftRestrictionAsync(int restrictionId, string? reason = null)
        {
            var restr = await _userRestrictionRepo.GetByIdAsync(restrictionId, ur => ur.User);
            if (restr == null)
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy lệnh hạn chế.");

            restr.Status = "Đã gỡ";
            restr.EndAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(reason))
                restr.Reason = $"{restr.Reason} [Đã gỡ sớm ngày {DateTime.UtcNow:dd/MM/yyyy}: {reason}]";
            restr.UpdatedAt = DateTime.UtcNow;

            _userRestrictionRepo.Update(restr);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, $"Đã gỡ bỏ lệnh cấm mượn phòng cho người dùng {restr.User?.FullName ?? ""}.");
        }

        public async Task<ApiResponse<UserEligibilityDto>> CheckUserEligibilityAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted || (user.Status != "Active" && user.Status != "Hoạt động"))
            {
                return ApiResponse<UserEligibilityDto>.SuccessResponse(new UserEligibilityDto
                {
                    IsEligible = false,
                    Message = "Tài khoản người dùng không hợp lệ hoặc đã bị khóa.",
                    HasActiveRestriction = false
                });
            }

            var now = DateTime.UtcNow;
            var activeRestrictions = await _userRestrictionRepo.FindAsync(
                ur => ur.UserId == userId && ur.Status == "Hoạt động" && ur.StartAt <= now && (ur.EndAt == null || ur.EndAt >= now)
            );
            var activeRestriction = activeRestrictions.OrderByDescending(ur => ur.EndAt).FirstOrDefault();

            if (activeRestriction != null)
            {
                var remainingDays = activeRestriction.EndAt.HasValue
                    ? (int)Math.Max(1, Math.Ceiling((activeRestriction.EndAt.Value - now).TotalDays))
                    : 999;

                var endStr = activeRestriction.EndAt.HasValue
                    ? activeRestriction.EndAt.Value.ToString("dd/MM/yyyy")
                    : "vô thời hạn";

                return ApiResponse<UserEligibilityDto>.SuccessResponse(new UserEligibilityDto
                {
                    IsEligible = false,
                    Message = $"Tài khoản đang bị tạm đình chỉ / cấm mượn phòng đến ngày {endStr}.",
                    HasActiveRestriction = true,
                    RestrictionType = activeRestriction.RestrictionType,
                    Reason = activeRestriction.Reason,
                    StartAt = activeRestriction.StartAt,
                    EndAt = activeRestriction.EndAt,
                    RemainingDays = remainingDays
                });
            }

            return ApiResponse<UserEligibilityDto>.SuccessResponse(new UserEligibilityDto
            {
                IsEligible = true,
                Message = "Người dùng đủ điều kiện đăng ký mượn phòng.",
                HasActiveRestriction = false
            });
        }

        // ─────────────────────────────────────────────────────────────────
        // STATS
        // ─────────────────────────────────────────────────────────────────

        public async Task<ApiResponse<ViolationStatsDto>> GetStatsAsync(int? departmentId = null)
        {
            var targetDeptId = departmentId;
            if (!_currentUser.IsAdmin && (_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                targetDeptId = _currentUser.DepartmentId.Value;
            }

            var allRecords = await _violationRecordRepo.GetAllAsync(
                vr => vr.User,
                vr => vr.UsageSession,
                vr => vr.UsageSession.BookingDetail,
                vr => vr.UsageSession.BookingDetail.Room,
                vr => vr.UsageSession.BookingDetail.Room.RoomType
            );

            var query = allRecords.AsEnumerable();

            if (targetDeptId.HasValue)
            {
                query = query.Where(vr =>
                    vr.UsageSession != null
                        ? vr.UsageSession.BookingDetail?.Room?.RoomType?.DepartmentId == targetDeptId.Value
                        : (targetDeptId.Value == 3 || vr.User?.DepartmentId == targetDeptId.Value));
            }

            var filteredRecords = query.ToList();

            var now = DateTime.UtcNow;
            var activeRestrictionsQuery = (await _userRestrictionRepo.FindAsync(
                ur => ur.Status == "Hoạt động" && ur.StartAt <= now && (ur.EndAt == null || ur.EndAt >= now)
            )).AsEnumerable();

            if (targetDeptId.HasValue)
            {
                var deptUserIds = filteredRecords.Select(r => r.UserId).ToHashSet();
                activeRestrictionsQuery = activeRestrictionsQuery.Where(ur => deptUserIds.Contains(ur.UserId) || (targetDeptId.Value == 3 && ur.Reason != null && ur.Reason.StartsWith("[Biên bản #")) || ur.User?.DepartmentId == targetDeptId.Value);
            }

            var activeRestrictions = activeRestrictionsQuery.Select(ur => ur.UserId).Distinct().Count();

            var stats = new ViolationStatsDto
            {
                TotalRecords = filteredRecords.Count,
                PendingRecords = filteredRecords.Count(r => r.Status == "Chờ xử lý" || r.Status == "Đang xử lý"),
                ResolvedRecords = filteredRecords.Count(r => r.Status == "Đã xử lý" || r.Status == "Đã nộp phạt"),
                ActiveRestrictions = activeRestrictions,
                SevereRecords = filteredRecords.Count(r => r.Severity >= 3)
            };

            return ApiResponse<ViolationStatsDto>.SuccessResponse(stats);
        }

        // ─────────────────────────────────────────────────────────────────
        // UNIFIED SEARCH (Phòng, Người mượn, Phiếu mượn, Biên bản vi phạm)
        // ─────────────────────────────────────────────────────────────────

        public async Task<ApiResponse<GlobalSearchResultDto>> GlobalSearchAsync(string query)
        {
            var result = new GlobalSearchResultDto
            {
                Query = query ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(query))
                return ApiResponse<GlobalSearchResultDto>.SuccessResponse(result);

            var q = query.Trim().ToLower();

            // 1. Search Rooms
            var rooms = await _roomRepo.GetAllAsync(r => r.RoomType);
            result.Rooms = rooms.Where(r =>
                r.Name.ToLower().Contains(q) ||
                r.RoomCode.ToLower().Contains(q) ||
                (r.Building != null && r.Building.ToLower().Contains(q)) ||
                (r.Floor != null && r.Floor.ToLower().Contains(q)) ||
                (r.RoomType != null && r.RoomType.Name.ToLower().Contains(q))
            ).Take(10).Select(r => new GlobalSearchRoomItem
            {
                Id = r.Id,
                Name = r.Name,
                RoomCode = r.RoomCode,
                Building = r.Building,
                Floor = r.Floor,
                Capacity = r.Capacity,
                Status = r.Status,
                RoomTypeName = r.RoomType?.Name
            }).ToList();

            // 2. Search Users / Borrowers
            var users = _userManager.Users.Include(u => u.Department).ToList();
            var now = DateTime.UtcNow;
            var activeRestrictionUserIds = (await _userRestrictionRepo.FindAsync(
                ur => ur.Status == "Hoạt động" && ur.StartAt <= now && (ur.EndAt == null || ur.EndAt >= now)
            )).Select(ur => ur.UserId).ToHashSet();

            result.Users = users.Where(u =>
                (u.FullName != null && u.FullName.ToLower().Contains(q)) ||
                (u.CardCode != null && u.CardCode.ToLower().Contains(termMatch(q))) ||
                (u.Email != null && u.Email.ToLower().Contains(q)) ||
                (u.UserName != null && u.UserName.ToLower().Contains(q)) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(q))
            ).Take(10).Select(u => new GlobalSearchUserItem
            {
                Id = u.Id,
                UserName = u.UserName ?? "",
                FullName = u.FullName ?? "",
                CardCode = u.CardCode ?? "",
                Email = u.Email ?? "",
                PhoneNumber = u.PhoneNumber,
                Role = u.EmployeeProfile != null ? "Employee" : "User",
                Status = u.Status,
                DepartmentName = u.Department?.Name,
                HasActiveRestriction = activeRestrictionUserIds.Contains(u.Id)
            }).ToList();

            // 3. Search Bookings (Phiếu mượn)
            var bookings = await _bookingRepo.GetAllAsync(
                b => b.User,
                b => b.BookingDetails);

            result.Bookings = bookings.Where(b =>
                b.Id.ToString() == q ||
                $"#{b.Id}".Contains(q) ||
                (b.ActivityName != null && b.ActivityName.ToLower().Contains(q)) ||
                (b.Purpose != null && b.Purpose.ToLower().Contains(q)) ||
                (b.User != null && (
                    (b.User.FullName != null && b.User.FullName.ToLower().Contains(q)) ||
                    (b.User.CardCode != null && b.User.CardCode.ToLower().Contains(q))
                ))
            ).Take(10).Select(b => new GlobalSearchBookingItem
            {
                Id = b.Id,
                ActivityName = b.ActivityName,
                Purpose = b.Purpose,
                Status = b.Status,
                BorrowerName = b.User?.FullName ?? "",
                BorrowerCode = b.User?.CardCode ?? "",
                RoomsSummary = $"{b.BookingDetails?.Count ?? 0} phòng",
                RequestedAt = b.RequestedAt
            }).ToList();

            // 4. Search Violations (Biên bản vi phạm)
            var violations = await _violationRecordRepo.GetAllAsync(
                vr => vr.User,
                vr => vr.ViolationType);

            result.Violations = violations.Where(vr =>
                (vr.Code != null && vr.Code.ToLower().Contains(q)) ||
                (vr.Description != null && vr.Description.ToLower().Contains(q)) ||
                (vr.PenaltyApplied != null && vr.PenaltyApplied.ToLower().Contains(q)) ||
                (vr.ViolationType != null && vr.ViolationType.Name.ToLower().Contains(q)) ||
                (vr.User != null && (
                    (vr.User.FullName != null && vr.User.FullName.ToLower().Contains(q)) ||
                    (vr.User.CardCode != null && vr.User.CardCode.ToLower().Contains(q))
                ))
            ).Take(10).Select(vr => new GlobalSearchViolationItem
            {
                Id = vr.Id,
                Code = vr.Code ?? $"VP-{vr.Id:D4}",
                OffenderName = vr.User?.FullName ?? "",
                OffenderCode = vr.User?.CardCode ?? "",
                ViolationTypeName = vr.ViolationType?.Name ?? "",
                Description = vr.Description,
                PenaltyApplied = vr.PenaltyApplied,
                Severity = vr.Severity,
                Status = vr.Status,
                IncidentTime = vr.IncidentTime
            }).ToList();

            return ApiResponse<GlobalSearchResultDto>.SuccessResponse(result);
        }

        private static string termMatch(string q) => q;
    
        // ─────────────────────────────────────────────────────────────────
        // SESSION REMINDERS (QUY TẮC 3 LẦN NHẮC NHỞ)
        // ─────────────────────────────────────────────────────────────────

        public async Task<ApiResponse<IEnumerable<SessionReminderDto>>> GetRemindersAsync(
            int? sessionId = null,
            int? userId = null,
            int? departmentId = null)
        {
            var reminders = await _sessionReminderRepo.FindAsync(
                r => !r.IsDeleted &&
                     (!sessionId.HasValue || r.UsageSessionId == sessionId.Value) &&
                     (!userId.HasValue || r.UserId == userId.Value),
                r => r.User,
                r => r.User.Department,
                r => r.Room,
                r => r.Room.RoomType,
                r => r.ViolationRecord
            );

            var list = reminders.ToList();

            var effectiveDeptId = departmentId;
            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                effectiveDeptId = _currentUser.DepartmentId.Value;
            }

            if (effectiveDeptId.HasValue)
            {
                list = list.Where(r =>
                    (r.Room?.RoomType?.DepartmentId == effectiveDeptId.Value) ||
                    (r.User?.DepartmentId == effectiveDeptId.Value)
                ).ToList();
            }

            var dtos = list
                .OrderByDescending(r => r.RemindedAt)
                .Select(r => new SessionReminderDto
                {
                    Id = r.Id,
                    SessionId = r.UsageSessionId,
                    UserId = r.UserId,
                    UserName = r.User?.UserName ?? "",
                    UserFullName = r.User?.FullName ?? "",
                    UserCardCode = r.User?.CardCode,
                    RoomId = r.RoomId,
                    RoomCode = r.Room?.RoomCode ?? "",
                    RoomName = r.Room?.Name ?? "",
                    Reason = r.Reason,
                    Note = r.Note,
                    RemindedAt = r.RemindedAt,
                    RemindedByStaff = r.RemindedByStaff,
                    WarningLevel = r.WarningLevel,
                    EscalatedToViolation = r.EscalatedToViolation,
                    ViolationCode = r.ViolationRecord?.Code,
                    DepartmentId = r.Room?.RoomType?.DepartmentId ?? r.User?.DepartmentId
                })
                .ToList();

            return ApiResponse<IEnumerable<SessionReminderDto>>.SuccessResponse(dtos);
        }

        public async Task<ApiResponse<SessionReminderDto>> AddReminderAsync(CreateSessionReminderDto request)
        {
            if (request == null)
                return ApiResponse<SessionReminderDto>.ErrorResponse("Dữ liệu nhắc nhở không hợp lệ.");

            var session = await _usageSessionRepo.GetByIdAsync(
                request.SessionId,
                s => s.BookingDetail,
                s => s.BookingDetail.Room,
                s => s.BookingDetail.Room.RoomType,
                s => s.User);

            if (session == null)
                return ApiResponse<SessionReminderDto>.ErrorResponse("Không tìm thấy phiên sử dụng tương ứng.");

            var room = session.BookingDetail?.Room;
            var roomId = request.RoomId > 0 ? request.RoomId : (room?.Id ?? 0);
            if (roomId == 0 && room != null) roomId = room.Id;

            var user = session.User ?? await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
                return ApiResponse<SessionReminderDto>.ErrorResponse("Không tìm thấy thông tin người mượn phòng.");

            string staffName = "Cán bộ trực ban";
            if (!string.IsNullOrWhiteSpace(request.RemindedByStaff))
            {
                staffName = request.RemindedByStaff.Trim();
            }
            else if (_currentUser.UserId.HasValue)
            {
                var curUser = await _userManager.FindByIdAsync(_currentUser.UserId.Value.ToString());
                if (!string.IsNullOrWhiteSpace(curUser?.FullName))
                    staffName = curUser.FullName;
                else if (!string.IsNullOrWhiteSpace(curUser?.UserName))
                    staffName = curUser.UserName;
            }

            var existingReminders = (await _sessionReminderRepo.FindAsync(
                r => r.UsageSessionId == request.SessionId && !r.IsDeleted
            )).OrderBy(r => r.RemindedAt).ToList();

            int currentCount = existingReminders.Count;
            int newCount = currentCount + 1;
            bool isEscalated = false;
            int? violationRecordId = null;
            string? violationCode = null;

            if (newCount > 3)
            {
                isEscalated = true;

                var types = (await _violationTypeRepo.GetAllAsync()).ToList();
                var vt = ResolveEscalationViolationType(
                    types,
                    request.Reason,
                    existingReminders.Select(r => r.Reason));
                int vtId = vt?.Id ?? 1;

                var previousReasons = string.Join(" | ", existingReminders.Select((r, i) => $"Lần {i + 1}: {r.Reason}"));
                var fullDesc = $"[TÁI PHẠM NỘI QUY - VƯỢT QUÁ 3 LẦN NHẮC NHỞ] Phiên #{request.SessionId} tại phòng {room?.RoomCode} ({room?.Name}). Lý do vi phạm lần {newCount}: {request.Reason.Trim()}. {(!string.IsNullOrWhiteSpace(request.Note) ? $"Ghi chú: {request.Note.Trim()}. " : "")}Lịch sử các lần nhắc trước: [{previousReasons}]. Cán bộ thực hiện: {staffName}.";

                var vrRes = await RecordViolationAsync(new RecordViolationDto
                {
                    UserId = request.UserId,
                    UsageSessionId = request.SessionId,
                    ViolationTypeId = vtId,
                    IncidentTime = DateTime.UtcNow,
                    Description = fullDesc,
                    Severity = 2,
                    PenaltyApplied = "Lập biên bản vi phạm do tái phạm sau 3 lần nhắc nhở & Cấm mượn phòng 3 ngày",
                    RestrictDays = 3,
                    Status = "Đã xử lý"
                });

                if (vrRes.Success && vrRes.Data != null)
                {
                    violationRecordId = vrRes.Data.Id;
                    violationCode = vrRes.Data.Code;
                }

                var notif = new Domain.Entities.Notification
                {
                    UserId = request.UserId,
                    Title = $"[BIÊN BẢN VI PHẠM KỶ LUẬT] Lập biên bản vi phạm do quá 3 lần nhắc nhở",
                    Content = $"Do bạn đã bị cán bộ trực ban nhắc nhở quá 3 lần tại phòng {room?.RoomCode} ({room?.Name}) nhưng vẫn tái phạm nội quy ({request.Reason.Trim()}), hệ thống đã chính thức thiết lập Biên bản vi phạm {(!string.IsNullOrWhiteSpace(violationCode) ? $"#{violationCode}" : "")} và ban hành lệnh cấm mượn phòng 3 ngày.",
                    Type = 4,
                    SentAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                await _notificationRepo.AddAsync(notif);
            }
            else
            {
                var notif = new Domain.Entities.Notification
                {
                    UserId = request.UserId,
                    Title = $"[CẢNH BÁO NHẮC NHỞ LẦN {newCount}/3] Phòng {room?.RoomCode ?? "học"}",
                    Content = $"Cán bộ trực ban ({staffName}) gửi lời nhắc nhở tại phòng {room?.RoomCode} ({room?.Name}): \"{request.Reason.Trim()}\". {(!string.IsNullOrWhiteSpace(request.Note) ? $"Chi tiết: {request.Note.Trim()}. " : "")}Bạn đã bị nhắc nhở {newCount}/3 lần. Lưu ý: Theo quy chế HUIT, nếu bị nhắc nhở quá 3 lần, hệ thống sẽ tự động lập biên bản vi phạm và cấm mượn phòng!",
                    Type = 4,
                    SentAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                await _notificationRepo.AddAsync(notif);
            }

            var reminder = new SessionReminder
            {
                UsageSessionId = request.SessionId,
                UserId = request.UserId,
                RoomId = roomId,
                Reason = request.Reason.Trim(),
                Note = request.Note?.Trim(),
                WarningLevel = newCount,
                RemindedByStaff = staffName,
                RemindedAt = DateTime.UtcNow,
                EscalatedToViolation = isEscalated,
                ViolationRecordId = violationRecordId,
                CreatedAt = DateTime.UtcNow
            };

            await _sessionReminderRepo.AddAsync(reminder);
            await _unitOfWork.SaveChangesAsync();

            var dto = new SessionReminderDto
            {
                Id = reminder.Id,
                SessionId = reminder.UsageSessionId,
                UserId = reminder.UserId,
                UserName = user.UserName ?? "",
                UserFullName = user.FullName ?? "",
                UserCardCode = user.CardCode,
                RoomId = reminder.RoomId,
                RoomCode = room?.RoomCode ?? "",
                RoomName = room?.Name ?? "",
                Reason = reminder.Reason,
                Note = reminder.Note,
                RemindedAt = reminder.RemindedAt,
                RemindedByStaff = reminder.RemindedByStaff,
                WarningLevel = reminder.WarningLevel,
                EscalatedToViolation = reminder.EscalatedToViolation,
                ViolationCode = violationCode,
                DepartmentId = room?.RoomType?.DepartmentId ?? user.DepartmentId
            };

            return ApiResponse<SessionReminderDto>.SuccessResponse(dto, "Ghi nhận nhắc nhở thành công.");
        }

        public async Task<ApiResponse<bool>> ClearRemindersForSessionAsync(int sessionId)
        {
            var reminders = await _sessionReminderRepo.FindAsync(r => r.UsageSessionId == sessionId);
            foreach (var r in reminders)
            {
                _sessionReminderRepo.Remove(r);
            }
            await _unitOfWork.SaveChangesAsync();
            return ApiResponse<bool>.SuccessResponse(true, "Đã xóa toàn bộ nhắc nhở của phiên sử dụng.");
        }

        private static readonly (string Code, string[] Keywords)[] EscalationReasonKeywords =
        {
            ("VT05", new[] { "hư hỏng", "thất thoát", "rơi vỡ", "làm vỡ", "đứt dây", "vẽ bậy", "hỏng thiết bị" }),
            ("VT06", new[] { "sai mục đích", "chuyển nhượng", "sai số lượng", "kinh doanh", "thuê lại" }),
            ("VT03", new[] { "đồ ăn", "thức uống", "nước uống", "thức ăn", "có mùi" }),
            ("VT04", new[] { "vệ sinh", "xả rác", "tắt thiết bị", "đèn", "điều hòa", "quạt", "rời phòng" }),
            ("VT02", new[] { "ồn", "mất trật tự", "la hét", "âm thanh" }),
            ("VT01", new[] { "trễ giờ", "quá giờ", "bàn giao" })
        };

        /// <summary>
        /// Chọn loại vi phạm phù hợp khi leo thang sau 3 lần nhắc nhở: ưu tiên khớp từ khóa
        /// theo lý do nhắc nhở gần nhất/trước đó, tránh chọn nhầm VT01 (Trả phòng trễ giờ) ở đầu bảng.
        /// </summary>
        private static ViolationType? ResolveEscalationViolationType(
            IReadOnlyCollection<ViolationType> types,
            string? latestReason,
            IEnumerable<string?>? previousReasons = null)
        {
            if (types.Count == 0) return null;

            var reasonsToCheck = new List<string>();
            if (!string.IsNullOrWhiteSpace(latestReason))
                reasonsToCheck.Add(latestReason);
            if (previousReasons != null)
            {
                foreach (var r in previousReasons.Reverse())
                {
                    if (!string.IsNullOrWhiteSpace(r))
                        reasonsToCheck.Add(r);
                }
            }

            foreach (var reason in reasonsToCheck)
            {
                var normalized = reason.Trim().ToLowerInvariant();
                foreach (var (code, keywords) in EscalationReasonKeywords)
                {
                    if (!keywords.Any(k => normalized.Contains(k))) continue;
                    var matched = types.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase));
                    if (matched != null) return matched;
                }
            }

            return types.FirstOrDefault(t => string.Equals(t.Code, "VT02", StringComparison.OrdinalIgnoreCase))
                ?? types.FirstOrDefault(t => !string.Equals(t.Code, "VT01", StringComparison.OrdinalIgnoreCase) && t.Severity >= 2)
                ?? types.FirstOrDefault(t => !string.Equals(t.Code, "VT01", StringComparison.OrdinalIgnoreCase))
                ?? types.FirstOrDefault();
        }

        // ─────────────────────────────────────────────────────────────────
        // VIOLATION ATTACHMENTS (MINIO / S3 STORAGE)
        // ─────────────────────────────────────────────────────────────────

        private static List<ViolationAttachmentDto> MapAttachments(IEnumerable<ViolationAttachment>? attachments)
        {
            return attachments?.Where(a => !a.IsDeleted).Select(a => new ViolationAttachmentDto
            {
                Id = a.Id,
                ViolationRecordId = a.ViolationRecordId,
                FileKey = a.FileKey,
                OriginalFileName = a.OriginalFileName,
                ContentType = a.ContentType,
                FileSize = a.FileSize,
                DownloadUrl = $"/api/Violations/attachments/{a.Id}/download",
                ViewUrl = $"/api/Violations/attachments/{a.Id}/view",
                CreatedAt = a.CreatedAt,
                UploadedByUserId = a.UploadedByUserId,
                UploadedByName = a.UploadedByUser?.FullName ?? a.UploadedByUser?.UserName
            }).ToList() ?? new List<ViolationAttachmentDto>();
        }

        public async Task<ApiResponse<ViolationAttachmentDto>> UploadAttachmentAsync(
            int violationRecordId,
            Stream stream,
            string fileName,
            string contentType,
            long fileSize,
            int? uploadedByUserId)
        {
            var record = await _violationRecordRepo.GetByIdAsync(violationRecordId);
            if (record == null)
                return ApiResponse<ViolationAttachmentDto>.ErrorResponse("Biên bản vi phạm không tồn tại.");

            if (fileSize <= 0)
                return ApiResponse<ViolationAttachmentDto>.ErrorResponse("Tệp tin rỗng, không thể tải lên.");

            if (fileSize > 25 * 1024 * 1024)
                return ApiResponse<ViolationAttachmentDto>.ErrorResponse("Dung lượng tệp vượt quá mức cho phép (tối đa 25MB).");

            var fileKey = await _storageService.UploadFileAsync(
                stream,
                fileName,
                contentType,
                "violations",
                $"violations/{record.Code}");

            var attachment = new ViolationAttachment
            {
                ViolationRecordId = record.Id,
                FileKey = fileKey,
                OriginalFileName = fileName,
                ContentType = contentType,
                FileSize = fileSize,
                UploadedByUserId = uploadedByUserId,
                CreatedAt = DateTime.UtcNow
            };

            await _violationAttachmentRepo.AddAsync(attachment);
            await _unitOfWork.SaveChangesAsync();

            var user = uploadedByUserId.HasValue ? await _userManager.FindByIdAsync(uploadedByUserId.Value.ToString()) : null;

            return ApiResponse<ViolationAttachmentDto>.SuccessResponse(new ViolationAttachmentDto
            {
                Id = attachment.Id,
                ViolationRecordId = attachment.ViolationRecordId,
                FileKey = attachment.FileKey,
                OriginalFileName = attachment.OriginalFileName,
                ContentType = attachment.ContentType,
                FileSize = attachment.FileSize,
                DownloadUrl = $"/api/Violations/attachments/{attachment.Id}/download",
                ViewUrl = $"/api/Violations/attachments/{attachment.Id}/view",
                CreatedAt = attachment.CreatedAt,
                UploadedByUserId = attachment.UploadedByUserId,
                UploadedByName = user?.FullName ?? user?.UserName
            }, "Tải lên tệp đính kèm thành công.");
        }

        public async Task<ApiResponse<bool>> DeleteAttachmentAsync(int attachmentId)
        {
            var attachment = await _violationAttachmentRepo.GetByIdAsync(attachmentId);
            if (attachment == null)
                return ApiResponse<bool>.ErrorResponse("Tệp đính kèm không tồn tại.");

            await _storageService.DeleteFileAsync("violations", attachment.FileKey);

            _violationAttachmentRepo.Remove(attachment);
            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Đã xóa tệp đính kèm thành công.");
        }

        public async Task<(Stream? Stream, string ContentType, string FileName)> DownloadAttachmentAsync(int attachmentId)
        {
            var attachment = await _violationAttachmentRepo.GetByIdAsync(attachmentId);
            if (attachment == null)
                return (null, string.Empty, string.Empty);

            var stream = await _storageService.DownloadFileAsync("violations", attachment.FileKey);
            return (stream, attachment.ContentType, attachment.OriginalFileName);
        }
    }
}
