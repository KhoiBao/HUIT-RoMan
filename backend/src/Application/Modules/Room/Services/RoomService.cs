using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using HUIT_RoMan.Application.Modules.Booking.Services;
using HUIT_RoMan.Application.Modules.Room.DTOs;
using HUIT_RoMan.Domain;
using HUIT_RoMan.Domain.Entities;
using HUIT_RoMan.Application.Common.Interfaces;
using HUIT_RoMan.Application.Common.Models;

namespace HUIT_RoMan.Application.Modules.Room.Services
{
    public class RoomService : IRoomService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IRepository<Domain.Entities.Room> _roomRepo;
        private readonly IRepository<RoomType> _roomTypeRepo;
        private readonly IRepository<BookingDetail> _bookingDetailRepo;
        private readonly ICurrentUserService _currentUser;

        public RoomService(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _roomRepo = _unitOfWork.Repository<Domain.Entities.Room>();
            _roomTypeRepo = _unitOfWork.Repository<RoomType>();
            _bookingDetailRepo = _unitOfWork.Repository<BookingDetail>();
            _currentUser = currentUser;
        }

        public async Task<ApiResponse<IEnumerable<RoomDto>>> GetAllAsync()
        {
            var rooms = await _roomRepo.GetAllAsync(r => r.RoomType, r => r.RoomType.Department, r => r.RoomEquipments);

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                rooms = rooms.Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value).ToList();
            }

            if (StudentBookingPolicy.IsStudent(_currentUser.Role))
            {
                rooms = rooms.Where(r => StudentBookingPolicy.IsBookableRoomType(r.RoomType?.Name)).ToList();
            }

            var allRoomEquips = await _unitOfWork.Repository<RoomEquipment>().FindAsync(re => !re.IsDeleted, re => re.Equipment);
            var equipByRoom = allRoomEquips.GroupBy(re => re.RoomId).ToDictionary(g => g.Key, g => g.ToList());

            foreach (var r in rooms)
            {
                var equips = equipByRoom.TryGetValue(r.Id, out var eqList) ? eqList : new List<RoomEquipment>();
                var hasMaintEquip = equips.Any(re =>
                    RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                    (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status)));

                var resolved = hasMaintEquip ? RoomStatuses.Maintenance : ResolveRoomStatus(r);
                if (!string.Equals(r.Status, resolved, System.StringComparison.OrdinalIgnoreCase))
                {
                    r.Status = resolved;
                    _roomRepo.Update(r);
                }
            }
            await _unitOfWork.SaveChangesAsync();

            var dtos = rooms.Select(r =>
            {
                var equips = equipByRoom.TryGetValue(r.Id, out var eqList) ? eqList : new List<RoomEquipment>();
                var maintEquips = equips.Where(re =>
                    RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                    (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status))
                ).ToList();
                var hasMaintEquip = maintEquips.Any();
                var maintNames = maintEquips.Select(re => re.Equipment?.Name ?? "Thiết bị").Distinct().ToList();

                return new RoomDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    RoomCode = r.RoomCode,
                    Building = r.Building,
                    Floor = r.Floor,
                    RoomNumber = r.RoomNumber,
                    Capacity = r.Capacity,
                    Status = hasMaintEquip ? RoomStatuses.Maintenance : ResolveRoomStatus(r),
                    Description = r.Description,
                    RoomTypeId = r.RoomTypeId,
                    RoomTypeName = r.RoomType?.Name,
                    IsBookingByPeriod = r.RoomType?.IsBookingByPeriod ?? false,
                    DepartmentId = r.RoomType?.DepartmentId,
                    DepartmentName = r.RoomType?.Department?.Name,
                    HasMaintenanceEquipment = hasMaintEquip,
                    MaintenanceEquipments = maintNames,
                };
            }).ToList();
            
            return ApiResponse<IEnumerable<RoomDto>>.SuccessResponse(dtos);
        }

        public async Task<ApiResponse<RoomDto>> GetByIdAsync(int id)
        {
            var r = await _roomRepo.GetByIdAsync(id, r => r.RoomType, r => r.RoomType.Department, r => r.RoomEquipments);
            
            if (r == null) return ApiResponse<RoomDto>.ErrorResponse("Không tìm thấy phòng");

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                if (r.RoomType?.DepartmentId != _currentUser.DepartmentId.Value)
                {
                    return ApiResponse<RoomDto>.ErrorResponse("Bạn không có quyền xem phòng của đơn vị khác.");
                }
            }

            var roomEquips = await _unitOfWork.Repository<RoomEquipment>().FindAsync(re => re.RoomId == id && !re.IsDeleted, re => re.Equipment);
            var maintEquips = roomEquips.Where(re =>
                RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status))
            ).ToList();
            var hasMaintEquip = maintEquips.Any();
            var maintNames = maintEquips.Select(re => re.Equipment?.Name ?? "Thiết bị").Distinct().ToList();

            var resolvedStatus = hasMaintEquip ? RoomStatuses.Maintenance : ResolveRoomStatus(r);
            if (!string.Equals(r.Status, resolvedStatus, System.StringComparison.OrdinalIgnoreCase))
            {
                r.Status = resolvedStatus;
                _roomRepo.Update(r);
                await _unitOfWork.SaveChangesAsync();
            }

            var dto = new RoomDto
            {
                Id = r.Id,
                Name = r.Name,
                RoomCode = r.RoomCode,
                Building = r.Building,
                Floor = r.Floor,
                RoomNumber = r.RoomNumber,
                Capacity = r.Capacity,
                Status = resolvedStatus,
                Description = r.Description,
                RoomTypeId = r.RoomTypeId,
                RoomTypeName = r.RoomType?.Name,
                IsBookingByPeriod = r.RoomType?.IsBookingByPeriod ?? false,
                DepartmentId = r.RoomType?.DepartmentId,
                DepartmentName = r.RoomType?.Department?.Name,
                HasMaintenanceEquipment = hasMaintEquip,
                MaintenanceEquipments = maintNames,
            };
            
            return ApiResponse<RoomDto>.SuccessResponse(dto);
        }

        public async Task<ApiResponse<RoomDto>> CreateAsync(CreateRoomDto request)
        {
            if (request.Capacity <= 0)
                return ApiResponse<RoomDto>.ErrorResponse("Sức chứa phòng phải lớn hơn 0.");
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Building)
                || string.IsNullOrWhiteSpace(request.Floor) || string.IsNullOrWhiteSpace(request.RoomNumber))
                return ApiResponse<RoomDto>.ErrorResponse("Tên phòng, tòa, tầng và số phòng là bắt buộc.");
            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                var roomType = await _roomTypeRepo.GetByIdAsync(request.RoomTypeId);
                if (roomType == null || roomType.DepartmentId != _currentUser.DepartmentId.Value)
                {
                    return ApiResponse<RoomDto>.ErrorResponse("Bạn chỉ có thể tạo phòng cho loại phòng thuộc đơn vị của mình.");
                }
            }

            var generatedRoomCode = GenerateRoomCode(request.RoomCode, request.Building, request.Floor, request.RoomNumber);
            var duplicateRoom = await _roomRepo.FindAsync(x => x.RoomCode.ToUpper() == generatedRoomCode.ToUpper() && !x.IsDeleted);
            if (duplicateRoom.Any())
            {
                var other = duplicateRoom.First();
                return ApiResponse<RoomDto>.ErrorResponse($"Mã phòng '{generatedRoomCode}' đã tồn tại trong hệ thống (thuộc phòng '{other.Name}'). Vui lòng chọn mã phòng khác.");
            }

            var room = new Domain.Entities.Room
            {
                Name = request.Name.Trim(),
                RoomCode = generatedRoomCode,
                Building = request.Building.Trim(),
                Floor = request.Floor.Trim(),
                RoomNumber = request.RoomNumber.Trim(),
                Capacity = request.Capacity,
                Status = "Trống",
                Description = request.Description?.Trim(),
                RoomTypeId = request.RoomTypeId
            };

            try
            {
                await _roomRepo.AddAsync(room);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return ApiResponse<RoomDto>.ErrorResponse($"Không thể tạo phòng vì mã phòng '{generatedRoomCode}' bị trùng lặp trong cơ sở dữ liệu. Vui lòng thử lại với mã khác.");
            }

            var result = await GetByIdAsync(room.Id);
            return ApiResponse<RoomDto>.SuccessResponse(result.Data, "Tạo phòng thành công");
        }

        public async Task<ApiResponse<bool>> UpdateAsync(int id, UpdateRoomDto request)
        {
            if (request.Capacity <= 0)
                return ApiResponse<bool>.ErrorResponse("Sức chứa phòng phải lớn hơn 0.");
            var normalizedStatus = request.Status switch
            {
                "Available" or "Trống" => RoomStatuses.Available,
                "InUse" or "Đang sử dụng" => RoomStatuses.InUse,
                "Maintenance" or "Bảo trì" => RoomStatuses.Maintenance,
                _ => null
            };
            if (normalizedStatus == null)
                return ApiResponse<bool>.ErrorResponse("Trạng thái phòng không hợp lệ.");

            if (normalizedStatus == RoomStatuses.Available || normalizedStatus == RoomStatuses.InUse)
            {
                var roomEquips = await _unitOfWork.Repository<RoomEquipment>().FindAsync(
                    re => re.RoomId == id && !re.IsDeleted,
                    re => re.Equipment
                );
                var maintEquips = roomEquips.Where(re =>
                    RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                    (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status))
                ).ToList();

                if (maintEquips.Any())
                {
                    var names = string.Join(", ", maintEquips.Select(e => e.Equipment?.Name ?? "Thiết bị").Distinct());
                    return ApiResponse<bool>.ErrorResponse(
                        $"Không thể chuyển phòng sang trạng thái Sẵn sàng vì phòng đang có thiết bị bảo trì/hỏng hóc ({names}). Vui lòng sửa chữa hoặc thu hồi thiết bị trước khi mở lại phòng.");
                }
            }
            var r = await _roomRepo.GetByIdAsync(id, r => r.RoomType, r => r.RoomType.Department);
            if (r == null) return ApiResponse<bool>.ErrorResponse("Không tìm thấy phòng");

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                if (r.RoomType?.DepartmentId != _currentUser.DepartmentId.Value)
                {
                    return ApiResponse<bool>.ErrorResponse("Bạn không có quyền sửa phòng của đơn vị khác.");
                }
            }

            var targetRoomCode = GenerateRoomCode(request.RoomCode, request.Building, request.Floor, request.RoomNumber);
            var duplicateRoom = await _roomRepo.FindAsync(x => x.RoomCode.ToUpper() == targetRoomCode.ToUpper() && x.Id != id && !x.IsDeleted);
            if (duplicateRoom.Any())
            {
                var other = duplicateRoom.First();
                return ApiResponse<bool>.ErrorResponse($"Mã phòng '{targetRoomCode}' đã được sử dụng bởi phòng '{other.Name}' (ID: {other.Id}). Vui lòng kiểm tra lại thông tin Tòa/Tầng/Số phòng hoặc đổi mã phòng khác.");
            }

            r.Name = request.Name.Trim();
            r.RoomCode = targetRoomCode;
            r.Building = request.Building.Trim();
            r.Floor = request.Floor.Trim();
            r.RoomNumber = request.RoomNumber.Trim();
            r.Capacity = request.Capacity;
            r.Status = normalizedStatus;
            r.Description = request.Description?.Trim();
            r.RoomTypeId = request.RoomTypeId;

            try
            {
                _roomRepo.Update(r);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return ApiResponse<bool>.ErrorResponse($"Không thể cập nhật vì mã phòng '{targetRoomCode}' bị trùng lặp trong cơ sở dữ liệu. Vui lòng nhập mã phòng khác.");
            }
            
            return ApiResponse<bool>.SuccessResponse(true, "Cập nhật thành công");
        }

        /// <summary>
        /// Chuẩn hóa mã viết tắt của tòa nhà:
        /// - Khi tên tòa nhà dài nhiều từ như "Thư viện" -> lấy chữ cái đầu mỗi từ in hoa: "TV"
        /// - Tự động lược bỏ tiền tố "Tòa", "Toà", "Khu", "Nhà" nếu theo sau là tên (VD: "Tòa A" -> "A", "Tòa nhà Thư viện" -> "TV")
        /// - Nếu là chữ cái đơn hoặc mã viết tắt ngắn (VD: "A", "B", "TV", "CNTT") -> giữ nguyên in hoa
        /// </summary>
        public static string GetBuildingCode(string? building)
        {
            if (string.IsNullOrWhiteSpace(building)) return string.Empty;

            var words = building.Trim()
                .Split(new[] { ' ', '\t', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            if (words.Count == 0) return string.Empty;

            // Bỏ tiền tố thừa nếu có
            if (words.Count > 1)
            {
                var firstLower = RemoveDiacritics(words[0]).ToLowerInvariant();
                if (firstLower == "toa" || firstLower == "khu" || firstLower == "nha")
                {
                    words.RemoveAt(0);
                    if (words.Count > 1 && RemoveDiacritics(words[0]).ToLowerInvariant() == "nha")
                    {
                        words.RemoveAt(0);
                    }
                }
            }

            if (words.Count == 0) return string.Empty;

            // Nếu chỉ còn 1 từ (VD: "A", "B", "TV", "CNTT")
            if (words.Count == 1)
            {
                var single = RemoveDiacritics(words[0]);
                if (single.Length <= 4 || single.All(char.IsUpper))
                {
                    return single.ToUpperInvariant();
                }
            }

            // Nhiều từ: Lấy chữ cái đầu tiên của mỗi chữ in hoa lên (VD: "Thư viện" -> "TV")
            var sb = new System.Text.StringBuilder();
            foreach (var w in words)
            {
                var clean = RemoveDiacritics(w);
                if (clean.Length > 0 && char.IsLetterOrDigit(clean[0]))
                {
                    sb.Append(char.ToUpperInvariant(clean[0]));
                }
            }

            return sb.Length > 0 ? sb.ToString() : RemoveDiacritics(building.Trim()).ToUpperInvariant();
        }

        /// <summary>
        /// Tạo mã phòng chuẩn hóa từ Tòa nhà, Tầng và Số phòng:
        /// VD: Tòa "Thư viện" + Tầng "3" + Số phòng "02" -> "TV302"
        /// </summary>
        public static string GenerateRoomCode(string? customRoomCode, string building, string floor, string roomNumber)
        {
            if (!string.IsNullOrWhiteSpace(customRoomCode))
            {
                var trimmed = customRoomCode.Trim();
                // Nếu người dùng nhập mã phòng hợp lệ (không chứa khoảng trắng hoặc chữ dài "Thư" / "Viện")
                if (!trimmed.Contains(' ') && !trimmed.Contains("thư", StringComparison.OrdinalIgnoreCase) && !trimmed.Contains("viện", StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.ToUpperInvariant();
                }
            }

            var bCode = GetBuildingCode(building);

            // Rút trích chữ số của tầng (VD: "Tầng 3" -> "3", "3" -> "3")
            var floorMatch = System.Text.RegularExpressions.Regex.Match(floor ?? string.Empty, @"\d+");
            var floorDigits = floorMatch.Success ? floorMatch.Value : string.Empty;

            var rNum = (roomNumber ?? string.Empty).Trim();

            // Nếu số phòng đã bắt đầu bằng số tầng (VD: tầng 3, số phòng 302), không lặp lại số tầng
            if (!string.IsNullOrEmpty(floorDigits) && rNum.StartsWith(floorDigits))
            {
                return $"{bCode}{rNum}".ToUpperInvariant();
            }

            return $"{bCode}{floorDigits}{rNum}".ToUpperInvariant();
        }

        private static string RemoveDiacritics(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            text = text.Replace('đ', 'd').Replace('Đ', 'D');
            var normalizedString = text.Normalize(System.Text.NormalizationForm.FormD);
            var stringBuilder = new System.Text.StringBuilder();
            foreach (var c in normalizedString)
            {
                var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }
            return stringBuilder.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }

        public async Task<ApiResponse<bool>> DeleteAsync(int id)
        {
            var r = await _roomRepo.GetByIdAsync(id, r => r.RoomType, r => r.RoomType.Department);
            if (r == null) return ApiResponse<bool>.ErrorResponse("Không tìm thấy phòng");

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                if (r.RoomType?.DepartmentId != _currentUser.DepartmentId.Value)
                {
                    return ApiResponse<bool>.ErrorResponse("Bạn không có quyền xóa phòng của đơn vị khác.");
                }
            }

            _roomRepo.Remove(r);
            await _unitOfWork.SaveChangesAsync();
            
            return ApiResponse<bool>.SuccessResponse(true, "Xóa phòng thành công");
        }

        public async Task<ApiResponse<IEnumerable<RoomDto>>> SearchAsync(
            string? keyword,
            int? roomTypeId,
            string? building,
            string? floor,
            string? status,
            int? minCapacity)
        {
            var rooms = await _roomRepo.GetAllAsync(r => r.RoomType, r => r.RoomType.Department);

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                rooms = rooms.Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value).ToList();
            }

            if (StudentBookingPolicy.IsStudent(_currentUser.Role))
            {
                rooms = rooms.Where(r => StudentBookingPolicy.IsBookableRoomType(r.RoomType?.Name)).ToList();
            }

            var query = rooms.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim().ToLower();
                query = query.Where(r =>
                    r.Name.ToLower().Contains(term) ||
                    r.RoomCode.ToLower().Contains(term) ||
                    (r.Building != null && r.Building.ToLower().Contains(term)) ||
                    (r.Floor != null && r.Floor.ToLower().Contains(term)) ||
                    (r.RoomType != null && r.RoomType.Name.ToLower().Contains(term))
                );
            }

            if (roomTypeId.HasValue && roomTypeId.Value > 0)
                query = query.Where(r => r.RoomTypeId == roomTypeId.Value);

            if (!string.IsNullOrWhiteSpace(building) && building != "ALL")
                query = query.Where(r => string.Equals(r.Building, building, System.StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(floor) && floor != "ALL")
                query = query.Where(r => string.Equals(r.Floor, floor, System.StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
                query = query.Where(r => string.Equals(r.Status, status, System.StringComparison.OrdinalIgnoreCase));

            if (minCapacity.HasValue && minCapacity.Value > 0)
                query = query.Where(r => r.Capacity >= minCapacity.Value);

            var allRoomEquips = await _unitOfWork.Repository<RoomEquipment>().FindAsync(re => !re.IsDeleted, re => re.Equipment);
            var equipByRoom = allRoomEquips.GroupBy(re => re.RoomId).ToDictionary(g => g.Key, g => g.ToList());

            var dtos = query.Select(r =>
            {
                var equips = equipByRoom.TryGetValue(r.Id, out var eqList) ? eqList : new List<RoomEquipment>();
                var maintEquips = equips.Where(re =>
                    RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                    (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status))
                ).ToList();
                var hasMaint = maintEquips.Any();
                var maintNames = maintEquips.Select(re => re.Equipment?.Name ?? "Thiết bị").Distinct().ToList();

                return new RoomDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    RoomCode = r.RoomCode,
                    Building = r.Building,
                    Floor = r.Floor,
                    RoomNumber = r.RoomNumber,
                    Capacity = r.Capacity,
                    Status = hasMaint ? RoomStatuses.Maintenance : ResolveRoomStatus(r),
                    Description = r.Description,
                    RoomTypeId = r.RoomTypeId,
                    RoomTypeName = r.RoomType?.Name,
                    IsBookingByPeriod = r.RoomType?.IsBookingByPeriod ?? false,
                    DepartmentId = r.RoomType?.DepartmentId,
                    DepartmentName = r.RoomType?.Department?.Name,
                    HasMaintenanceEquipment = hasMaint,
                    MaintenanceEquipments = maintNames,
                };
            }).ToList();

            return ApiResponse<IEnumerable<RoomDto>>.SuccessResponse(dtos);
        }

        /// <summary>
        /// Danh mục phòng có phân trang, lọc theo từ khóa/loại/tòa/tầng/sức chứa
        /// và trạng thái vận hành. Trạng thái free/in-use được xác định theo
        /// lịch đặt của ngày được truyền vào (giờ Việt Nam).
        /// </summary>
        public async Task<ApiResponse<PagedRoomResultDto>> GetPagedAsync(PagedRoomQueryDto query)
        {
            var page = query.Page < 1 ? 1 : query.Page;
            var pageSize = query.PageSize <= 0 ? 10 : System.Math.Min(query.PageSize, 100);

            var rooms = await _roomRepo.GetAllAsync(r => r.RoomType, r => r.RoomType.Department);
            var roomList = rooms.ToList();

            if ((_currentUser.Role == "Employee" || _currentUser.Role == "Manager") && _currentUser.DepartmentId.HasValue)
            {
                roomList = roomList
                    .Where(r => r.RoomType?.DepartmentId == _currentUser.DepartmentId.Value)
                    .ToList();
            }

            if (StudentBookingPolicy.IsStudent(_currentUser.Role))
            {
                roomList = roomList
                    .Where(r => StudentBookingPolicy.IsBookableRoomType(r.RoomType?.Name))
                    .ToList();
            }

            var filtered = roomList.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(query.Keyword))
            {
                var term = query.Keyword.Trim().ToLowerInvariant();
                filtered = filtered.Where(r =>
                    r.Name.ToLower().Contains(term) ||
                    r.RoomCode.ToLower().Contains(term) ||
                    (r.Building != null && r.Building.ToLower().Contains(term)) ||
                    (r.Floor != null && r.Floor.ToLower().Contains(term)) ||
                    (r.RoomType?.Name != null && r.RoomType.Name.ToLower().Contains(term)));
            }

            if (!string.IsNullOrWhiteSpace(query.RoomType) && query.RoomType != "all")
            {
                filtered = filtered.Where(r =>
                    string.Equals(r.RoomType?.Name, query.RoomType, System.StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(query.Building) && query.Building != "all")
            {
                filtered = filtered.Where(r =>
                    string.Equals(r.Building, query.Building, System.StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(query.Floor) && query.Floor != "all")
            {
                filtered = filtered.Where(r =>
                    string.Equals(r.Floor, query.Floor, System.StringComparison.OrdinalIgnoreCase));
            }

            if (query.MinCapacity.HasValue && query.MinCapacity.Value > 0)
            {
                filtered = filtered.Where(r => r.Capacity >= query.MinCapacity.Value);
            }

            var statusFilter = (query.Status ?? "all").Trim().ToLowerInvariant();
            if (statusFilter == "free" || statusFilter == "in-use" || statusFilter == "maintenance")
            {
                var localDate = (query.Date ?? System.DateTime.Today).Date;
                var windowStart = System.DateTime.SpecifyKind(
                    localDate.AddHours(-7), System.DateTimeKind.Utc);
                var windowEnd = System.DateTime.SpecifyKind(
                    localDate.AddDays(1).AddHours(-7), System.DateTimeKind.Utc);
                var nowUtc = System.DateTime.UtcNow;

                var details = await _bookingDetailRepo.FindAsync(
                    bd => bd.Status != "Từ chối"
                       && bd.Status != "Đã hủy"
                       && bd.StartAt < windowEnd
                       && bd.EndAt > windowStart);
                var detailsByRoom = details
                    .GroupBy(bd => bd.RoomId)
                    .ToDictionary(group => group.Key, group => group.ToList());

                filtered = filtered.Where(room =>
                {
                    detailsByRoom.TryGetValue(room.Id, out var roomDetails);
                    var state = GetLiveRoomState(room, roomDetails, nowUtc);
                    return state == statusFilter;
                });
            }

            var ordered = filtered
                .OrderBy(r => int.TryParse(r.Floor, out var floorNumber) ? floorNumber : int.MaxValue)
                .ThenBy(r => r.RoomCode, System.StringComparer.OrdinalIgnoreCase)
                .ToList();

            var totalItems = ordered.Count;
            var totalPages = totalItems == 0
                ? 0
                : (int)System.Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var allRoomEquipsPaged = await _unitOfWork.Repository<RoomEquipment>().FindAsync(re => !re.IsDeleted, re => re.Equipment);
            var equipByRoomPaged = allRoomEquipsPaged.GroupBy(re => re.RoomId).ToDictionary(g => g.Key, g => g.ToList());

            var items = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r =>
                {
                    var equips = equipByRoomPaged.TryGetValue(r.Id, out var eqList) ? eqList : new List<RoomEquipment>();
                    var maintEquips = equips.Where(re =>
                        RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                        (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status))
                    ).ToList();
                    var hasMaint = maintEquips.Any();
                    var maintNames = maintEquips.Select(re => re.Equipment?.Name ?? "Thiết bị").Distinct().ToList();

                    return new RoomDto
                    {
                        Id = r.Id,
                        Name = r.Name,
                        RoomCode = r.RoomCode,
                        Building = r.Building,
                        Floor = r.Floor,
                        RoomNumber = r.RoomNumber,
                        Capacity = r.Capacity,
                        Status = hasMaint ? RoomStatuses.Maintenance : ResolveRoomStatus(r),
                        Description = r.Description,
                        RoomTypeId = r.RoomTypeId,
                        RoomTypeName = r.RoomType?.Name,
                        IsBookingByPeriod = r.RoomType?.IsBookingByPeriod ?? false,
                        DepartmentId = r.RoomType?.DepartmentId,
                        DepartmentName = r.RoomType?.Department?.Name,
                        HasMaintenanceEquipment = hasMaint,
                        MaintenanceEquipments = maintNames,
                    };
                })
                .ToList();

            return ApiResponse<PagedRoomResultDto>.SuccessResponse(new PagedRoomResultDto
            {
                Items = items,
                Page = totalPages == 0 ? 1 : page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            });
        }

        private static string GetLiveRoomState(
            Domain.Entities.Room room,
            IReadOnlyCollection<BookingDetail>? details,
            System.DateTime nowUtc)
        {
            var status = NormalizeRoomStatus(room.Status);
            if (status == "maintenance") return "maintenance";
            if (room.RoomEquipments != null && room.RoomEquipments.Any(re =>
                !re.IsDeleted && (EquipmentService.IsUnderMaintenance(re.Status) ||
                                 (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status)))))
            {
                return "maintenance";
            }
            if (status == "in-use") return "in-use";
            if (details == null || details.Count == 0) return "free";

            var inUse = details.Any(detail =>
                detail.Status == "Đang sử dụng"
                || (nowUtc >= detail.StartAt && nowUtc < detail.EndAt));
            return inUse ? "in-use" : "booked";
        }

        public static string ResolveRoomStatus(Domain.Entities.Room room)
        {
            var raw = (room.Status ?? string.Empty).Trim();
            if (raw.Equals("Maintenance", System.StringComparison.OrdinalIgnoreCase) ||
                raw.Equals("Bảo trì", System.StringComparison.OrdinalIgnoreCase))
            {
                return RoomStatuses.Maintenance;
            }

            if (room.RoomEquipments != null && room.RoomEquipments.Any(re =>
                !re.IsDeleted && (RoomEquipmentService.IsEquipmentUnderMaintenance(re.Status) ||
                                 (re.Equipment != null && EquipmentService.IsUnderMaintenance(re.Equipment.Status)))))
            {
                return RoomStatuses.Maintenance;
            }

            if (raw.Equals("InUse", System.StringComparison.OrdinalIgnoreCase) ||
                raw.Equals("Đang sử dụng", System.StringComparison.OrdinalIgnoreCase))
            {
                return RoomStatuses.InUse;
            }

            return RoomStatuses.Available;
        }

        private static string NormalizeRoomStatus(string? status)
        {
            var value = (status ?? string.Empty).Trim().ToLowerInvariant();
            if (value == "bảo trì" || value == "bao tri" || value == "maintenance")
                return "maintenance";
            if (value == "đang sử dụng" || value == "dang su dung"
                || value == "inuse" || value == "in use")
                return "in-use";
            return "free";
        }
    }
}
