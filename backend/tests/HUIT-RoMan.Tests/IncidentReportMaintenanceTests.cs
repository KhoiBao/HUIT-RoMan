using System;
using System.Linq;
using System.Threading.Tasks;
using HUIT_RoMan.Application.Modules.Booking.DTOs;
using HUIT_RoMan.Application.Modules.Incidents.DTOs;
using HUIT_RoMan.Application.Modules.Incidents.Services;
using HUIT_RoMan.Application.Modules.Usage.DTOs;
using HUIT_RoMan.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Moq;
using Xunit;

namespace HUIT_RoMan.Tests
{
    public class IncidentReportMaintenanceTests
    {
        private static IncidentReportService CreateIncidentService(BookingHarness harness)
        {
            var userStoreMock = new Mock<IUserStore<User>>();
            var userManager = new UserManager<User>(
                userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);
            var notificationService = harness.CreateNotificationService();

            return new IncidentReportService(
                harness.UoW,
                harness.CurrentUser,
                userManager,
                notificationService);
        }

        [Fact]
        public async Task UpdateAsync_WithSetRoomMaintenance_MovesRoomToMaintenanceAndReturnsRoomStatus()
        {
            using var h = new BookingHarness();
            var service = CreateIncidentService(h);

            // Sinh viên báo sự cố khi phòng đang sử dụng
            h.CurrentUser.UserId = BookingTestSeed.StudentAId;
            h.CurrentUser.Role = "student";
            var room = await h.Db.Rooms.FindAsync(BookingTestSeed.RoomId);
            Assert.NotNull(room);
            room!.Status = "Đang sử dụng";
            await h.Db.SaveChangesAsync();

            var createdRes = await service.CreateAsync(new CreateIncidentReportDto
            {
                TargetType = "Phòng",
                RoomId = BookingTestSeed.RoomId,
                RoomCode = "TV01",
                Category = "Thiết bị hư hỏng",
                Severity = "Khẩn cấp",
                Description = "Máy chiếu / màn hình không hoạt động"
            });

            Assert.True(createdRes.Success);
            Assert.NotNull(createdRes.Data);
            Assert.Equal(IncidentReportStatuses.Pending, createdRes.Data!.Status);
            Assert.Equal("Đang sử dụng", createdRes.Data.RoomStatus);

            // Nhân viên tiếp nhận sự cố và bật chuyển phòng sang Bảo trì
            h.CurrentUser.UserId = BookingTestSeed.AdminId;
            h.CurrentUser.Role = "Employee";

            var updatedRes = await service.UpdateAsync(createdRes.Data.Id, new UpdateIncidentReportDto
            {
                Status = IncidentReportStatuses.InMaintenance,
                AssignedTechnician = "Nguyễn Văn A",
                SetRoomMaintenance = true
            });

            Assert.True(updatedRes.Success);
            Assert.NotNull(updatedRes.Data);
            Assert.Equal(IncidentReportStatuses.InMaintenance, updatedRes.Data!.Status);
            Assert.Equal("Bảo trì", updatedRes.Data.RoomStatus);

            await h.Db.Entry(room).ReloadAsync();
            Assert.Equal("Bảo trì", room.Status);
        }

