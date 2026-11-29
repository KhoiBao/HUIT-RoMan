using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HUIT_RoMan.Domain;
using HUIT_RoMan.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HUIT_RoMan.Infrastructure.Persistence
{
    public static class ApplicationDbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var userManager = serviceProvider.GetRequiredService<UserManager<User>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
            var dbContext = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Khởi tạo các Roles cơ bản
            string[] roles = { "Admin", "Manager", "Employee", "Student", "Lecturer" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole<int>(role));
                }
            }

            // 2. Khởi tạo Departments & các Khoa đào tạo HUIT
            var deptAdmin = await EnsureDepartmentAsync(dbContext, "Trường ĐH Công Thương TPHCM", "Management");
            var deptDaoTao = await EnsureDepartmentAsync(dbContext, "Phòng Đào tạo", "Office");
            var deptThuVien = await EnsureDepartmentAsync(dbContext, "Thư viện", "Library");
            await EnsureLibraryWorkingHoursAsync(dbContext, deptThuVien.Id);

            var deptCNTT = await EnsureDepartmentAsync(dbContext, "Khoa CNTT", "Faculty");
            var deptTP = await EnsureDepartmentAsync(dbContext, "Khoa Công nghệ Thực phẩm", "Faculty");
            var deptQTKD = await EnsureDepartmentAsync(dbContext, "Khoa Quản trị Kinh doanh", "Faculty");
            var deptTCNH = await EnsureDepartmentAsync(dbContext, "Khoa Tài chính - Ngân hàng", "Faculty");
            var deptNN = await EnsureDepartmentAsync(dbContext, "Khoa Ngoại ngữ", "Faculty");
            var deptHH = await EnsureDepartmentAsync(dbContext, "Khoa Công nghệ Hóa học", "Faculty");
            var deptDDT = await EnsureDepartmentAsync(dbContext, "Khoa Điện - Điện tử", "Faculty");
            var deptLuat = await EnsureDepartmentAsync(dbContext, "Khoa Luật", "Faculty");

            // 3. Khởi tạo tài khoản Admin mặc định
            var adminUser = await userManager.FindByNameAsync("admin");
            if (adminUser == null)
            {
                adminUser = new User
                {
                    UserName = "admin",
                    CardCode = "admin",
                    FullName = "System Administrator",
                    Email = "admin@huit.edu.vn",
                    Status = "Hoạt động",
                    DepartmentId = deptAdmin.Id
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }
            else if (adminUser.DepartmentId != deptAdmin.Id)
            {
                adminUser.DepartmentId = deptAdmin.Id;
                await userManager.UpdateAsync(adminUser);
            }

            // 4. Khởi tạo 2 Nhân viên
            await EnsureEmployeeAsync(userManager, dbContext, "200123001", "Nhân Viên Đào Tạo", deptDaoTao.Id, "Chuyên viên");
            await EnsureEmployeeAsync(userManager, dbContext, "200123002", "Nhân Viên Thư Viện", deptThuVien.Id, "Thủ thư");

            // 4b. Tài khoản hệ thống cho chế độ tự động duyệt + cấu hình mặc định
            await EnsureAutoApproveSystemAccountAsync(userManager, dbContext, deptAdmin.Id);

            // 5. Khởi tạo Sinh viên & Giảng viên thuộc Khoa CNTT
            await EnsureUserAsync(userManager, "300123001", "Sinh Viên CNTT 01", "Student", deptCNTT.Id);
            await EnsureUserAsync(userManager, "300123002", "Giảng Viên CNTT 01", "Lecturer", deptCNTT.Id);

            // 5b. Tài khoản demo cho đồ án nội bộ (login bằng email @huit.edu.vn, pass Huit@123).
            // Nhóm người dùng: 5 SV + 3 GV; nhóm nhân sự: 3 thủ thư + 3 quản lý phòng; nhóm quản trị: +2 admin.
            const string demoPassword = "Huit@123";
            var students = new[]
            {
                ("2001230399", "NLDK", deptCNTT.Id),
                ("200123458", "Lê Văn Cường", deptTP.Id),
                ("200123459", "Phạm Thị Dung", deptQTKD.Id),
                ("200123460", "Hoàng Văn Em", deptTCNH.Id),
                ("2001230004", "Nguyễn Văn B", deptCNTT.Id),
            };
            foreach (var (code, name, dId) in students)
                await EnsureDemoAccountAsync(userManager, dbContext, code, $"{code}@huit.edu.vn", name, "Student", dId, demoPassword, null);

            var lecturers = new[]
            {
                ("10010001", "Nguyễn Văn Giảng 01", deptCNTT.Id),
                ("10010002", "Trần Thị Giảng 02", deptTP.Id),
                ("10010003", "Lê Văn Giảng 03", deptQTKD.Id),
            };
            foreach (var (code, name, dId) in lecturers)
                await EnsureDemoAccountAsync(userManager, dbContext, code, $"{code}@huit.edu.vn", name, "Lecturer", dId, demoPassword, null);

            // 5c. Chuẩn hóa: Đảm bảo TẤT CẢ tài khoản Sinh viên & Giảng viên hiện có trong CSDL đều được phân Khoa đào tạo
            var studentsWithoutDept = await dbContext.Users
                .Where(u => u.DepartmentId == null)
                .ToListAsync();
            foreach (var u in studentsWithoutDept)
            {
                var rList = await userManager.GetRolesAsync(u);
                if (rList.Contains("Student") || rList.Contains("Lecturer"))
                {
                    u.DepartmentId = deptCNTT.Id;
                    await userManager.UpdateAsync(u);
                }
            }

            var librarians = new[]
            {
                ("400123001", "Trưởng Đơn vị Thư viện", "Manager", "Quản lý Thư viện"),
                ("400123002", "Thủ thư 02", "Employee", "Thủ thư"),
                ("400123003", "Thủ thư 03", "Employee", "Thủ thư"),
            };
            foreach (var (code, name, role, pos) in librarians)
                await EnsureDemoAccountAsync(userManager, dbContext, code, $"{code.ToLower()}@huit.edu.vn", name, role, deptThuVien.Id, demoPassword, pos);

            var managers = new[]
            {
                ("500123001", "Trưởng Phòng Đào tạo", "Manager", "Quản lý Phòng Đào tạo"),
                ("500123002", "Quản lý phòng 02", "Employee", "Nhân viên phòng đào tạo"),
                ("500123003", "Quản lý phòng 03", "Employee", "Nhân viên phòng đào tạo"),
            };
            foreach (var (code, name, role, pos) in managers)
                await EnsureDemoAccountAsync(userManager, dbContext, code, $"{code.ToLower()}@huit.edu.vn", name, role, deptDaoTao.Id, demoPassword, pos);

            // 6. Apply Stored Procedures / Functions PostgreSQL
            await SeedStoredProceduresAsync(dbContext);

            // 6b. Dọn phiên nhận phòng mồ côi của các chi tiết đã hủy/từ chối
            await EnsureUsageSessionConsistencyAsync(dbContext);

            // 7. Khởi tạo danh mục Tiết học cho phòng lý thuyết và phòng thực hành
            await EnsurePeriodsAsync(dbContext, deptDaoTao.Id);

            // 8. Khởi tạo các phòng dùng chung của Thư viện và phòng học theo tiết
            await EnsureDemoRoomsAsync(dbContext, deptThuVien.Id, deptDaoTao.Id);

            // 9. Khởi tạo danh mục Loại vi phạm (ViolationTypes)
            await EnsureViolationTypesAsync(dbContext);

            // 10. Khởi tạo dữ liệu mẫu Báo cáo sự cố & Lịch sử bảo trì (IncidentReports)
            await EnsureIncidentReportsAsync(dbContext);

            // 11. Chuẩn hóa thời hạn các lệnh cấm mượn phòng (nếu biên bản ghi 30 ngày nhưng bị lệch 14 ngày)
            await EnsureUserRestrictionConsistencyAsync(dbContext);
        }

        /// <summary>
        /// Đồng bộ trạng thái phiên nhận phòng với chi tiết đơn: các phiên còn
        /// "Chờ nhận phòng" nhưng chi tiết đã hủy/từ chối là dữ liệu cũ do luồng
        /// hủy đơn trước đây không cập nhật phiên. Idempotent, chạy mỗi lần khởi động.
        /// </summary>
        private static async Task EnsureUsageSessionConsistencyAsync(ApplicationDbContext dbContext)
        {
            var sql = """
                UPDATE "UsageSessions" us
                SET "Status" = 'Đã hủy', "UpdatedAt" = NOW()
                FROM "BookingDetails" bd
                WHERE bd."Id" = us."BookingDetailId"
                  AND us."IsDeleted" = FALSE
                  AND us."Status" = 'Chờ nhận phòng'
                  AND bd."IsDeleted" = FALSE
                  AND bd."Status" IN ('Đã hủy', 'Từ chối');
                """;
            await dbContext.Database.ExecuteSqlRawAsync(sql);

            // Đồng bộ tin nhắn của các phiên chat đã kết thúc: tự động coi là đã đọc
            var chatSql = """
                UPDATE "ChatMessages" cm
                SET "IsRead" = TRUE
                FROM "ChatConversations" cc
                WHERE cc."Id" = cm."ChatConversationId"
                  AND cc."Status" IN ('Closed', 'Ended', 'Đã đóng')
                  AND cm."IsRead" = FALSE;
                """;
            try
            {
                await dbContext.Database.ExecuteSqlRawAsync(chatSql);
            }
            catch { }

            // Đảm bảo cột AssignedStaffUserId tồn tại trong ChatConversations phục vụ phân công độc quyền cán bộ trực
            var ensureAssignedStaffColumnSql = """
                ALTER TABLE "ChatConversations" 
                ADD COLUMN IF NOT EXISTS "AssignedStaffUserId" integer NULL;

                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM pg_constraint WHERE conname = 'FK_ChatConversations_AspNetUsers_AssignedStaffUserId'
                    ) THEN
                        ALTER TABLE "ChatConversations"
                        ADD CONSTRAINT "FK_ChatConversations_AspNetUsers_AssignedStaffUserId"
                        FOREIGN KEY ("AssignedStaffUserId") REFERENCES "AspNetUsers" ("Id") ON DELETE SET NULL;
                    END IF;
                END $$;

                CREATE INDEX IF NOT EXISTS "IX_ChatConversations_AssignedStaffUserId" 
                ON "ChatConversations" ("AssignedStaffUserId");
                """;
            try
            {
                await dbContext.Database.ExecuteSqlRawAsync(ensureAssignedStaffColumnSql);
            }
            catch { }
        }

        /// <summary>
        /// Đọc file SQL và apply tất cả stored procedures/functions vào PostgreSQL.
        /// Dùng CREATE OR REPLACE nên hoàn toàn idempotent (an toàn khi chạy lại).
        /// </summary>
        private static async Task SeedStoredProceduresAsync(ApplicationDbContext dbContext)
        {
            try
            {
                // Tìm file SQL tương đối với assembly location
                var assemblyDir = System.IO.Path.GetDirectoryName(
                    System.Reflection.Assembly.GetExecutingAssembly().Location);

                // Thử nhiều đường dẫn (local dev vs publish)
                var candidates = new[]
                {
                    System.IO.Path.Combine(assemblyDir!, "SQL", "StoredProcedures.sql"),
                    System.IO.Path.Combine(assemblyDir!, "..", "SQL", "StoredProcedures.sql"),
                };

                string? sqlPath = null;
                foreach (var candidate in candidates)
                {
                    if (System.IO.File.Exists(candidate))
                    {
                        sqlPath = candidate;
                        break;
                    }
                }

                if (sqlPath == null)
                {
                    Console.WriteLine("[Seeder] Không tìm thấy SQL/StoredProcedures.sql – bỏ qua.");
                    return;
                }

                var sql = await System.IO.File.ReadAllTextAsync(sqlPath);
                await dbContext.Database.ExecuteSqlRawAsync(sql);
                Console.WriteLine("[Seeder] Stored procedures / functions đã được apply thành công.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Seeder] Lỗi khi apply stored procedures: {ex.Message}");
            }
        }


        /// <summary>
        /// Bổ sung giờ phục vụ mặc định cho Thư viện nếu chưa có.
        /// Không ghi đè cấu hình do quản trị viên đã thay đổi.
        /// </summary>
        private static async Task EnsureLibraryWorkingHoursAsync(
            ApplicationDbContext dbContext, int departmentId)
        {
            var existingDays = await dbContext.WorkingHours
                .IgnoreQueryFilters()
                .Where(w => w.DepartmentId == departmentId)
                .Select(w => w.DayOfWeek)
                .ToListAsync();

            for (var day = 0; day <= 6; day++)
            {
                if (existingDays.Contains(day)) continue;

                dbContext.WorkingHours.Add(new WorkingHour
                {
                    DepartmentId = departmentId,
                    DayOfWeek = day,
                    OpenTime = new TimeSpan(7, 0, 0),
                    CloseTime = new TimeSpan(20, 0, 0),
                    IsClosed = day == (int)DayOfWeek.Sunday,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await dbContext.SaveChangesAsync();
        }

        private static async Task<Department> EnsureDepartmentAsync(
            ApplicationDbContext dbContext, string name, string type)
        {
            var dept = await dbContext.Departments.FirstOrDefaultAsync(d => d.Name == name);
            if (dept == null)
            {
                dept = new Department { Name = name, Type = type, Status = "Hoạt động" };
                dbContext.Departments.Add(dept);
                await dbContext.SaveChangesAsync();
            }
            return dept;
        }

        /// <summary>
        /// Tạo tài khoản "hệ thống tự động duyệt" một lần duy nhất: không mật khẩu,
        /// không role, email không tồn tại nên không thể đăng nhập hay đặt lại mật khẩu.
        /// Tài khoản chỉ tồn tại để làm chủ thể FK cho các bản ghi duyệt tự động.
        /// </summary>
        private static async Task EnsureAutoApproveSystemAccountAsync(
            UserManager<User> userManager, ApplicationDbContext dbContext, int departmentId)
        {
            var user = await userManager.FindByNameAsync(SystemAccounts.AutoApproveUserName)
                ?? await dbContext.Users.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(u => u.CardCode == SystemAccounts.AutoApproveEmployeeCode);

            if (user == null)
            {
                user = new User
                {
                    UserName = SystemAccounts.AutoApproveUserName,
                    CardCode = SystemAccounts.AutoApproveEmployeeCode,
                    FullName = SystemAccounts.AutoApproveDisplayName,
                    Email = "system.auto-approve@huit.invalid",
                    Status = "Hoạt động",
                    DepartmentId = departmentId
                };

                // CreateAsync không kèm mật khẩu => PasswordHash = NULL => không thể đăng nhập.
                var created = await userManager.CreateAsync(user);
                if (!created.Succeeded) return;
            }

            if (user.PasswordHash != null)
            {
                user.PasswordHash = null;
                await userManager.UpdateAsync(user);
            }

            var roles = await userManager.GetRolesAsync(user);
            if (roles.Count > 0)
                await userManager.RemoveFromRolesAsync(user, roles);

            if (!await dbContext.Employees.IgnoreQueryFilters().AnyAsync(e => e.UserId == user.Id))
            {
                dbContext.Employees.Add(new Employee
                {
                    Code = SystemAccounts.AutoApproveEmployeeCode,
                    Position = "Tự động duyệt",
                    Status = "Hoạt động",
                    UserId = user.Id
                });
                await dbContext.SaveChangesAsync();
            }

            if (!await dbContext.SystemSettings.AnyAsync(s => s.Key == SystemSettingKeys.BookingAutoApprove))
            {
                dbContext.SystemSettings.Add(new SystemSetting
                {
                    Key = SystemSettingKeys.BookingAutoApprove,
                    Value = "false",
                    UpdatedAt = DateTime.UtcNow
                });
                await dbContext.SaveChangesAsync();
            }
        }

        private static async Task EnsureUserAsync(UserManager<User> userManager, string code, string fullName, string role, int departmentId)
        {
            var user = await userManager.FindByNameAsync(code);
            if (user == null)
            {
                user = new User
                {
                    UserName = code,
                    CardCode = code,
                    FullName = fullName,
                    Email = $"{code.ToLower()}@{role.ToLower()}.huit.edu.vn",
                    Status = "Hoạt động",
                    DepartmentId = departmentId
                };

                var result = await userManager.CreateAsync(user, $"{role}@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }
            else if (user.DepartmentId != departmentId)
            {
                user.DepartmentId = departmentId;
                await userManager.UpdateAsync(user);
            }
        }

        private static async Task EnsureEmployeeAsync(UserManager<User> userManager, ApplicationDbContext dbContext, string code, string fullName, int departmentId, string position)
        {
            await EnsureUserAsync(userManager, code, fullName, "Employee", departmentId);
            var user = await userManager.FindByNameAsync(code);
            if (user != null)
            {
                var employee = await dbContext.Employees.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.UserId == user.Id);
                if (employee == null)
                {
                    employee = new Employee
                    {
                        Code = user.CardCode,
                        Position = position,
                        Status = "Hoạt động",
                        UserId = user.Id,
                        HireDate = DateTime.UtcNow
                    };
                    dbContext.Employees.Add(employee);
                    await dbContext.SaveChangesAsync();
                }
                else if (employee.IsDeleted)
                {
                    employee.IsDeleted = false;
                    employee.Status = "Hoạt động";
                    employee.Position = position;
                    await dbContext.SaveChangesAsync();
                }
            }
        }

        /// <summary>
        /// Seed tài khoản demo đăng nhập bằng email @huit.edu.vn.
        /// Idempotent: tìm theo UserName (= email) trước, rồi theo CardCode.
        /// </summary>
        private static async Task EnsureDemoAccountAsync(UserManager<User> userManager, ApplicationDbContext dbContext, string cardCode, string email, string fullName, string role, int departmentId, string password, string? position)
        {
            var user = await userManager.FindByNameAsync(email)
                ?? (await userManager.FindByEmailAsync(email))
                ?? dbContext.Users.FirstOrDefault(u => u.CardCode == cardCode);
            if (user == null)
            {
                user = new User
                {
                    UserName = email,
                    Email = email,
                    CardCode = cardCode,
                    FullName = fullName,
                    Status = "Hoạt động",
                    DepartmentId = departmentId
                };
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded) return;
            }
            else if (user.DepartmentId != departmentId)
            {
                user.DepartmentId = departmentId;
                await userManager.UpdateAsync(user);
            }
            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
            if (role == "Employee" || role == "Manager")
            {
                var employee = await dbContext.Employees.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.UserId == user.Id);
                if (employee == null)
                {
                    dbContext.Employees.Add(new Employee
                    {
                        Code = user.CardCode,
                        Position = position ?? "Nhân viên",
                        Status = "Hoạt động",
                        UserId = user.Id,
                        HireDate = DateTime.UtcNow
                    });
                    await dbContext.SaveChangesAsync();
                }
                else if (employee.IsDeleted)
                {
                    employee.IsDeleted = false;
                    employee.Status = "Hoạt động";
                    if (!string.IsNullOrEmpty(position)) employee.Position = position;
                    await dbContext.SaveChangesAsync();
                }
            }
        }

        private static async Task EnsurePeriodsAsync(ApplicationDbContext dbContext, int departmentId)
        {
            var theoryType = await EnsureRoomTypeAsync(
                dbContext,
                RoomCatalogSeed.TheoryRoomTypeName,
                "Phòng lý thuyết, đăng ký theo 16 tiết học cố định.",
                RoomCatalogSeed.TheoryRoomCapacity,
                departmentId,
                isBookingByPeriod: true);

            var practiceType = await EnsureRoomTypeAsync(
                dbContext,
                RoomCatalogSeed.PracticeRoomTypeName,
                "Phòng máy thực hành, đăng ký theo 16 tiết học cố định.",
                RoomCatalogSeed.PracticeRoomCapacity,
                departmentId,
                isBookingByPeriod: true);

            await EnsurePeriodSetAsync(dbContext, theoryType.Id, RoomCatalogSeed.TheoryPeriods, adoptUnassigned: true);
            await EnsurePeriodSetAsync(dbContext, practiceType.Id, RoomCatalogSeed.PracticePeriods, adoptUnassigned: false);

            await dbContext.SaveChangesAsync();
        }

        /// <summary>
        /// Seed một bộ 16 tiết cho một loại phòng.
        /// Bộ tiết cũ chưa gán RoomTypeId được nhận về loại phòng lý thuyết để giữ
        /// nguyên Id đang được BookingDetails tham chiếu.
        /// </summary>
        private static async Task EnsurePeriodSetAsync(
            ApplicationDbContext dbContext,
            int roomTypeId,
            IReadOnlyList<RoomCatalogSeed.PeriodSeed> periods,
            bool adoptUnassigned)
        {
            foreach (var seed in periods)
            {
                var existing = await dbContext.Periods
                    .IgnoreQueryFilters()
                    .Where(p => p.Name == seed.Name
                             && (p.RoomTypeId == roomTypeId
                                 || (adoptUnassigned && p.RoomTypeId == null)))
                    .OrderBy(p => p.Id)
                    .FirstOrDefaultAsync();

                if (existing == null)
                {
                    dbContext.Periods.Add(new Period
                    {
                        Name = seed.Name,
                        StartTime = seed.Start,
                        EndTime = seed.End,
                        RoomTypeId = roomTypeId,
                        CreatedAt = DateTime.UtcNow
                    });
                    continue;
                }

                existing.StartTime = seed.Start;
                existing.EndTime = seed.End;
                existing.RoomTypeId = roomTypeId;
                existing.IsDeleted = false;
                existing.UpdatedAt = DateTime.UtcNow;
            }
        }

        private static async Task EnsureDemoRoomsAsync(ApplicationDbContext dbContext, int departmentId, int academicDepartmentId)
        {
            var rtHocNhom = await EnsureRoomTypeAsync(
                dbContext,
                "Phòng học nhóm",
                "Phòng học nhóm tại Thư viện, sức chứa 5–7 người",
                7,
                departmentId);

            var rtThuyetTrinh = await EnsureRoomTypeAsync(
                dbContext,
                "Phòng thuyết trình",
                "Phòng thuyết trình tại Thư viện, sức chứa 8–20 người",
                20,
                departmentId);

            var rtHoiThao = await EnsureRoomTypeAsync(
                dbContext,
                "Phòng hội thảo",
                "Phòng hội thảo tại Thư viện, sức chứa 50–90 người",
                90,
                departmentId,
                requiresSecondApproval: true);

            var demoRooms = new (string Name, string Code, string Building, string Floor, string RoomNumber, int Capacity, int TypeId, string Description)[]
            {
                // Thư viện - Tầng 3: 4 phòng học nhóm
                ("Phòng học nhóm TV01", "TV01", "Thư viện", "3", "01", 7, rtHocNhom.Id, "Sức chứa 5–7 người • Smart TV • Bảng trắng • WiFi"),
                ("Phòng học nhóm TV02", "TV02", "Thư viện", "3", "02", 7, rtHocNhom.Id, "Sức chứa 5–7 người • Smart TV • Bảng trắng • WiFi"),
                ("Phòng học nhóm TV03", "TV03", "Thư viện", "3", "03", 7, rtHocNhom.Id, "Sức chứa 5–7 người • Smart TV • Bảng kính • WiFi"),
                ("Phòng học nhóm TV04", "TV04", "Thư viện", "3", "04", 7, rtHocNhom.Id, "Sức chứa 5–7 người • Màn hình TV • Bảng trắng • WiFi"),

                // Thư viện - Tầng 3: phòng thuyết trình & hội thảo
                ("Phòng thuyết trình TT01", "TT01", "Thư viện", "3", "05", 20, rtThuyetTrinh.Id, "Sức chứa 8–20 người • Máy chiếu • Âm thanh • Bảng tương tác"),
                ("Phòng hội thảo HT01", "HT01", "Thư viện", "3", "06", 90, rtHoiThao.Id, "Sức chứa 50–90 người • Âm thanh hội nghị • Máy chiếu • Điều hòa"),
            };

            foreach (var r in demoRooms)
            {
                var existing = await dbContext.Rooms
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.RoomCode == r.Code);

                if (existing == null)
                {
                    // Kiểm tra xem có phòng nào cùng Tên hoặc cùng Vị trí mà trước đó bị đổi mã phòng (VD: "Thư Viện302")
                    existing = await dbContext.Rooms
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => !x.IsDeleted && (x.Name == r.Name || (x.Building.ToLower().Contains("thư") && x.Floor == r.Floor && x.RoomNumber == r.RoomNumber)));
                }

                if (existing == null)
                {
                    dbContext.Rooms.Add(new Room
                    {
                        Name = r.Name,
                        RoomCode = r.Code,
                        Building = r.Building,
                        Floor = r.Floor,
                        RoomNumber = r.RoomNumber,
                        Capacity = r.Capacity,
                        RoomTypeId = r.TypeId,
                        Status = RoomStatuses.Available,
                        Description = r.Description,
                        CreatedAt = DateTime.UtcNow
                    });
                    continue;
                }

                existing.Name = r.Name;
                existing.RoomCode = r.Code;
                existing.Building = r.Building;
                existing.Floor = r.Floor;
                existing.RoomNumber = r.RoomNumber;
                existing.Capacity = r.Capacity;
                existing.RoomTypeId = r.TypeId;
                existing.Description = r.Description;
                // Giữ nguyên trạng thái do quản trị viên thiết lập (vd. Bảo trì);
                // chỉ chuẩn hoá lại giá trị cũ không còn hợp lệ.
                if (!RoomStatuses.IsValid(existing.Status))
                    existing.Status = RoomStatuses.Available;
                existing.IsDeleted = false;
                existing.UpdatedAt = DateTime.UtcNow;

                // Xóa mềm các phòng trùng lặp khác (nếu có phòng cũ bị đổi mã trước đây)
                var duplicates = await dbContext.Rooms
                    .IgnoreQueryFilters()
                    .Where(x => !x.IsDeleted && x.Id != existing.Id && (x.Name == r.Name || (x.RoomCode.StartsWith("TV") && x.RoomNumber == r.RoomNumber)))
                    .ToListAsync();
                foreach (var dup in duplicates)
                {
                    dup.IsDeleted = true;
                    dup.UpdatedAt = DateTime.UtcNow;
                }
            }

            // Phải lưu mã phòng mới trước khi dọn các mã demo cũ,
            // nếu không các phòng vừa tái sử dụng sẽ bị đánh dấu xóa nhầm.
            await dbContext.SaveChangesAsync();

            // Chuẩn hóa mã phòng nếu trước đó bị lưu tên tòa nhà đầy đủ (VD: "Thư Viện302" -> "TV302")
            var malformedRooms = await dbContext.Rooms
                .IgnoreQueryFilters()
                .Where(r => !r.IsDeleted && (r.RoomCode.Contains("Thư") || r.RoomCode.Contains(" ") || r.RoomCode.Contains("viện") || r.RoomCode.Contains("Viện")))
                .ToListAsync();
            foreach (var mr in malformedRooms)
            {
                var candidateCode = HUIT_RoMan.Application.Modules.Room.Services.RoomService.GenerateRoomCode(null, mr.Building, mr.Floor, mr.RoomNumber);
                var isConflict = await dbContext.Rooms
                    .IgnoreQueryFilters()
                    .AnyAsync(r => r.RoomCode == candidateCode && r.Id != mr.Id && !r.IsDeleted);
                if (isConflict)
                {
                    mr.IsDeleted = true;
                    mr.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    mr.RoomCode = candidateCode;
                }
            }
            if (malformedRooms.Count > 0)
            {
                await dbContext.SaveChangesAsync();
            }

            // Dọn dẹp các đơn đặt phòng thủ công bị lỗi trùng lịch trước đây phát sinh thành đơn "Từ chối"
            var phantomManualRejections = await dbContext.Bookings
                .IgnoreQueryFilters()
                .Where(b => !b.IsDeleted
                    && b.Status == "Từ chối"
                    && b.RejectionReason != null
                    && b.RejectionReason.Contains("R01_TRUNG_LICH")
                    && b.Note != null
                    && b.Note.Contains("Đăng ký thủ công"))
                .ToListAsync();
            if (phantomManualRejections.Count > 0)
            {
                foreach (var pb in phantomManualRejections)
                {
                    pb.IsDeleted = true;
                    pb.UpdatedAt = DateTime.UtcNow;
                }
                await dbContext.SaveChangesAsync();
            }

            // Ẩn các phòng demo cũ không còn thuộc danh mục sử dụng.
            // Các mã A101–A511/B201–B511 được seed lại ở bước phòng học theo tiết.
            var newRoomCodes = demoRooms.Select(r => r.Code).ToHashSet();
            var legacyRoomCodes = new[] { "C101" };

            var staleRooms = await dbContext.Rooms
                .IgnoreQueryFilters()
                .Where(r => legacyRoomCodes.Contains(r.RoomCode) && !newRoomCodes.Contains(r.RoomCode))
                .ToListAsync();

            foreach (var room in staleRooms)
            {
                room.IsDeleted = true;
                room.Status = RoomStatuses.Maintenance;
                room.UpdatedAt = DateTime.UtcNow;
            }

            // Ẩn các loại phòng demo cũ không còn sử dụng; giữ lại loại phòng
            // lý thuyết/thực hành cho phòng học theo tiết.
            var legacyRoomTypeNames = new[]
            {
                "Hội trường", "Phòng họp"
            };

            var staleRoomTypes = await dbContext.RoomTypes
                .IgnoreQueryFilters()
                .Where(rt => legacyRoomTypeNames.Contains(rt.Name))
                .ToListAsync();

            foreach (var roomType in staleRoomTypes)
            {
                roomType.IsDeleted = true;
                roomType.Status = "Ngừng hoạt động";
                roomType.UpdatedAt = DateTime.UtcNow;
            }

            await EnsureAcademicRoomsAsync(dbContext, academicDepartmentId);

            await dbContext.SaveChangesAsync();
        }

        /// <summary>
        /// Seed 11 phòng thực hành A101–A111 và 88 phòng lý thuyết A201–A511/B201–B511.
        /// Mỗi mã phòng được tìm kể cả bản ghi đã xóa mềm để tái sử dụng Id cũ,
        /// tránh nhân đôi phòng hoặc làm mất lịch sử đặt phòng.
        /// </summary>
        private static async Task EnsureAcademicRoomsAsync(ApplicationDbContext dbContext, int departmentId)
        {
            var theoryType = await EnsureRoomTypeAsync(
                dbContext,
                RoomCatalogSeed.TheoryRoomTypeName,
                "Phòng lý thuyết, đăng ký theo 16 tiết học cố định.",
                RoomCatalogSeed.TheoryRoomCapacity,
                departmentId,
                isBookingByPeriod: true);

            var practiceType = await EnsureRoomTypeAsync(
                dbContext,
                RoomCatalogSeed.PracticeRoomTypeName,
                "Phòng máy thực hành, đăng ký theo 16 tiết học cố định.",
                RoomCatalogSeed.PracticeRoomCapacity,
                departmentId,
                isBookingByPeriod: true);

            await EnsureRoomSetAsync(dbContext, RoomCatalogSeed.TheoryRooms, theoryType.Id);
            await EnsureRoomSetAsync(dbContext, RoomCatalogSeed.PracticeRooms, practiceType.Id);
        }

        private static async Task EnsureRoomSetAsync(
            ApplicationDbContext dbContext,
            IReadOnlyList<RoomCatalogSeed.RoomSeed> rooms,
            int roomTypeId)
        {
            var codes = rooms.Select(r => r.Code).ToList();
            var existingRooms = await dbContext.Rooms
                .IgnoreQueryFilters()
                .Where(r => codes.Contains(r.RoomCode))
                .ToDictionaryAsync(r => r.RoomCode);

            foreach (var seed in rooms)
            {
                if (existingRooms.TryGetValue(seed.Code, out var room))
                {
                    var reclassified = room.RoomTypeId != roomTypeId;
                    room.Name = seed.Name;
                    room.Building = seed.Building;
                    room.Floor = seed.Floor;
                    room.RoomNumber = seed.RoomNumber;
                    room.Capacity = seed.Capacity;
                    room.RoomTypeId = roomTypeId;
                    room.IsDeleted = false;
                    room.UpdatedAt = DateTime.UtcNow;
                    // Chỉ đặt lại trạng thái khi phòng được tái sử dụng; giữ
                    // nguyên trạng thái bảo trì do quản trị viên thiết lập.
                    if (reclassified || !RoomStatuses.IsValid(room.Status))
                        room.Status = RoomStatuses.Available;
                    if (reclassified || string.IsNullOrWhiteSpace(room.Description))
                        room.Description = seed.Description;
                    continue;
                }

                dbContext.Rooms.Add(new Room
                {
                    Name = seed.Name,
                    RoomCode = seed.Code,
                    Building = seed.Building,
                    Floor = seed.Floor,
                    RoomNumber = seed.RoomNumber,
                    Capacity = seed.Capacity,
                    RoomTypeId = roomTypeId,
                    Status = RoomStatuses.Available,
                    Description = seed.Description,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        private static async Task<RoomType> EnsureRoomTypeAsync(
            ApplicationDbContext dbContext,
            string name,
            string description,
            int defaultCapacity,
            int departmentId,
            bool isBookingByPeriod = false,
            bool requiresSecondApproval = false)
        {
            var roomType = await dbContext.RoomTypes
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(rt => rt.Name == name);

            if (roomType == null)
            {
                roomType = new RoomType
                {
                    Name = name,
                    Description = description,
                    DefaultCapacity = defaultCapacity,
                    DepartmentId = departmentId,
                    IsBookingByPeriod = isBookingByPeriod,
                    RequiresSecondApproval = requiresSecondApproval,
                    Status = "Hoạt động",
                    CreatedAt = DateTime.UtcNow
                };
                dbContext.RoomTypes.Add(roomType);
                await dbContext.SaveChangesAsync();
                return roomType;
            }

            roomType.Description = description;
            roomType.DefaultCapacity = defaultCapacity;
            roomType.DepartmentId = departmentId;
            roomType.IsBookingByPeriod = isBookingByPeriod;
            roomType.RequiresSecondApproval = requiresSecondApproval;
            roomType.Status = "Hoạt động";
            roomType.IsDeleted = false;
            roomType.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
            return roomType;
        }

        private static async Task EnsureViolationTypesAsync(ApplicationDbContext dbContext)
        {
            if (!await dbContext.ViolationTypes.AnyAsync())
            {
                var types = new List<ViolationType>
                {
                    new ViolationType
                    {
                        Code = "VT01",
                        Name = "Trả phòng trễ giờ",
                        Description = "Không bàn giao phòng đúng giờ kết thúc đã đăng ký gây ảnh hưởng ca tiếp theo",
                        Severity = 1,
                        DefaultPenalty = "Nhắc nhở / Cảnh cáo lần đầu",
                        CreatedAt = DateTime.UtcNow
                    },
                    new ViolationType
                    {
                        Code = "VT02",
                        Name = "Gây ồn ào mất trật tự",
                        Description = "La hét, mở âm thanh quá lớn ảnh hưởng các phòng xung quanh trong thư viện",
                        Severity = 1,
                        DefaultPenalty = "Yêu cầu giữ trật tự / Nhắc nhở",
                        CreatedAt = DateTime.UtcNow
                    },
                    new ViolationType
                    {
                        Code = "VT03",
                        Name = "Mang đồ ăn, thức uống có mùi",
                        Description = "Mang thức ăn nhanh, nước uống có màu/mùi vào phòng trái quy định",
                        Severity = 2,
                        DefaultPenalty = "Cảnh cáo & Vệ sinh lại phòng",
                        CreatedAt = DateTime.UtcNow
                    },
                    new ViolationType
                    {
                        Code = "VT04",
                        Name = "Không vệ sinh / Không tắt thiết bị",
                        Description = "Xả rác bừa bãi, không tắt đèn, quạt, máy lạnh khi rời phòng",
                        Severity = 2,
                        DefaultPenalty = "Cảnh cáo & Cấm mượn phòng 3 ngày",
                        CreatedAt = DateTime.UtcNow
                    },
                    new ViolationType
                    {
                        Code = "VT05",
                        Name = "Làm hư hỏng hoặc thất thoát trang thiết bị",
                        Description = "Làm rơi vỡ micro, đứt dây HDMI, vẽ bậy lên bàn ghế, hư bảng viết",
                        Severity = 3,
                        DefaultPenalty = "Bồi thường chi phí sửa chữa & Cấm mượn phòng 14 ngày",
                        CreatedAt = DateTime.UtcNow
                    },
                    new ViolationType
                    {
                        Code = "VT06",
                        Name = "Sử dụng phòng sai mục đích / Chuyển nhượng",
                        Description = "Đăng ký học nhóm nhưng tổ chức kinh doanh hoặc cho người ngoài thuê lại",
                        Severity = 4,
                        DefaultPenalty = "Cấm mượn phòng 30 ngày & Trừ điểm rèn luyện",
                        CreatedAt = DateTime.UtcNow
                    }
                };

                await dbContext.ViolationTypes.AddRangeAsync(types);
                await dbContext.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Khởi tạo dữ liệu mẫu Báo cáo sự cố & Lịch sử bảo trì thiết bị, phòng học
        /// </summary>
        private static async Task EnsureIncidentReportsAsync(ApplicationDbContext dbContext)
        {
            if (await dbContext.IncidentReports.IgnoreQueryFilters().AnyAsync())
            {
                return;
            }

            var roomTv02 = await dbContext.Rooms.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.RoomCode == "TV02");
            var roomTt01 = await dbContext.Rooms.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.RoomCode == "TT01");
            var roomTv01 = await dbContext.Rooms.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.RoomCode == "TV01");
            var adminUser = await dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.UserName == "admin" || u.Email == "admin@huit.edu.vn")
                ?? await dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync();

            var reports = new List<IncidentReport>
            {
                new IncidentReport
                {
                    Code = "SC-20261101-001",
                    TargetType = "Thiết bị",
                    Category = "Thiết bị hư hỏng",
                    Severity = "Khẩn cấp",
                    EquipmentName = "Bảng tương tác thông minh Promethean",
                    Title = "Bảng tương tác TV02 bị chập nguồn, không lên cảm ứng",
                    Description = "Bảng tương tác thông minh không nhận nguồn điện khi khởi động, màn hình tối đen. Nghi ngờ lỏng chân cắm hoặc nguồn hỏng.",
                    Status = "Đang bảo trì",
                    ReportedByName = "Thư viện viên Ca sáng",
                    ReporterPhone = "0908123456",
                    AssignedTechnician = "Nguyễn Văn Kỹ Thuật",
                    TechnicianNote = "Đã tháo kiểm tra bo nguồn, đang chờ linh kiện thay thế từ hãng",
                    RepairCost = 450000m,
                    StaffNote = "Đã tạm dừng nhận đặt phòng TV02 cho đến khi xử lý xong thiết bị",
                    RoomId = roomTv02?.Id,
                    ReportedByUserId = adminUser?.Id,
                    ReportedAt = DateTime.UtcNow.AddDays(-2),
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new IncidentReport
                {
                    Code = "SC-20261102-002",
                    TargetType = "Phòng",
                    Category = "Điện / Chiếu sáng / Điều hòa",
                    Severity = "Trung bình",
                    EquipmentName = "Điều hòa Daikin Inverter 2.5HP",
                    Title = "Điều hòa phòng TT01 làm mát yếu và nhỏ giọt nước",
                    Description = "Dàn lạnh điều hòa chạy nhưng làm lạnh rất chậm, phía góc phải có hiện tượng rỉ giọt nước xuống sàn.",
                    Status = "Chờ tiếp nhận",
                    ReportedByName = "Giảng viên mượn phòng",
                    ReporterPhone = "0912345678",
                    AssignedTechnician = null,
                    TechnicianNote = null,
                    RepairCost = null,
                    StaffNote = "Cần phân công kỹ thuật viên bảo dưỡng lưới lọc và thông ống thoát nước",
                    RoomId = roomTt01?.Id,
                    ReportedByUserId = adminUser?.Id,
                    ReportedAt = DateTime.UtcNow.AddDays(-1),
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new IncidentReport
                {
                    Code = "SC-20261028-003",
                    TargetType = "Thiết bị",
                    Category = "Cơ sở vật chất / Bàn ghế",
                    Severity = "Nhẹ",
                    EquipmentName = "Ghế xoay văn phòng có tựa",
                    Title = "Ghế xoay phòng TV01 bị lỏng ben hơi nâng hạ",
                    Description = "Ghế ngồi bị tụt ben hơi khi người dùng ngồi xuống, chân ghế kêu cọt kẹt.",
                    Status = "Đã khắc phục",
                    ReportedByName = "Nguyễn Văn An (SV)",
                    ReporterPhone = "0934567890",
                    AssignedTechnician = "Trần Kỹ Thuật Cơ Sở",
                    TechnicianNote = "Đã siết lại ốc và thay cụm ben hơi mới, kiểm tra độ an toàn tốt.",
                    RepairCost = 120000m,
                    StaffNote = "Đã nghiệm thu và đưa ghế trở lại phục vụ sinh viên",
                    RoomId = roomTv01?.Id,
                    ReportedByUserId = adminUser?.Id,
                    ResolvedByUserId = adminUser?.Id,
                    ReportedAt = DateTime.UtcNow.AddDays(-6),
                    ResolvedAt = DateTime.UtcNow.AddDays(-5),
                    CreatedAt = DateTime.UtcNow.AddDays(-6)
                }
            };

            await dbContext.IncidentReports.AddRangeAsync(reports);
            await dbContext.SaveChangesAsync();
        }

        /// <summary>
        /// Chuẩn hóa các lệnh cấm mượn phòng đang hoạt động:
        /// Nếu lý do vi phạm ghi rõ 30 ngày (hoặc số ngày cụ thể) nhưng hạn EndAt thực tế bị gán nhầm 14 ngày,
        /// tự động cập nhật EndAt = StartAt + số ngày quy định.
        /// </summary>
        private static async Task EnsureUserRestrictionConsistencyAsync(ApplicationDbContext dbContext)
        {
            var activeRestrictions = await dbContext.UserRestrictions
                .Where(ur => ur.Status == "Hoạt động" && ur.EndAt != null)
                .ToListAsync();

            bool changed = false;
            foreach (var ur in activeRestrictions)
            {
                if (!string.IsNullOrEmpty(ur.Reason))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(ur.Reason, @"(\d+)\s*ngày", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (match.Success && int.TryParse(match.Groups[1].Value, out var days) && days > 0)
                    {
                        var expectedEnd = ur.StartAt.AddDays(days);
                        // Nếu lệch nhau quá 12 tiếng (ví dụ lý do ghi 30 ngày mà EndAt trước đó chỉ cộng 14 ngày)
                        if (Math.Abs((ur.EndAt!.Value - expectedEnd).TotalHours) > 12)
                        {
                            ur.EndAt = expectedEnd;
                            ur.UpdatedAt = DateTime.UtcNow;
                            changed = true;
                        }
                    }
                }
            }

            if (changed)
            {
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
