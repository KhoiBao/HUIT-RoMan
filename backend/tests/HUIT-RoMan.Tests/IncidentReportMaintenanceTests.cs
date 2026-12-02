using System.Threading.Tasks;
using HUIT_RoMan.Application.Modules.Incidents.DTOs;
using HUIT_RoMan.Application.Modules.Incidents.Services;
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
    }
}