        [Fact]
        public async Task UpdateAsync_WhenResolvedWithRestoreRoom_RestoresRoomToAvailable()
        {
            using var h = new BookingHarness();
            var service = CreateIncidentService(h);

            h.CurrentUser.UserId = BookingTestSeed.AdminId;
            h.CurrentUser.Role = "Admin";
            h.CurrentUser.IsAdmin = true;

            var createdRes = await service.CreateAsync(new CreateIncidentReportDto
            {
                TargetType = "Phòng",
                RoomId = BookingTestSeed.RoomId,
                RoomCode = "TV01",
                Category = "Thiết bị hư hỏng",
                Severity = "Trung bình",
                Description = "Hỏng dây HDMI",
                Status = IncidentReportStatuses.InMaintenance,
                SetRoomMaintenance = true
            });

            Assert.True(createdRes.Success);
            Assert.NotNull(createdRes.Data);
            Assert.Equal("Bảo trì", createdRes.Data!.RoomStatus);

            var resolvedRes = await service.UpdateAsync(createdRes.Data.Id, new UpdateIncidentReportDto
            {
                Status = IncidentReportStatuses.Resolved,
                TechnicianNote = "Đã thay dây HDMI mới.",
                SetRoomMaintenance = true,
                RestoreRoomToAvailable = true
            });

            Assert.True(resolvedRes.Success);
            Assert.NotNull(resolvedRes.Data);
            Assert.Equal(IncidentReportStatuses.Resolved, resolvedRes.Data!.Status);
            Assert.Equal("Trống", resolvedRes.Data.RoomStatus);

            var room = await h.Db.Rooms.FindAsync(BookingTestSeed.RoomId);
            Assert.Equal("Trống", room!.Status);
        }

        [Fact]
        public async Task CheckOutAsync_WhenRoomAlreadyUnderMaintenance_PreservesMaintenanceStatus()
        {
            using var h = new BookingHarness();
            var startUtc = DateTime.UtcNow.AddMinutes(-30);
            var booking = BookingTestSeed.MakeBooking(h.Db, startUtc, status: "Đang sử dụng");
            var detail = h.Db.BookingDetails.First(d => d.BookingId == booking.Id);
            var session = new UsageSession
            {
                BookingDetailId = detail.Id,
                UserId = BookingTestSeed.StudentAId,
                ActualCheckIn = startUtc,
                Status = "Đang sử dụng",
                ConfirmationCode = "HUIT-TEST1"
            };
            h.Db.UsageSessions.Add(session);

            var room = await h.Db.Rooms.FindAsync(BookingTestSeed.RoomId);
            Assert.NotNull(room);
            room!.Status = "Bảo trì";
            await h.Db.SaveChangesAsync();

            h.CurrentUser.UserId = BookingTestSeed.StudentAId;
            h.CurrentUser.Role = "student";

            var res = await h.UsageService.CheckOutAsync(new CheckOutRequestDto
            {
                UsageSessionId = session.Id,
                DevicesOk = true,
                Cleaned = true,
                LightsOff = true
            });

            Assert.True(res.Success);
            await h.Db.Entry(room).ReloadAsync();
            Assert.Equal("Bảo trì", room.Status);
        }

        [Fact]
        public async Task CheckOutAsync_WhenOpenMaintenanceIncidentExists_MovesRoomToMaintenance()
        {
            using var h = new BookingHarness();
            var incidentService = CreateIncidentService(h);
            var startUtc = DateTime.UtcNow.AddMinutes(-30);
            var booking = BookingTestSeed.MakeBooking(h.Db, startUtc, status: "Đang sử dụng");
            var detail = h.Db.BookingDetails.First(d => d.BookingId == booking.Id);
            var session = new UsageSession
            {
                BookingDetailId = detail.Id,
                UserId = BookingTestSeed.StudentAId,
                ActualCheckIn = startUtc,
                Status = "Đang sử dụng",
                ConfirmationCode = "HUIT-TEST2"
            };
            h.Db.UsageSessions.Add(session);

            var room = await h.Db.Rooms.FindAsync(BookingTestSeed.RoomId);
            Assert.NotNull(room);
            room!.Status = "Đang sử dụng";
            await h.Db.SaveChangesAsync();

            // Nhân viên tiếp nhận sự cố sang "Đang bảo trì" nhưng chờ hết ca mới khóa phòng
            h.CurrentUser.UserId = BookingTestSeed.AdminId;
            h.CurrentUser.Role = "Employee";
            await incidentService.CreateAsync(new CreateIncidentReportDto
            {
                TargetType = "Phòng",
                RoomId = BookingTestSeed.RoomId,
                RoomCode = "TV01",
                Category = "Thiết bị hư hỏng",
                Severity = "Trung bình",
                Description = "Hư 1 ổ cắm trên bàn, nhóm vẫn dùng tiếp hết ca",
                Status = IncidentReportStatuses.InMaintenance,
                SetRoomMaintenance = false
            });

            // Sinh viên kết thúc ca và bấm trả phòng bình thường -> phòng tự chuyển sang Bảo trì
            h.CurrentUser.UserId = BookingTestSeed.StudentAId;
            h.CurrentUser.Role = "student";
            var res = await h.UsageService.CheckOutAsync(new CheckOutRequestDto
            {
                UsageSessionId = session.Id,
                DevicesOk = true,
                Cleaned = true,
                LightsOff = true
            });

            Assert.True(res.Success);
            await h.Db.Entry(room).ReloadAsync();
            Assert.Equal("Bảo trì", room.Status);
        }

