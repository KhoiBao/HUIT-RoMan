using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HUIT_RoMan.Application.Common.Interfaces;
using HUIT_RoMan.Application.Common.Models;
using HUIT_RoMan.Application.Modules.Chat.DTOs;
using HUIT_RoMan.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace HUIT_RoMan.Application.Modules.Chat.Services
{
    public class ChatService : IChatService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IRepository<ChatConversation> _conversationRepo;
        private readonly IRepository<ChatMessage> _messageRepo;
        private readonly IRepository<Domain.Entities.Shift> _shiftRepo;
        private readonly IRepository<Employee> _employeeRepo;
        private readonly IRepository<Domain.Entities.Room> _roomRepo;
        private readonly IRepository<Domain.Entities.Department> _departmentRepo;
        private readonly UserManager<User> _userManager;

        public ChatService(
            IUnitOfWork unitOfWork,
            UserManager<User> userManager)
        {
            _unitOfWork = unitOfWork;
            _conversationRepo = _unitOfWork.Repository<ChatConversation>();
            _messageRepo = _unitOfWork.Repository<ChatMessage>();
            _shiftRepo = _unitOfWork.Repository<Domain.Entities.Shift>();
            _employeeRepo = _unitOfWork.Repository<Employee>();
            _roomRepo = _unitOfWork.Repository<Domain.Entities.Room>();
            _departmentRepo = _unitOfWork.Repository<Domain.Entities.Department>();
            _userManager = userManager;
        }

        // ─────────────────────────────────────────────────────────────────
        // 1. GET OR CREATE ACTIVE CONVERSATION FOR USER
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<ChatConversationDto>> GetOrCreateActiveConversationAsync(int userId, string? initialMessage = null)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return ApiResponse<ChatConversationDto>.ErrorResponse("Người dùng không tồn tại.");
            }

            var conversations = await _conversationRepo.FindAsync(
                c => c.UserId == userId && c.Status == "Open",
                c => c.User,
                c => c.User.Department,
                c => c.ChatMessages
            );

            var activeConversation = conversations.OrderByDescending(c => c.StartTime).FirstOrDefault();

            if (activeConversation == null)
            {
                // Tự động tìm cán bộ/nhân viên đang trong ca trực tại thời điểm hiện tại để ghép cặp
                var matchedStaff = await FindActiveOnDutyStaffAsync(user.DepartmentId);

                activeConversation = new ChatConversation
                {
                    UserId = userId,
                    AssignedStaffUserId = matchedStaff?.Id,
                    StartTime = DateTime.UtcNow,
                    Status = "Open"
                };

                await _conversationRepo.AddAsync(activeConversation);
                await _unitOfWork.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(initialMessage))
                {
                    var msg = new ChatMessage
                    {
                        ChatConversationId = activeConversation.Id,
                        UserId = userId,
                        Content = initialMessage.Trim(),
                        SentAt = DateTime.UtcNow,
                        IsRead = false
                    };
                    await _messageRepo.AddAsync(msg);
                    await _unitOfWork.SaveChangesAsync();
                }

                // Re-fetch with messages
                activeConversation = (await _conversationRepo.FindAsync(
                    c => c.Id == activeConversation.Id,
                    c => c.User,
                    c => c.User.Department,
                    c => c.ChatMessages
                )).FirstOrDefault();
            }
            else if (!activeConversation.AssignedStaffUserId.HasValue)
            {
                // Nếu phiên chat cũ chưa có nhân viên phụ trách, ghép ngay với nhân viên đang trực hiện tại
                var matchedStaff = await FindActiveOnDutyStaffAsync(user.DepartmentId);
                if (matchedStaff != null)
                {
                    activeConversation.AssignedStaffUserId = matchedStaff.Id;
                    _conversationRepo.Update(activeConversation);
                    await _unitOfWork.SaveChangesAsync();
                }
            }

            var dto = await MapConversationDtoAsync(activeConversation!);
            return ApiResponse<ChatConversationDto>.SuccessResponse(dto);
        }

        // ─────────────────────────────────────────────────────────────────
        // 1b. CREATE NEW CONVERSATION (KHI PHIÊN CŨ ĐÃ ĐÓNG)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<ChatConversationDto>> CreateNewConversationAsync(int userId, string? initialMessage = null)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return ApiResponse<ChatConversationDto>.ErrorResponse("Người dùng không tồn tại.");
            }

            // Đóng tất cả phiên chat đang mở cũ của user nếu có và đánh dấu đã đọc
            var openConversations = await _conversationRepo.FindAsync(c => c.UserId == userId && c.Status == "Open");
            foreach (var conv in openConversations)
            {
                conv.Status = "Closed";
                conv.EndTime = DateTime.UtcNow;
                _conversationRepo.Update(conv);

                var unreadOld = await _messageRepo.FindAsync(m => m.ChatConversationId == conv.Id && !m.IsRead);
                foreach (var m in unreadOld)
                {
                    m.IsRead = true;
                    _messageRepo.Update(m);
                }
            }

            // Tự động ghép cặp với cán bộ / nhân viên đang trong ca trực tại thời điểm hiện tại
            var matchedStaff = await FindActiveOnDutyStaffAsync(user.DepartmentId);

            var newConversation = new ChatConversation
            {
                UserId = userId,
                AssignedStaffUserId = matchedStaff?.Id,
                StartTime = DateTime.UtcNow,
                Status = "Open"
            };

            await _conversationRepo.AddAsync(newConversation);
            await _unitOfWork.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(initialMessage))
            {
                var msg = new ChatMessage
                {
                    ChatConversationId = newConversation.Id,
                    UserId = userId,
                    Content = initialMessage.Trim(),
                    SentAt = DateTime.UtcNow,
                    IsRead = false
                };
                await _messageRepo.AddAsync(msg);
                await _unitOfWork.SaveChangesAsync();
            }

            var fetched = (await _conversationRepo.FindAsync(
                c => c.Id == newConversation.Id,
                c => c.User,
                c => c.User.Department,
                c => c.ChatMessages
            )).FirstOrDefault();

            var dto = await MapConversationDtoAsync(fetched ?? newConversation);
            return ApiResponse<ChatConversationDto>.SuccessResponse(dto, "Đã khởi tạo phiên hỗ trợ mới.");
        }

        // ─────────────────────────────────────────────────────────────────
        // 2. GET CONVERSATIONS FOR STAFF / LIBRARIAN / MANAGER
        // ─────────────────────────────────────────────────────────────────
        // 2. GET CONVERSATIONS FOR STAFF
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<List<ChatConversationDto>>> GetConversationsForStaffAsync(
            string? status = null,
            string? search = null,
            int? departmentId = null,
            string? role = null,
            int? currentStaffUserId = null)
        {
            var conversations = await _conversationRepo.GetAllAsync(
                c => c.User,
                c => c.User.Department,
                c => c.ChatMessages
            );

            var query = conversations.AsEnumerable();

            var staffDept = departmentId.HasValue ? await _departmentRepo.GetByIdAsync(departmentId.Value) : null;
            bool isAdmin = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
            bool isManager = string.Equals(role, "Manager", StringComparison.OrdinalIgnoreCase);
            bool isEmployee = string.Equals(role, "Employee", StringComparison.OrdinalIgnoreCase);

            bool isLibraryOrAdmin = isAdmin || (staffDept != null && (
                (staffDept.Type != null && staffDept.Type.Equals("Library", StringComparison.OrdinalIgnoreCase)) ||
                (staffDept.Name != null && staffDept.Name.Contains("Thư viện", StringComparison.OrdinalIgnoreCase))
            ));

            // Chỉ các đơn vị quản lý phòng chuyên trách khác (không phải Thư viện/Admin) mới lọc theo người dùng thuộc đơn vị đó nếu cần
            if (!isLibraryOrAdmin && (isManager || isEmployee) && departmentId.HasValue)
            {
                query = query.Where(c => c.User?.DepartmentId == departmentId.Value);
            }

            // QUY TẮC HIỂN THỊ CA TRỰC VÀ ẨN CUỘC HỘI THOẠI ĐÃ ĐƯỢC NHÂN VIÊN TIẾP NHẬN:
            // "Nếu có ca trực của nhân viên nào thì hiển thị cho nhân viên đó, khi nhân viên này nhận tin nhắn thì sẽ ẩn cho tất cả nhân viên khác trừ quản lý đơn vị, admin"
            if (!isAdmin && !isManager && currentStaffUserId.HasValue)
            {
                int myUserId = currentStaffUserId.Value;
                bool isMyShiftActive = await IsStaffOnDutyAsync(myUserId);

                query = query.Where(c =>
                {
                    // 1. Khi 1 nhân viên đã nhận tin nhắn / đã được gán phụ trách:
                    // Cuộc trò chuyện chỉ hiển thị cho đúng nhân viên này; ẩn hoàn toàn đối với tất cả nhân viên khác!
                    if (c.AssignedStaffUserId.HasValue)
                    {
                        return c.AssignedStaffUserId.Value == myUserId;
                    }

                    // 2. Khi cuộc trò chuyện chưa có ai nhận:
                    // "Nếu có ca trực của nhân viên nào thì hiển thị cho nhân viên đó":
                    // Chỉ hiển thị cho nhân viên nếu họ đang có ca trực hoạt động tại thời điểm này!
                    return isMyShiftActive;
                });
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
            {
                query = query.Where(c => string.Equals(c.Status, status, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(c =>
                    (c.User != null && (
                        (c.User.FullName != null && c.User.FullName.ToLower().Contains(s)) ||
                        (c.User.CardCode != null && c.User.CardCode.ToLower().Contains(s)) ||
                        (c.User.Email != null && c.User.Email.ToLower().Contains(s))
                    ))
                );
            }

            // Sắp xếp theo tin nhắn mới nhất
            var sorted = query
                .OrderByDescending(c => c.ChatMessages.Any() ? c.ChatMessages.Max(m => m.SentAt) : c.StartTime)
                .ToList();

            var dtos = new List<ChatConversationDto>();
            foreach (var conv in sorted)
            {
                dtos.Add(await MapConversationDtoAsync(conv));
            }

            return ApiResponse<List<ChatConversationDto>>.SuccessResponse(dtos);
        }

        // ─────────────────────────────────────────────────────────────────
        // 3. GET CONVERSATION BY ID
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<ChatConversationDto>> GetConversationByIdAsync(int conversationId, int currentUserId, bool isStaff)
        {
            var conversations = await _conversationRepo.FindAsync(
                c => c.Id == conversationId,
                c => c.User,
                c => c.User.Department,
                c => c.ChatMessages
            );

            var conv = conversations.FirstOrDefault();
            if (conv == null)
            {
                return ApiResponse<ChatConversationDto>.ErrorResponse("Không tìm thấy cuộc hội thoại.");
            }

            if (!isStaff && conv.UserId != currentUserId)
            {
                return ApiResponse<ChatConversationDto>.ErrorResponse("Bạn không có quyền truy cập cuộc trò chuyện này.");
            }

            if (isStaff)
            {
                var user = await _userManager.FindByIdAsync(currentUserId.ToString());
                var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
                bool isAdmin = roles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
                bool isManager = roles.Any(r => r.Equals("Manager", StringComparison.OrdinalIgnoreCase));

                // Nhân viên khác không được xem cuộc hội thoại đã được người khác tiếp nhận độc quyền (trừ Admin và Manager)
                if (!isAdmin && !isManager && conv.AssignedStaffUserId.HasValue && conv.AssignedStaffUserId.Value != currentUserId)
                {
                    return ApiResponse<ChatConversationDto>.ErrorResponse("Cuộc trò chuyện này đang do nhân viên khác phụ trách độc quyền. Bạn không có quyền truy cập.");
                }
            }

            var dto = await MapConversationDtoAsync(conv);
            return ApiResponse<ChatConversationDto>.SuccessResponse(dto);
        }

        // ─────────────────────────────────────────────────────────────────
        // 4. SEND MESSAGE (CHẶN NẾU PHIÊN CHAT ĐÃ KẾT THÚC)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<ChatMessageDto>> SendMessageAsync(int conversationId, int senderUserId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return ApiResponse<ChatMessageDto>.ErrorResponse("Nội dung tin nhắn không được rỗng.");
            }

            var conversations = await _conversationRepo.FindAsync(
                c => c.Id == conversationId,
                c => c.User
            );
            var conv = conversations.FirstOrDefault();
            if (conv == null)
            {
                return ApiResponse<ChatMessageDto>.ErrorResponse("Không tìm thấy cuộc hội thoại.");
            }

            // Chặn gửi tin nhắn nếu phiên hỗ trợ đã kết thúc
            if (string.Equals(conv.Status, "Closed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(conv.Status, "Ended", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(conv.Status, "Đã đóng", StringComparison.OrdinalIgnoreCase))
            {
                return ApiResponse<ChatMessageDto>.ErrorResponse("Cuộc trò chuyện này đã kết thúc. Vui lòng mở cuộc trò chuyện mới để tiếp tục trao đổi.");
            }

            var senderUser = await _userManager.FindByIdAsync(senderUserId.ToString());
            var roles = senderUser != null ? await _userManager.GetRolesAsync(senderUser) : new List<string>();
            var primaryRole = ResolvePrimaryRole(roles);
            var isStaff = roles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                                         r.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
                                         r.Equals("Employee", StringComparison.OrdinalIgnoreCase));

            // QUY TẮC PHỤ TRÁCH ĐỘC QUYỀN VÀ CA TRỰC:
            if (isStaff)
            {
                // 1. Khi 1 nhân viên đã ghép/chat với người dùng đó thì các nhân viên khác KHÔNG ĐƯỢC can thiệp vào đoạn chat đó
                if (conv.AssignedStaffUserId.HasValue && conv.AssignedStaffUserId.Value != senderUserId)
                {
                    var assignedUser = await _userManager.FindByIdAsync(conv.AssignedStaffUserId.Value.ToString());
                    var assignedName = assignedUser?.FullName ?? "cán bộ trực ban khác";
                    return ApiResponse<ChatMessageDto>.ErrorResponse(
                        $"Cuộc hội thoại này đang do cán bộ {assignedName} phụ trách độc quyền. Bạn không thể can thiệp hoặc gửi tin nhắn vào đoạn chat này.");
                }

                // 2. Nếu cuộc trò chuyện chưa có nhân viên phụ trách: chỉ nhân viên ĐANG CÓ LỊCH TRỰC tại thời điểm này mới được tiếp nhận
                if (!conv.AssignedStaffUserId.HasValue)
                {
                    bool isOnDuty = await IsStaffOnDutyAsync(senderUserId);
                    if (!isOnDuty)
                    {
                        return ApiResponse<ChatMessageDto>.ErrorResponse(
                            "Bạn hiện không có trong ca trực tại thời điểm này nên không thể tiếp nhận hoặc gửi tin nhắn vào cuộc trò chuyện này.");
                    }

                    // Tự động gán quyền phụ trách độc quyền cho nhân viên trực này
                    conv.AssignedStaffUserId = senderUserId;
                    _conversationRepo.Update(conv);
                }
            }
            else
            {
                // Nếu người gửi là người dùng/sinh viên và cuộc hội thoại chưa được gán nhân viên: tự động ghép với nhân viên trực hiện tại
                if (!conv.AssignedStaffUserId.HasValue)
                {
                    var matchedStaff = await FindActiveOnDutyStaffAsync(conv.User?.DepartmentId);
                    if (matchedStaff != null)
                    {
                        conv.AssignedStaffUserId = matchedStaff.Id;
                        _conversationRepo.Update(conv);
                    }
                }
            }

            var message = new ChatMessage
            {
                ChatConversationId = conversationId,
                UserId = senderUserId,
                Content = content.Trim(),
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            await _messageRepo.AddAsync(message);
            await _unitOfWork.SaveChangesAsync();

            var dto = new ChatMessageDto
            {
                Id = message.Id,
                ChatConversationId = conversationId,
                UserId = senderUserId,
                SenderName = senderUser?.FullName ?? "Người dùng",
                SenderCardCode = senderUser?.CardCode ?? "",
                SenderRole = primaryRole,
                IsFromStaff = isStaff,
                Content = message.Content,
                SentAt = message.SentAt,
                IsRead = message.IsRead
            };

            return ApiResponse<ChatMessageDto>.SuccessResponse(dto);
        }

        // ─────────────────────────────────────────────────────────────────
        // 5. CLOSE CONVERSATION
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> CloseConversationAsync(int conversationId, int currentUserId, bool isStaff)
        {
            var conv = await _conversationRepo.GetByIdAsync(conversationId);
            if (conv == null)
            {
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy cuộc hội thoại.");
            }

            if (!isStaff && conv.UserId != currentUserId)
            {
                return ApiResponse<bool>.ErrorResponse("Bạn không có quyền kết thúc cuộc trò chuyện này.");
            }

            // Nếu là cán bộ, chỉ người đang phụ trách cuộc hội thoại (hoặc Admin) mới được đóng
            if (isStaff && conv.AssignedStaffUserId.HasValue && conv.AssignedStaffUserId.Value != currentUserId)
            {
                var curUser = await _userManager.FindByIdAsync(currentUserId.ToString());
                var curRoles = curUser != null ? await _userManager.GetRolesAsync(curUser) : new List<string>();
                bool isAdmin = curRoles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
                if (!isAdmin)
                {
                    var assignedUser = await _userManager.FindByIdAsync(conv.AssignedStaffUserId.Value.ToString());
                    var assignedName = assignedUser?.FullName ?? "cán bộ khác";
                    return ApiResponse<bool>.ErrorResponse(
                        $"Chỉ cán bộ đang phụ trách ({assignedName}) mới có quyền kết thúc phiên hỗ trợ này.");
                }
            }

            conv.Status = "Closed";
            conv.EndTime = DateTime.UtcNow;
            _conversationRepo.Update(conv);

            // Tự động đánh dấu tất cả tin nhắn trong phiên đã đóng là đã đọc
            var unreadMessages = await _messageRepo.FindAsync(m => m.ChatConversationId == conversationId && !m.IsRead);
            foreach (var m in unreadMessages)
            {
                m.IsRead = true;
                _messageRepo.Update(m);
            }

            await _unitOfWork.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Đã đóng cuộc hội thoại.");
        }

        // ─────────────────────────────────────────────────────────────────
        // 5b. REOPEN CONVERSATION
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> ReopenConversationAsync(int conversationId, int currentUserId, bool isStaff)
        {
            return ApiResponse<bool>.ErrorResponse("Hệ thống không cho phép mở lại phiên đã kết thúc. Vui lòng tạo phiên hỗ trợ mới.");
        }

        // ─────────────────────────────────────────────────────────────────
        // 5d. DELETE ENTIRE CONVERSATION (CHO PHÉP QUẢN LÝ / ADMIN / NHÂN VIÊN XÓA HỘI THOẠI)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> DeleteConversationAsync(int conversationId, int currentUserId, string currentUserRole)
        {
            try
            {
                var normRole = (currentUserRole ?? "").Trim().ToLower();
                bool isAuthorized = normRole == "admin" ||
                                    normRole == "quan-tri" ||
                                    normRole == "quản trị viên" ||
                                    normRole == "manager" ||
                                    normRole == "quan-ly" ||
                                    normRole == "quản lý" ||
                                    normRole == "departmentmanager" ||
                                    normRole == "employee" ||
                                    normRole == "nhan-vien" ||
                                    normRole == "nhân viên" ||
                                    normRole == "thủ thư";

                if (!isAuthorized && currentUserId > 0)
                {
                    var u = await _userManager.FindByIdAsync(currentUserId.ToString());
                    if (u != null)
                    {
                        var r = await _userManager.GetRolesAsync(u);
                        isAuthorized = r.Any(x => x.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                                                  x.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
                                                  x.Equals("Employee", StringComparison.OrdinalIgnoreCase));
                    }
                }

                if (!isAuthorized)
                {
                    return ApiResponse<bool>.ErrorResponse("Bạn không có quyền xóa cuộc hội thoại. Quyền này dành cho Cán bộ trực ban hoặc Quản trị viên.");
                }

                var conv = await _conversationRepo.GetByIdAsync(conversationId, c => c.ChatMessages);
                if (conv == null)
                {
                    return ApiResponse<bool>.ErrorResponse("Không tìm thấy cuộc trò chuyện.");
                }

                // Xóa mềm tất cả tin nhắn liên quan đến cuộc hội thoại này
                var messages = await _messageRepo.FindAsync(m => m.ChatConversationId == conversationId);
                foreach (var msg in messages)
                {
                    _messageRepo.Remove(msg);
                }

                if (conv.ChatMessages != null && conv.ChatMessages.Count > 0)
                {
                    foreach (var msg in conv.ChatMessages)
                    {
                        _messageRepo.Remove(msg);
                    }
                }

                conv.Status = "Closed";
                conv.EndTime = DateTime.UtcNow;
                _conversationRepo.Remove(conv);
                await _unitOfWork.SaveChangesAsync();

                return ApiResponse<bool>.SuccessResponse(true, "Đã xóa toàn bộ cuộc trò chuyện.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Lỗi khi xóa cuộc trò chuyện: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────────────────────────
        // 5c. DELETE MESSAGE (CHO PHÉP QUẢN LÝ / ADMIN / NHÂN VIÊN XÓA TIN NHẮN)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<DeleteMessageResult>> DeleteMessageAsync(int messageId, int currentUserId, string currentUserRole)
        {
            try
            {
                var normRole = (currentUserRole ?? "").Trim().ToLower();
                bool isAuthorized = normRole == "admin" ||
                                    normRole == "quan-tri" ||
                                    normRole == "quản trị viên" ||
                                    normRole == "manager" ||
                                    normRole == "quan-ly" ||
                                    normRole == "quản lý" ||
                                    normRole == "departmentmanager" ||
                                    normRole == "employee" ||
                                    normRole == "nhan-vien" ||
                                    normRole == "nhân viên" ||
                                    normRole == "thủ thư";

                if (!isAuthorized && currentUserId > 0)
                {
                    var u = await _userManager.FindByIdAsync(currentUserId.ToString());
                    if (u != null)
                    {
                        var r = await _userManager.GetRolesAsync(u);
                        isAuthorized = r.Any(x => x.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                                                  x.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
                                                  x.Equals("Employee", StringComparison.OrdinalIgnoreCase));
                    }
                }

                if (!isAuthorized)
                {
                    return ApiResponse<DeleteMessageResult>.ErrorResponse("Bạn không có quyền xóa tin nhắn. Quyền này dành cho Cán bộ trực ban hoặc Quản trị viên.");
                }

                var message = await _messageRepo.GetByIdAsync(messageId);
                if (message == null)
                {
                    return ApiResponse<DeleteMessageResult>.ErrorResponse("Không tìm thấy tin nhắn.");
                }

                // Kiểm tra độc quyền: không cho nhân viên khác can thiệp xóa tin nhắn
                var conv = await _conversationRepo.GetByIdAsync(message.ChatConversationId);
                if (conv != null && conv.AssignedStaffUserId.HasValue && conv.AssignedStaffUserId.Value != currentUserId)
                {
                    bool isAdmin = normRole.Contains("admin");
                    if (!isAdmin)
                    {
                        return ApiResponse<DeleteMessageResult>.ErrorResponse("Bạn không có quyền xóa tin nhắn trong cuộc trò chuyện do cán bộ khác phụ trách.");
                    }
                }

                int conversationId = message.ChatConversationId;
                _messageRepo.Remove(message); // Kích hoạt xóa mềm (soft-delete) của BaseEntity
                await _unitOfWork.SaveChangesAsync();

                return ApiResponse<DeleteMessageResult>.SuccessResponse(new DeleteMessageResult
                {
                    MessageId = messageId,
                    ConversationId = conversationId
                }, "Đã xóa tin nhắn thành công.");
            }
            catch (Exception ex)
            {
                return ApiResponse<DeleteMessageResult>.ErrorResponse($"Lỗi khi xóa tin nhắn: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────────────────────────
        // 6. MARK MESSAGES AS READ
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<bool>> MarkMessagesAsReadAsync(int conversationId, int currentUserId, bool isStaff)
        {
            var conversations = await _conversationRepo.FindAsync(c => c.Id == conversationId);
            var conv = conversations.FirstOrDefault();
            if (conv == null)
            {
                return ApiResponse<bool>.ErrorResponse("Không tìm thấy cuộc hội thoại.");
            }

            if (!isStaff && conv.UserId != currentUserId)
            {
                return ApiResponse<bool>.ErrorResponse("Bạn không có quyền truy cập cuộc trò chuyện này.");
            }

            var messages = await _messageRepo.FindAsync(
                m => m.ChatConversationId == conversationId && m.UserId != currentUserId && !m.IsRead
            );

            bool changed = false;
            foreach (var m in messages)
            {
                m.IsRead = true;
                _messageRepo.Update(m);
                changed = true;
            }

            if (changed)
            {
                await _unitOfWork.SaveChangesAsync();
            }

            return ApiResponse<bool>.SuccessResponse(true);
        }

        // ─────────────────────────────────────────────────────────────────
        // 6b. TIẾP NHẬN CUỘC TRÒ CHUYỆN (DÀNH CHO CÁN BỘ TRỰC / QUẢN LÝ / ADMIN)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<ChatConversationDto>> AssignConversationAsync(int conversationId, int staffUserId)
        {
            var conversations = await _conversationRepo.FindAsync(
                c => c.Id == conversationId,
                c => c.User,
                c => c.User.Department,
                c => c.ChatMessages
            );
            var conv = conversations.FirstOrDefault();
            if (conv == null)
            {
                return ApiResponse<ChatConversationDto>.ErrorResponse("Không tìm thấy cuộc hội thoại.");
            }

            var staffUser = await _userManager.FindByIdAsync(staffUserId.ToString());
            if (staffUser == null)
            {
                return ApiResponse<ChatConversationDto>.ErrorResponse("Tài khoản cán bộ không tồn tại.");
            }

            var roles = await _userManager.GetRolesAsync(staffUser);
            bool isAdmin = roles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
            bool isManager = roles.Any(r => r.Equals("Manager", StringComparison.OrdinalIgnoreCase));

            if (!isAdmin && !isManager)
            {
                bool isOnDuty = await IsStaffOnDutyAsync(staffUserId);
                if (!isOnDuty)
                {
                    return ApiResponse<ChatConversationDto>.ErrorResponse(
                        "Bạn hiện không có trong ca trực tại thời điểm này nên không thể tiếp nhận cuộc trò chuyện.");
                }
            }

            if (conv.AssignedStaffUserId.HasValue && conv.AssignedStaffUserId.Value != staffUserId && !isAdmin)
            {
                var currentAssigned = await _userManager.FindByIdAsync(conv.AssignedStaffUserId.Value.ToString());
                return ApiResponse<ChatConversationDto>.ErrorResponse(
                    $"Cuộc trò chuyện này đã do cán bộ {currentAssigned?.FullName ?? "khác"} tiếp nhận độc quyền.");
            }

            conv.AssignedStaffUserId = staffUserId;
            _conversationRepo.Update(conv);
            await _unitOfWork.SaveChangesAsync();

            var dto = await MapConversationDtoAsync(conv);
            return ApiResponse<ChatConversationDto>.SuccessResponse(dto, "Tiếp nhận cuộc trò chuyện thành công.");
        }

        // ─────────────────────────────────────────────────────────────────
        // 7. GET ON-DUTY STAFF (ƯU TIÊN CÁN BỘ/QUẢN LÝ ĐƠN VỊ CỦA PHÒNG CÓ CA TRỰC)
        // ─────────────────────────────────────────────────────────────────
        public async Task<ApiResponse<List<OnDutyStaffDto>>> GetOnDutyStaffAsync(int? roomId = null, int? departmentId = null)
        {
            var nowUtc = DateTime.UtcNow;
            var vnTime = nowUtc.AddHours(7); // Giờ Việt Nam (UTC+7)
            var today = vnTime.Date;
            var currentTime = vnTime.TimeOfDay;

            int? targetDepartmentId = departmentId;
            string? roomName = null;

            if (roomId.HasValue && roomId.Value > 0)
            {
                var room = await _roomRepo.GetByIdAsync(roomId.Value, r => r.RoomType);
                if (room != null)
                {
                    targetDepartmentId = room.RoomType?.DepartmentId;
                    roomName = $"{room.RoomCode} ({room.Name})";
                }
            }

            var allDepartments = await _departmentRepo.GetAllAsync();
            var libraryDept = allDepartments.FirstOrDefault(d =>
                (d.Type != null && d.Type.Equals("Library", StringComparison.OrdinalIgnoreCase)) ||
                (d.Name != null && d.Name.Contains("Thư viện", StringComparison.OrdinalIgnoreCase)));
            int? libraryDeptId = libraryDept?.Id;

            var shifts = await _shiftRepo.GetAllAsync(s => s.Employees);
            var todayShifts = shifts
                .Where(s => s.Date.Date == today && s.Status != "Hủy")
                .ToList();

            var allEmployees = await _employeeRepo.GetAllAsync(
                e => e.User,
                e => e.User.Department
            );
            var employeeDict = allEmployees.ToDictionary(e => e.Id);

            var result = new List<OnDutyStaffDto>();

            foreach (var shift in todayShifts)
            {
                bool isActive = (shift.StartTime <= currentTime && currentTime <= shift.EndTime) || shift.Status == "Đang trực";

                foreach (var empSummary in shift.Employees)
                {
                    if (employeeDict.TryGetValue(empSummary.Id, out var emp) && emp.User != null)
                    {
                        // Nếu người dùng chọn phòng cụ thể, chỉ chọn nhân sự thuộc đơn vị của phòng đó
                        if (targetDepartmentId.HasValue && emp.User.DepartmentId != targetDepartmentId.Value)
                        {
                            continue;
                        }

                        var roles = await _userManager.GetRolesAsync(emp.User);
                        var primaryRole = ResolvePrimaryRole(roles);
                        bool isLibraryStaff = (libraryDeptId.HasValue && emp.User.DepartmentId == libraryDeptId.Value) ||
                                              (emp.User.Department?.Name?.Contains("Thư viện", StringComparison.OrdinalIgnoreCase) == true);

                        string defaultPosition = isLibraryStaff
                            ? (primaryRole == "Manager" ? "Quản lý Thư viện" : "Thủ thư")
                            : (primaryRole == "Manager" ? "Quản lý đơn vị" : "Nhân viên trực ban");

                        result.Add(new OnDutyStaffDto
                        {
                            EmployeeId = emp.Id,
                            UserId = emp.UserId,
                            Code = emp.Code,
                            FullName = emp.User.FullName,
                            Position = !string.IsNullOrWhiteSpace(emp.Position) ? emp.Position : defaultPosition,
                            DepartmentId = emp.User.DepartmentId,
                            DepartmentName = emp.User.Department?.Name ?? (targetDepartmentId.HasValue ? "Đơn vị quản lý phòng" : "Thư viện HUIT"),
                            Role = primaryRole,
                            ShiftName = shift.Name ?? $"Ca trực {emp.User.Department?.Name ?? "đơn vị"}",
                            ShiftTimeRange = $"{shift.StartTime:hh\\:mm} - {shift.EndTime:hh\\:mm}",
                            IsActiveShift = isActive,
                            IsOnline = true
                        });
                    }
                }
            }

            // Ưu tiên:
            // 1. Đang trong ca trực hiện tại (IsActiveShift == true)
            // 2. Nhân sự thuộc Thư viện HUIT (nếu người dùng không chỉ định phòng/đơn vị cụ thể)
            // 3. Thủ thư / Nhân viên trực ban
            // 4. Quản lý đơn vị
            if (!targetDepartmentId.HasValue && libraryDeptId.HasValue)
            {
                result = result
                    .OrderByDescending(s => s.IsActiveShift)
                    .ThenByDescending(s => s.DepartmentId == libraryDeptId.Value)
                    .ThenByDescending(s => s.Position == "Thủ thư" || s.Role == "Employee")
                    .ThenByDescending(s => s.Role == "Manager")
                    .ToList();
            }
            else
            {
                result = result
                    .OrderByDescending(s => s.IsActiveShift)
                    .ThenByDescending(s => s.Role == "Manager")
                    .ToList();
            }

            // Nếu hôm nay đơn vị chưa có ca trực cụ thể, lấy thông tin cán bộ phụ trách nhưng ĐÁNH DẤU RÕ RÀNG là IsActiveShift = false
            if (!result.Any())
            {
                var departmentStaffQuery = allEmployees
                    .Where(e => e.User != null && e.Status != "Nghỉ việc");

                if (targetDepartmentId.HasValue)
                {
                    departmentStaffQuery = departmentStaffQuery.Where(e => e.User.DepartmentId == targetDepartmentId.Value);
                }
                else if (libraryDeptId.HasValue)
                {
                    // Ưu tiên nhân sự Thư viện khi người dùng không chọn phòng cụ thể
                    departmentStaffQuery = departmentStaffQuery
                        .OrderByDescending(e => e.User.DepartmentId == libraryDeptId.Value)
                        .ThenByDescending(e => e.Position == "Thủ thư" || e.Position == "Quản lý Thư viện");
                }

                var departmentStaff = departmentStaffQuery.Take(4).ToList();

                foreach (var emp in departmentStaff)
                {
                    var roles = await _userManager.GetRolesAsync(emp.User);
                    var primaryRole = ResolvePrimaryRole(roles);
                    bool isLibraryStaff = (libraryDeptId.HasValue && emp.User.DepartmentId == libraryDeptId.Value) ||
                                          (emp.User.Department?.Name?.Contains("Thư viện", StringComparison.OrdinalIgnoreCase) == true);

                    string defaultPosition = isLibraryStaff
                        ? (primaryRole == "Manager" ? "Quản lý Thư viện" : "Thủ thư")
                        : (primaryRole == "Manager" ? "Quản lý đơn vị" : "Nhân viên");

                    result.Add(new OnDutyStaffDto
                    {
                        EmployeeId = emp.Id,
                        UserId = emp.UserId,
                        Code = emp.Code,
                        FullName = emp.User.FullName,
                        Position = !string.IsNullOrWhiteSpace(emp.Position) ? emp.Position : defaultPosition,
                        DepartmentId = emp.User.DepartmentId,
                        DepartmentName = emp.User.Department?.Name ?? (isLibraryStaff ? "Thư viện HUIT" : "Đơn vị quản lý"),
                        Role = primaryRole,
                        ShiftName = "Chưa có ca trực hôm nay",
                        ShiftTimeRange = "Ngoài giờ trực",
                        IsActiveShift = false,
                        IsOnline = false
                    });
                }
            }

            return ApiResponse<List<OnDutyStaffDto>>.SuccessResponse(result);
        }

        // ─────────────────────────────────────────────────────────────────
        // 8. TÌM NHÂN VIÊN TRỰC BAN ĐANG TRONG CA TRỰC ĐỂ GHÉP CẶP VỚI NGƯỜI DÙNG
        // ─────────────────────────────────────────────────────────────────
        public async Task<User?> FindActiveOnDutyStaffAsync(int? departmentId = null)
        {
            var nowUtc = DateTime.UtcNow;
            var vnTime = nowUtc.AddHours(7); // Giờ Việt Nam (UTC+7)
            var today = vnTime.Date;
            var currentTime = vnTime.TimeOfDay;

            var shifts = await _shiftRepo.GetAllAsync(s => s.Employees);
            var todayShifts = shifts
                .Where(s => s.Date.Date == today && s.Status != "Hủy")
                .ToList();

            var allEmployees = await _employeeRepo.GetAllAsync(e => e.User, e => e.User.Department);

            // 1. Tìm các ca trực đang hoạt động tại thời điểm hiện tại (StartTime <= now <= EndTime hoặc Status == "Đang trực")
            var activeShifts = todayShifts
                .Where(s => (s.StartTime <= currentTime && currentTime <= s.EndTime) || s.Status == "Đang trực")
                .ToList();

            var activeEmployeeIds = activeShifts
                .SelectMany(s => s.Employees)
                .Select(e => e.Id)
                .Distinct()
                .ToList();

            var onDutyEmployees = allEmployees
                .Where(e => activeEmployeeIds.Contains(e.Id) && e.User != null && e.Status != "Nghỉ việc")
                .ToList();

            // Nếu người dùng thuộc đơn vị cụ thể, ưu tiên nhân viên trực của đơn vị đó
            if (departmentId.HasValue)
            {
                var deptMatches = onDutyEmployees.Where(e => e.User?.DepartmentId == departmentId.Value).ToList();
                if (deptMatches.Any())
                {
                    onDutyEmployees = deptMatches;
                }
            }

            // Đếm số lượng cuộc hội thoại đang mở (Open) mà từng nhân viên đang phụ trách để cân bằng tải
            var openConversations = await _conversationRepo.FindAsync(c => c.Status == "Open" && c.AssignedStaffUserId.HasValue);
            var convCountDict = openConversations
                .GroupBy(c => c.AssignedStaffUserId!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            if (onDutyEmployees.Any())
            {
                // Chọn nhân viên đang trực có số cuộc hội thoại đang xử lý ít nhất
                var chosen = onDutyEmployees
                    .OrderBy(e => convCountDict.TryGetValue(e.UserId, out var cnt) ? cnt : 0)
                    .FirstOrDefault();
                if (chosen?.User != null)
                {
                    return chosen.User;
                }
            }

            // 2. Nếu tại phút này chưa có ca trực nào đang hoạt động (chưa đến giờ trực hoặc ngoài ca):
            // Tuyệt đối không tự gán bừa cho nhân viên chưa đến ca trực.
            return null;
        }

        // ─────────────────────────────────────────────────────────────────
        // 9. KIỂM TRA NHÂN VIÊN CÓ ĐANG TRONG CA TRỰC TẠI THỜI ĐIỂM HIỆN TẠI KHÔNG
        // ─────────────────────────────────────────────────────────────────
        public async Task<bool> IsStaffOnDutyAsync(int staffUserId)
        {
            var user = await _userManager.FindByIdAsync(staffUserId.ToString());
            if (user == null) return false;

            var roles = await _userManager.GetRolesAsync(user);
            // Quản trị viên (Admin) và Quản lý đơn vị (Manager) luôn có quyền giám sát/hỗ trợ toàn hệ thống
            if (roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) ||
                roles.Contains("Manager", StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }

            var nowUtc = DateTime.UtcNow;
            var vnTime = nowUtc.AddHours(7);
            var today = vnTime.Date;
            var currentTime = vnTime.TimeOfDay;

            var emp = (await _employeeRepo.FindAsync(e => e.UserId == staffUserId)).FirstOrDefault();
            if (emp == null) return false;

            var shifts = await _shiftRepo.GetAllAsync(s => s.Employees);
            var todayShifts = shifts
                .Where(s => s.Date.Date == today && s.Status != "Hủy")
                .ToList();

            var myShiftsToday = todayShifts
                .Where(s => s.Employees.Any(e => e.Id == emp.Id))
                .ToList();

            if (myShiftsToday.Any())
            {
                return myShiftsToday.Any(s =>
                    (s.StartTime <= currentTime && currentTime <= s.EndTime) ||
                    s.Status == "Đang trực");
            }

            // Nếu hôm nay nhân viên không có ca trực nào được phân công hoặc chưa đến ca:
            return false;
        }

        // ─────────────────────────────────────────────────────────────────
        // HELPER MAPPER
        // ─────────────────────────────────────────────────────────────────
        private async Task<ChatConversationDto> MapConversationDtoAsync(ChatConversation conv)
        {
            var userRoles = conv.User != null ? await _userManager.GetRolesAsync(conv.User) : new List<string>();
            var userPrimaryRole = ResolvePrimaryRole(userRoles);

            // Lấy thông tin cán bộ trực ban đang phụ trách độc quyền
            int? assignedStaffId = conv.AssignedStaffUserId;
            string? assignedStaffName = null;
            string? assignedStaffCardCode = null;
            string? assignedStaffRole = null;
            string? assignedStaffPosition = null;
            string? assignedStaffShiftName = null;

            if (assignedStaffId.HasValue)
            {
                var staffUser = await _userManager.FindByIdAsync(assignedStaffId.Value.ToString());
                if (staffUser != null)
                {
                    assignedStaffName = staffUser.FullName;
                    assignedStaffCardCode = staffUser.CardCode;
                    var staffRoles = await _userManager.GetRolesAsync(staffUser);
                    assignedStaffRole = ResolvePrimaryRole(staffRoles);

                    var staffEmp = (await _employeeRepo.FindAsync(e => e.UserId == assignedStaffId.Value)).FirstOrDefault();
                    assignedStaffPosition = staffEmp?.Position;

                    // Lấy ca trực hôm nay của nhân viên nếu có
                    var nowUtc = DateTime.UtcNow;
                    var vnTime = nowUtc.AddHours(7);
                    var today = vnTime.Date;
                    var currentTime = vnTime.TimeOfDay;
                    if (staffEmp != null)
                    {
                        var shifts = await _shiftRepo.GetAllAsync(s => s.Employees);
                        var sToday = shifts.FirstOrDefault(s => s.Date.Date == today && s.Status != "Hủy" && s.Employees.Any(e => e.Id == staffEmp.Id));
                        if (sToday != null)
                        {
                            bool isActive = (sToday.StartTime <= currentTime && currentTime <= sToday.EndTime) || sToday.Status == "Đang trực";
                            assignedStaffShiftName = isActive
                                ? (sToday.Name ?? $"{sToday.StartTime:hh\\:mm} - {sToday.EndTime:hh\\:mm}")
                                : (currentTime < sToday.StartTime ? $"Chưa đến ca: {sToday.Name ?? $"{sToday.StartTime:hh\\:mm} - {sToday.EndTime:hh\\:mm}"}" : "Đã hết ca trực");
                        }
                    }
                }
            }

            // Lấy toàn bộ tin nhắn chưa bị xóa mềm, đã sắp xếp
            var rawMessages = (conv.ChatMessages ?? new List<ChatMessage>())
                .Where(m => !m.IsDeleted)
                .ToList();
            var orderedMessages = rawMessages.OrderBy(m => m.SentAt).ToList();

            // Lấy danh sách Users liên quan trong tin nhắn để map tên người gửi
            var senderUserIds = orderedMessages.Select(m => m.UserId).Distinct().ToList();
            var userMap = new Dictionary<int, (string Name, string CardCode, string Role, bool IsStaff)>();

            foreach (var uid in senderUserIds)
            {
                var u = await _userManager.FindByIdAsync(uid.ToString());
                if (u != null)
                {
                    var r = await _userManager.GetRolesAsync(u);
                    bool isStaff = r.Any(x => x.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                                              x.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
                                              x.Equals("Employee", StringComparison.OrdinalIgnoreCase));
                    userMap[uid] = (u.FullName, u.CardCode, ResolvePrimaryRole(r), isStaff);
                }
            }

            var messageDtos = orderedMessages.Select(m =>
            {
                userMap.TryGetValue(m.UserId, out var sender);
                return new ChatMessageDto
                {
                    Id = m.Id,
                    ChatConversationId = m.ChatConversationId,
                    UserId = m.UserId,
                    SenderName = sender.Name ?? "Người dùng",
                    SenderCardCode = sender.CardCode ?? "",
                    SenderRole = sender.Role ?? "User",
                    IsFromStaff = sender.IsStaff,
                    Content = m.Content,
                    SentAt = m.SentAt,
                    IsRead = m.IsRead
                };
            }).ToList();

            var lastMessage = orderedMessages.LastOrDefault();
            var isClosed = string.Equals(conv.Status, "Closed", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(conv.Status, "Ended", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(conv.Status, "Đã đóng", StringComparison.OrdinalIgnoreCase);
            var unreadCount = isClosed
                ? 0
                : orderedMessages.Count(m => m.UserId == conv.UserId && !m.IsRead);

            return new ChatConversationDto
            {
                Id = conv.Id,
                UserId = conv.UserId,
                UserName = conv.User?.FullName ?? "Người dùng",
                UserCardCode = conv.User?.CardCode ?? "",
                UserEmail = conv.User?.Email ?? "",
                DepartmentName = conv.User?.Department?.Name,
                UserRole = userPrimaryRole,
                AssignedStaffUserId = assignedStaffId,
                AssignedStaffName = assignedStaffName,
                AssignedStaffCardCode = assignedStaffCardCode,
                AssignedStaffRole = assignedStaffRole,
                AssignedStaffPosition = assignedStaffPosition,
                AssignedStaffShiftName = assignedStaffShiftName,
                StartTime = conv.StartTime,
                EndTime = conv.EndTime,
                Status = conv.Status ?? "Open",
                LastMessageContent = lastMessage?.Content,
                LastMessageTime = lastMessage?.SentAt,
                UnreadCount = unreadCount,
                Messages = messageDtos
            };
        }

        private static string ResolvePrimaryRole(IList<string>? roles)
        {
            if (roles == null || roles.Count == 0) return "User";
            if (roles.Contains("Admin", StringComparer.OrdinalIgnoreCase)) return "Admin";
            if (roles.Contains("Manager", StringComparer.OrdinalIgnoreCase)) return "Manager";
            if (roles.Contains("Employee", StringComparer.OrdinalIgnoreCase)) return "Employee";
            if (roles.Contains("Lecturer", StringComparer.OrdinalIgnoreCase)) return "Lecturer";
            if (roles.Contains("Student", StringComparer.OrdinalIgnoreCase)) return "Student";
            return roles.FirstOrDefault() ?? "User";
        }
    }
}