        [Fact]
        public async Task UpdateAsync_WhenResolvedWhileSessionIsInUse_RestoresRoomToInUse()
        {
            using var h = new BookingHarness();
            var incidentService = CreateIncidentService(h);
            var startUtc = DateTime.UtcNow.AddMinutes(-20);
            var booking = BookingTestSeed.MakeBooking(h.Db, startUtc, status: "Đang sử dụng");
            var detail = h.Db.BookingDetails.First(d => d.BookingId == booking.Id);
            h.Db.UsageSessions.Add(new UsageSession
            {
                BookingDetailId = detail.Id,
                UserId = BookingTestSeed.StudentAId,
                ActualCheckIn = startUtc,
                Status = "Đang sử dụng",
                ConfirmationCode = "HUIT-TEST3"
            });

            var room = await h.Db.Rooms.FindAsync(BookingTestSeed.RoomId);
            Assert.NotNull(room);
            room!.Status = "Đang sử dụng";
            await h.Db.SaveChangesAsync();

            h.CurrentUser.UserId = BookingTestSeed.AdminId;
            h.CurrentUser.Role = "Admin";
            h.CurrentUser.IsAdmin = true;

            var createdRes = await incidentService.CreateAsync(new CreateIncidentReportDto
            {
                TargetType = "Phòng",
                RoomId = BookingTestSeed.RoomId,
                RoomCode = "TV01",
                Category = "Thiết bị hư hỏng",
                Severity = "Trung bình",
                Description = "Lỗi điều khiển máy chiếu",
                Status = IncidentReportStatuses.InMaintenance,
                SetRoomMaintenance = true
            });

            Assert.True(createdRes.Success);
            Assert.Equal("Bảo trì", createdRes.Data!.RoomStatus);

            // Kỹ thuật sửa xong ngay trong lúc sinh viên vẫn đang sử dụng phòng -> phải trả về "Đang sử dụng", không phải "Trống"
            var resolvedRes = await incidentService.UpdateAsync(createdRes.Data.Id, new UpdateIncidentReportDto
            {
                Status = IncidentReportStatuses.Resolved,
                TechnicianNote = "Đã thay pin điều khiển.",
                RestoreRoomToAvailable = true
            });

            Assert.True(resolvedRes.Success);
            Assert.Equal("Đang sử dụng", resolvedRes.Data!.RoomStatus);

            await h.Db.Entry(room).ReloadAsync();
            Assert.Equal("Đang sử dụng", room.Status);

            // Nếu gọi thêm UpdateRoomStatusAsync("Trống") khi vẫn còn phiên đang dùng -> giữ "Đang sử dụng"
            var statusRes = await h.BookingService.UpdateRoomStatusAsync(BookingTestSeed.RoomId, new UpdateRoomStatusDto
            {
                Status = "Trống"
            });
            Assert.True(statusRes.Success);
            await h.Db.Entry(room).ReloadAsync();
            Assert.Equal("Đang sử dụng", room.Status);
        }
    }
}
