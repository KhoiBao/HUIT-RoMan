import { useState, useEffect } from "react";
import { api } from "../../lib/api";
import { formatRole } from "../../lib/auth";
import { useConfirm } from "../../context/ConfirmContext";
import {
  SearchIcon,
  AlertTriangleIcon,
  LockIcon,
  UnlockIcon,
  GraduationCapIcon,
  UsersIcon,
  RefreshCwIcon,
  CheckIcon,
  XIcon,
  KeyIcon,
  EyeIcon,
  EyeOffIcon,
  InfoIcon,
  PlusIcon,
} from "../Icon";

export interface UserItem {
  id: number;
  userName: string;
  cardCode: string;
  fullName: string;
  email: string;
  phoneNumber?: string;
  status: string;
  departmentId?: number;
  departmentName?: string;
  role: string;
  createdAt: string;
  isEmployee: boolean;
}

interface DepartmentOption {
  id: number;
  name: string;
  type?: string;
}

interface Props {
  onNotify: (msg: string, type?: "success" | "warning" | "info") => void;
}

export const isUserLocked = (status?: string | null): boolean => {
  if (!status) return false;
  const s = status.trim().toLowerCase();
  return (
    s === "đình chỉ" ||
    s === "không hoạt động" ||
    s === "suspended" ||
    s === "inactive" ||
    s === "khóa" ||
    s === "đã khóa" ||
    s === "ngừng kích hoạt" ||
    s === "locked"
  );
};

export default function AdminUsersTab({ onNotify }: Props) {
  const { confirm, alert } = useConfirm();
  const [users, setUsers] = useState<UserItem[]>([]);
  const [userType, setUserType] = useState<"students" | "lecturers" | "all">("students");
  const [loading, setLoading] = useState<boolean>(true);
  const [searchTerm, setSearchTerm] = useState<string>("");

  const [departments, setDepartments] = useState<DepartmentOption[]>([]);

  // Edit modal
  const [editingUser, setEditingUser] = useState<UserItem | null>(null);
  const [editFullName, setEditFullName] = useState<string>("");
  const [editEmail, setEditEmail] = useState<string>("");
  const [editPhone, setEditPhone] = useState<string>("");
  const [editDepartmentId, setEditDepartmentId] = useState<number | "">("");
  const [editStatus, setEditStatus] = useState<string>("Hoạt động");
  const [editRole, setEditRole] = useState<string>("Student");

  // Reset password modal
  const [resettingUser, setResettingUser] = useState<UserItem | null>(null);
  const [newPassword, setNewPassword] = useState<string>("");
  const [showPassword, setShowPassword] = useState<boolean>(false);
  const [resetSubmitting, setResetSubmitting] = useState<boolean>(false);
  const [resetSuccessResult, setResetSuccessResult] = useState<{ user: UserItem; password: string } | null>(null);

  const [submitting, setSubmitting] = useState<boolean>(false);

  // Create user modal
  const [createOpen, setCreateOpen] = useState<boolean>(false);
  const [createSubmitting, setCreateSubmitting] = useState<boolean>(false);
  const [createForm, setCreateForm] = useState({
    cardCode: "",
    fullName: "",
    email: "",
    phoneNumber: "",
    role: "Student",
    departmentId: "" as number | "",
    password: "",
  });
  const [createdResult, setCreatedResult] = useState<{
    fullName: string;
    cardCode: string;
    password: string;
  } | null>(null);

  useEffect(() => {
    api
      .get("/api/Departments")
      .then((res) => {
        const list = res.data?.data || res.data || [];
        setDepartments(list);
      })
      .catch((err) => console.warn("Lỗi tải danh sách khoa/đơn vị:", err));
  }, []);

  const fetchUsers = async () => {
    try {
      setLoading(true);
      let endpoint = "/api/Users/students";
      if (userType === "lecturers") endpoint = "/api/Users/lecturers";
      if (userType === "all") endpoint = "/api/Users";

      const res = await api.get(endpoint);
      setUsers(res.data?.data || res.data || []);
    } catch (err: any) {
      console.error("Failed to load users:", err);
      onNotify("Không thể tải danh sách người dùng.", "warning");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchUsers();
  }, [userType]);

  const filteredUsers = users.filter((u) => {
    if (!searchTerm.trim()) return true;
    const q = searchTerm.toLowerCase().trim();
    return (
      (u.cardCode || "").toLowerCase().includes(q) ||
      (u.fullName || "").toLowerCase().includes(q) ||
      (u.email || "").toLowerCase().includes(q) ||
      (u.phoneNumber || "").toLowerCase().includes(q) ||
      (u.departmentName || "").toLowerCase().includes(q) ||
      (u.role || "").toLowerCase().includes(q) ||
      formatRole(u.role).toLowerCase().includes(q)
    );
  });

  const openEdit = (u: UserItem) => {
    setEditingUser(u);
    setEditFullName(u.fullName || "");
    setEditEmail(u.email || "");
    setEditPhone(u.phoneNumber || "");
    setEditDepartmentId(u.departmentId ?? "");
    let normalizedStatus = u.status;
    if (normalizedStatus === "Active") normalizedStatus = "Hoạt động";
    else if (normalizedStatus === "Suspended") normalizedStatus = "Đình chỉ";
    else if (normalizedStatus === "Inactive") normalizedStatus = "Không hoạt động";
    setEditStatus(normalizedStatus || "Hoạt động");
    setEditRole(u.role || "Student");
  };

  const handleSaveUser = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingUser) return;
    try {
      setSubmitting(true);
      // 1. Update basic info
      await api.put(`/api/Users/${editingUser.id}`, {
        fullName: editFullName.trim(),
        email: editEmail.trim(),
        phoneNumber: editPhone.trim(),
        status: editStatus,
        departmentId: editDepartmentId ? Number(editDepartmentId) : null,
      });

      // 2. If role changed, update role
      if (editRole !== editingUser.role) {
        await api.patch(`/api/Users/${editingUser.id}/role`, {
          role: editRole,
        });
      }

      // 3. If status changed, update status
      if (editStatus !== editingUser.status) {
        await api.patch(`/api/Users/${editingUser.id}/status?status=${editStatus}`);
      }

      onNotify(`Đã cập nhật thông tin người dùng ${editFullName}!`, "success");
      setEditingUser(null);
      await fetchUsers();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || "Lỗi khi lưu thông tin người dùng.",
        "warning"
      );
    } finally {
      setSubmitting(false);
    }
  };

  // Toggle account lock
  const handleToggleLock = async (u: UserItem) => {
    const isLocked = isUserLocked(u.status);
    const nextStatus = isLocked ? "Hoạt động" : "Đình chỉ";
    const actionName = isLocked ? "Mở khóa tài khoản" : "Khóa tài khoản";

    const confirmed = await confirm({
      title: `Xác nhận ${actionName.toLowerCase()}`,
      message: `Bạn có chắc chắn muốn ${actionName.toLowerCase()} người dùng "${u.fullName}"?`,
      subMessage: !isLocked
        ? "Người dùng này sẽ bị chặn đăng nhập và tạm ngưng quyền mượn phòng ngay lập tức."
        : "Tài khoản sẽ được kích hoạt lại và có thể đăng nhập bình thường.",
      itemDetails: [
        { label: "Họ và tên", value: u.fullName },
        { label: "Mã thẻ / MSSV", value: u.cardCode || "—" },
        { label: "Vai trò", value: formatRole(u.role) },
        { label: "Trạng thái mới", value: nextStatus },
      ],
      type: isLocked ? "info" : "warning",
      confirmText: actionName,
      cancelText: "Hủy bỏ",
    });

    if (!confirmed) return;

    try {
      await api.patch(`/api/Users/${u.id}/status?status=${nextStatus}`);
      onNotify(`Đã ${actionName.toLowerCase()} thành công!`, "info");
      await fetchUsers();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || "Lỗi cập nhật trạng thái tài khoản.",
        "warning"
      );
    }
  };

  const openResetPassword = (u: UserItem) => {
    setResettingUser(u);
    setNewPassword("");
    setShowPassword(false);
    setResetSuccessResult(null);
  };

  const handleResetPassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resettingUser) return;
    if (!newPassword || newPassword.trim().length < 6) {
      await alert({
        title: "Mật khẩu không hợp lệ",
        message: "Mật khẩu mới phải có tối thiểu 6 ký tự.",
        type: "warning",
      });
      return;
    }
    try {
      setResetSubmitting(true);
      const res = await api.post(`/api/Users/${resettingUser.id}/reset-password`, {
        newPassword: newPassword.trim(),
      });
      const pwdSet = newPassword.trim();
      setResetSuccessResult({ user: resettingUser, password: pwdSet });
      onNotify(res.data?.message || `Đã đặt lại mật khẩu cho ${resettingUser.fullName}!`, "success");
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || err.response?.data || "Lỗi khi đặt lại mật khẩu.",
        "warning"
      );
    } finally {
      setResetSubmitting(false);
    }
  };


  const openCreate = () => {
    const defaultDept =
      departments.find((d) => d.type === "Faculty")?.id ||
      departments[0]?.id ||
      "";
    setCreateForm({
      cardCode: "",
      fullName: "",
      email: "",
      phoneNumber: "",
      role: "Student",
      departmentId: defaultDept,
      password: "",
    });
    setCreatedResult(null);
    setCreateOpen(true);
  };

  const handleCreateUser = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      setCreateSubmitting(true);
      const res = await api.post("/api/Users", {
        cardCode: createForm.cardCode.trim(),
        fullName: createForm.fullName.trim(),
        email: createForm.email.trim(),
        phoneNumber: createForm.phoneNumber.trim() || null,
        role: createForm.role,
        departmentId: createForm.departmentId ? Number(createForm.departmentId) : undefined,
        password: createForm.password.trim() || null,
      });
      const created = res.data?.data;
      setCreatedResult({
        fullName: created?.user?.fullName || createForm.fullName.trim(),
        cardCode: created?.user?.cardCode || createForm.cardCode.trim(),
        password: created?.password || createForm.password.trim() || "Huit@123",
      });
      onNotify(res.data?.message || "Đã tạo tài khoản mới!", "success");

      const nextType =
        createForm.role === "Student"
          ? "students"
          : createForm.role === "Lecturer"
            ? "lecturers"
            : "all";
      if (nextType === userType) await fetchUsers();
      else setUserType(nextType);
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || err.response?.data || "Lỗi khi tạo tài khoản.",
        "warning"
      );
    } finally {
      setCreateSubmitting(false);
    }
  };

  return (
    <div className="admin-subtab-container">
      <div className="admin-subtab-header">
        <div>
          <h2 className="admin-subtab-title flex items-center gap-2">
            <GraduationCapIcon size={24} className="icon-blue-glow inline-block" />
            <span>Quản lý Sinh viên &amp; Giảng viên</span>
          </h2>
          <p className="admin-subtab-subtitle">
            Tra cứu tài khoản người dùng, quản lý quyền hạn và điều phối trạng thái truy cập hệ thống.
          </p>
        </div>

        <div className="admin-subtab-actions">
          <button
            type="button"
            className="btn-admin-pill-primary"
            onClick={openCreate}
          >
            <span>Thêm tài khoản</span>
          </button>

          <button
            type="button"
            className="admin-btn-refresh flex items-center gap-1.5"
            onClick={fetchUsers}
            disabled={loading}
          >
            <RefreshCwIcon size={14} className={loading ? "animate-spin" : ""} />
            <span>{loading ? "Đang tải..." : "Làm mới dữ liệu"}</span>
          </button>
        </div>
      </div>

      {/* Switch between Sinh viên vs Giảng viên vs Tất cả */}
      <div className="admin-filter-bar">
        <div className="admin-status-filters">
          <button
            type="button"
            className={`filter-pill-btn flex items-center gap-1.5 ${userType === "students" ? "active-pill" : ""
              }`}
            onClick={() => setUserType("students")}
          >
            <GraduationCapIcon size={15} />
            <span>Danh sách Sinh viên</span>
          </button>
          <button
            type="button"
            className={`filter-pill-btn flex items-center gap-1.5 ${userType === "lecturers" ? "active-pill" : ""
              }`}
            onClick={() => setUserType("lecturers")}
          >
            <UsersIcon size={15} />
            <span>Danh sách Giảng viên</span>
          </button>
          <button
            type="button"
            className={`filter-pill-btn flex items-center gap-1.5 ${userType === "all" ? "active-pill" : ""
              }`}
            onClick={() => setUserType("all")}
          >
            <UsersIcon size={15} />
            <span>Tất cả người dùng</span>
          </button>
        </div>

        <div className="admin-search-box max-w-400">
          <SearchIcon size={18} className="search-icon-muted" />
          <input
            type="text"
            placeholder="Tìm theo MSSV / Mã thẻ, Họ tên, Email..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
          />
        </div>
      </div>

      {loading ? (
        <div className="admin-loading-state">
          <div className="spinner-dots" />
          <p>Đang tải danh sách người dùng...</p>
        </div>
      ) : filteredUsers.length === 0 ? (
        <div className="admin-empty-state">
          <AlertTriangleIcon size={36} className="text-muted" />
          <p className="empty-title">Không tìm thấy người dùng nào</p>
        </div>
      ) : (
        <div className="admin-table-responsive">
          <table className="admin-data-table">
            <thead>
              <tr>
                <th>Mã thẻ / MSSV</th>
                <th>Họ và tên</th>
                <th>Khoa / Đơn vị</th>
                <th>Email HUIT</th>
                <th>Số điện thoại</th>
                <th>Vai trò</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {filteredUsers.map((u) => {
                const isLocked = isUserLocked(u.status);

                return (
                  <tr
                    key={u.id}
                    className="admin-clickable-row"
                    onClick={() => openEdit(u)}
                    title="Bấm vào dòng để chỉnh sửa thông tin người dùng"
                  >
                    <td>
                      <span className="code-tag">{u.cardCode || u.userName}</span>
                    </td>
                    <td className="font-semibold text-highlight">{u.fullName}</td>
                    <td>
                      {u.departmentName ? (
                        <span
                          style={{
                            display: "inline-block",
                            padding: "2px 8px",
                            borderRadius: "12px",
                            fontSize: "12px",
                            fontWeight: 500,
                            backgroundColor: "#eff6ff",
                            color: "#1d4ed8",
                            border: "1px solid #bfdbfe",
                          }}
                        >
                          {u.departmentName}
                        </span>
                      ) : (
                        <span className="text-muted text-xs">—</span>
                      )}
                    </td>
                    <td className="text-xs text-muted">{u.email}</td>
                    <td className="text-xs">{u.phoneNumber || "—"}</td>
                    <td>
                      <span className="tag-role-pill">{formatRole(u.role)}</span>
                    </td>
                    <td>
                      <span
                        className={`admin-status-pill flex items-center gap-1 ${isLocked ? "pill-rejected" : "pill-approved"
                          }`}
                      >
                        {isLocked ? (
                          <>
                            <LockIcon size={12} />
                            <span>Đã khóa</span>
                          </>
                        ) : (
                          <>
                            <CheckIcon size={12} />
                            <span>Hoạt động</span>
                          </>
                        )}
                      </span>
                    </td>
                    <td onClick={(e) => e.stopPropagation()}>
                      <div className="table-action-btns">
                        <button
                          type="button"
                          className="btn-action-icon"
                          onClick={() => openEdit(u)}
                        >
                          Sửa
                        </button>
                        <button
                          type="button"
                          className="btn-action-icon text-amber-600 hover:text-amber-700"
                          title="Đặt lại mật khẩu cho tài khoản này"
                          onClick={() => openResetPassword(u)}
                        >
                          <KeyIcon size={14} />
                          <span>Đặt lại MK</span>
                        </button>
                        <button
                          type="button"
                          className={`btn-action-icon ${isLocked ? "btn-status-restore" : "btn-action-delete"
                            }`}
                          title={isLocked ? "Mở khóa tài khoản" : "Khóa tài khoản"}
                          onClick={() => handleToggleLock(u)}
                        >
                          {isLocked ? <UnlockIcon size={14} /> : <LockIcon size={14} />}
                          <span>{isLocked ? "Mở khóa" : "Khóa"}</span>
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {/* Edit User Modal */}
      {editingUser && (
        <div className="admin-modal-overlay">
          <div className="admin-modal-content">
            <div className="modal-header">
              <h3 className="modal-title">
                Chỉnh sửa tài khoản: {editingUser.fullName}
              </h3>
              <button
                type="button"
                className="modal-close-btn"
                onClick={() => setEditingUser(null)}
              >
                <XIcon size={16} />
              </button>
            </div>

            <form onSubmit={handleSaveUser}>
              <div className="modal-body">
                <div className="form-group-admin">
                  <label>Mã thẻ / MSSV (Cố định):</label>
                  <input
                    type="text"
                    className="admin-input bg-gray-50"
                    value={editingUser.cardCode}
                    disabled
                  />
                </div>

                <div className="form-group-admin">
                  <label>Họ và tên:</label>
                  <input
                    type="text"
                    className="admin-input"
                    value={editFullName}
                    onChange={(e) => setEditFullName(e.target.value)}
                    required
                  />
                </div>

                <div className="form-group-admin">
                  <label>Email liên hệ:</label>
                  <input
                    type="email"
                    className="admin-input"
                    value={editEmail}
                    onChange={(e) => setEditEmail(e.target.value)}
                    required
                  />
                </div>

                <div className="form-group-admin">
                  <label>Số điện thoại:</label>
                  <input
                    type="tel"
                    className="admin-input"
                    value={editPhone}
                    onChange={(e) => setEditPhone(e.target.value)}
                  />
                </div>

                <div className="form-group-admin">
                  <label>Khoa / Đơn vị trực thuộc (*):</label>
                  <select
                    className="admin-input"
                    value={editDepartmentId}
                    onChange={(e) =>
                      setEditDepartmentId(
                        e.target.value ? Number(e.target.value) : ""
                      )
                    }
                  >
                    <option value="">-- Chưa phân khoa / đơn vị --</option>
                    {departments.map((d) => (
                      <option key={d.id} value={d.id}>
                        {d.name}{" "}

                      </option>
                    ))}
                  </select>
                </div>

                <div className="grid-2-col">
                  <div className="form-group-admin">
                    <label>Vai trò hệ thống:</label>
                    <select
                      className="admin-input"
                      value={editRole}
                      onChange={(e) => setEditRole(e.target.value)}
                    >
                      <option value="Student">Sinh viên</option>
                      <option value="Lecturer">Giảng viên</option>
                      <option value="Employee">Nhân viên</option>
                      <option value="Manager">Quản lý đơn vị</option>
                      <option value="Admin">Quản trị viên</option>
                    </select>
                  </div>

                  <div className="form-group-admin">
                    <label>Trạng thái tài khoản:</label>
                    <select
                      className="admin-input"
                      value={editStatus}
                      onChange={(e) => setEditStatus(e.target.value)}
                    >
                      <option value="Hoạt động">Hoạt động</option>
                      <option value="Đình chỉ">Khóa tài khoản</option>
                      <option value="Không hoạt động">Ngừng kích hoạt</option>
                    </select>
                  </div>
                </div>
              </div>

              <div className="modal-footer">
                <button
                  type="button"
                  className="btn-cancel"
                  onClick={() => setEditingUser(null)}
                >
                  Hủy bỏ
                </button>
                <button
                  type="submit"
                  className="btn-confirm-save flex items-center gap-1.5"
                  disabled={submitting}
                >
                  {submitting ? (
                    "Đang lưu..."
                  ) : (
                    <>
                      <CheckIcon size={15} />
                      <span>Lưu thay đổi</span>
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Reset Password Modal */}
      {resettingUser && (
        <div className="admin-modal-overlay">
          <div className="admin-modal-content" style={{ maxWidth: 480 }}>
            <div className="modal-header">
              <h3 className="modal-title" style={{ display: "flex", alignItems: "center", gap: 8 }}>
                <KeyIcon size={20} className="icon-blue-glow" />
                <span>Đặt lại mật khẩu</span>
              </h3>
              <button
                type="button"
                className="modal-close-btn"
                onClick={() => setResettingUser(null)}
              >
                <XIcon size={16} />
              </button>
            </div>

            {resetSuccessResult ? (
              <div className="modal-body" style={{ textAlign: "center", padding: "20px 16px" }}>
                <div style={{ width: 48, height: 48, borderRadius: "50%", backgroundColor: "#dcfce7", display: "flex", alignItems: "center", justifyContent: "center", margin: "0 auto 14px", color: "#15803d" }}>
                  <CheckIcon size={24} />
                </div>
                <h4 style={{ fontSize: 16, fontWeight: 700, color: "#1e293b", marginBottom: 6 }}>
                  Đặt lại mật khẩu thành công!
                </h4>
                <p style={{ fontSize: 13, color: "#475569", marginBottom: 14 }}>
                  Mật khẩu mới cho tài khoản <strong>{resetSuccessResult.user.fullName}</strong> ({resetSuccessResult.user.cardCode || resetSuccessResult.user.userName}):
                </p>
                <div style={{ backgroundColor: "#f1f5f9", padding: "10px 16px", borderRadius: 8, display: "flex", alignItems: "center", justifyContent: "center", gap: 10, border: "1px solid #cbd5e1", marginBottom: 14 }}>
                  <code style={{ fontSize: 18, fontWeight: 700, color: "#0f172a", letterSpacing: "0.05em" }}>
                    {resetSuccessResult.password}
                  </code>
                </div>
                <p style={{ fontSize: 12, color: "#64748b", marginBottom: 20 }}>
                  Hãy gửi mật khẩu này cho người dùng. Người dùng có thể dùng để đăng nhập ngay và tự đổi lại mật khẩu sau.
                </p>
                <div className="modal-footer" style={{ justifyContent: "center" }}>
                  <button
                    type="button"
                    className="btn-confirm-save"
                    onClick={() => setResettingUser(null)}
                  >
                    Đóng cửa sổ
                  </button>
                </div>
              </div>
            ) : (
              <form onSubmit={handleResetPassword}>
                <div className="modal-body">
                  <div style={{ backgroundColor: "#f8fafc", padding: 12, borderRadius: 8, border: "1px solid #e2e8f0", marginBottom: 16 }}>
                    <div style={{ fontSize: 13, fontWeight: 600, color: "#1e293b" }}>
                      {resettingUser.fullName}
                    </div>
                    <div style={{ fontSize: 12, color: "#64748b", marginTop: 2 }}>
                      Mã thẻ / MSSV: <strong>{resettingUser.cardCode || resettingUser.userName}</strong> • {formatRole(resettingUser.role)}
                    </div>
                    <div style={{ fontSize: 12, color: "#64748b" }}>
                      Email: {resettingUser.email || "Chưa cập nhật"}
                    </div>
                  </div>

                  <div className="form-group-admin">
                    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 6 }}>
                      <label style={{ margin: 0 }}>Mật khẩu mới (*):</label>
                      <button
                        type="button"
                        style={{ background: "none", border: "none", color: "#0284c7", fontSize: 12, cursor: "pointer", textDecoration: "underline" }}
                        onClick={() => setNewPassword("Huit@123")}
                      >
                        Dùng mặc định: Huit@123
                      </button>
                    </div>

                    <div style={{ position: "relative" }}>
                      <input
                        type={showPassword ? "text" : "password"}
                        className="admin-input"
                        value={newPassword}
                        onChange={(e) => setNewPassword(e.target.value)}
                        placeholder="Nhập mật khẩu mới (ít nhất 6 ký tự)"
                        required
                        minLength={6}
                        style={{ paddingRight: 40 }}
                      />
                      <button
                        type="button"
                        onClick={() => setShowPassword(!showPassword)}
                        style={{
                          position: "absolute",
                          right: 10,
                          top: "50%",
                          transform: "translateY(-50%)",
                          background: "none",
                          border: "none",
                          cursor: "pointer",
                          color: "#64748b",
                          display: "flex",
                          alignItems: "center",
                        }}
                      >
                        {showPassword ? <EyeOffIcon size={16} /> : <EyeIcon size={16} />}
                      </button>
                    </div>
                    <span style={{ fontSize: 11, color: "#64748b", display: "block", marginTop: 4 }}>
                      Tối thiểu 6 ký tự, có thể bao gồm chữ hoa, chữ thường và số (Ví dụ: <code>Huit@123</code>).
                    </span>
                  </div>

                  <div style={{ backgroundColor: "#eff6ff", padding: "10px 12px", borderRadius: 6, border: "1px solid #bfdbfe", fontSize: 12, color: "#1e40af", display: "flex", alignItems: "center", gap: 8 }}>
                    <span style={{ flexShrink: 0, display: "inline-flex" }}>
                      <InfoIcon size={16} />
                    </span>
                    <span>Sau khi đặt lại, sinh viên / giảng viên có thể dùng mật khẩu mới này để đăng nhập ngay lập tức.</span>
                  </div>
                </div>

                <div className="modal-footer">
                  <button
                    type="button"
                    className="btn-cancel"
                    onClick={() => setResettingUser(null)}
                  >
                    Hủy bỏ
                  </button>
                  <button
                    type="submit"
                    className="btn-confirm-save flex items-center gap-1.5"
                    disabled={resetSubmitting}
                  >
                    {resetSubmitting ? (
                      "Đang xử lý..."
                    ) : (
                      <>
                        <KeyIcon size={15} />
                        <span>Xác nhận đặt lại</span>
                      </>
                    )}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}
      {/* Create User Modal */}
      {createOpen && (
        <div className="admin-modal-overlay">
          <div className="admin-modal-content" style={{ maxWidth: 560 }}>
            <div className="modal-header">
              <h3
                className="modal-title"
                style={{ display: "flex", alignItems: "center", gap: 8 }}
              >
                <UsersIcon size={20} className="icon-blue-glow" />
                <span>Thêm tài khoản mới</span>
              </h3>
              <button
                type="button"
                className="modal-close-btn"
                onClick={() => setCreateOpen(false)}
                aria-label="Đóng hộp thoại thêm tài khoản"
              >
                <XIcon size={16} />
              </button>
            </div>

            {createdResult ? (
              <div className="modal-body" style={{ textAlign: "center", padding: "20px 16px" }}>
                <div
                  style={{
                    width: 48,
                    height: 48,
                    borderRadius: "50%",
                    backgroundColor: "#dcfce7",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    margin: "0 auto 14px",
                    color: "#15803d",
                  }}
                >
                  <CheckIcon size={24} />
                </div>
                <h4 style={{ fontSize: 16, fontWeight: 700, color: "#1e293b", marginBottom: 6 }}>
                  Đã tạo tài khoản thành công!
                </h4>
                <p style={{ fontSize: 13, color: "#475569", marginBottom: 14 }}>
                  Tài khoản <strong>{createdResult.fullName}</strong> ({createdResult.cardCode}) có mật khẩu khởi tạo:
                </p>
                <div
                  style={{
                    backgroundColor: "#f1f5f9",
                    padding: "10px 16px",
                    borderRadius: 8,
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    gap: 10,
                    border: "1px solid #cbd5e1",
                    marginBottom: 14,
                  }}
                >
                  <code style={{ fontSize: 18, fontWeight: 700, color: "#0f172a", letterSpacing: "0.05em" }}>
                    {createdResult.password}
                  </code>
                </div>
                <p style={{ fontSize: 12, color: "#64748b", marginBottom: 20 }}>
                  Mật khẩu chỉ hiển thị một lần. Hãy gửi cho người dùng và nhắc họ đổi lại sau khi đăng nhập.
                </p>
                <div className="modal-footer" style={{ justifyContent: "center" }}>
                  <button type="button" className="btn-cancel" onClick={() => setCreateOpen(false)}>
                    Đóng
                  </button>
                  <button
                    type="button"
                    className="btn-confirm-save"
                    onClick={() => {
                      setCreatedResult(null);
                      setCreateForm({
                        cardCode: "",
                        fullName: "",
                        email: "",
                        phoneNumber: "",
                        role: "Student",
                        departmentId:
                          departments.find((d) => d.type === "Faculty")?.id ||
                          departments[0]?.id ||
                          "",
                        password: "",
                      });
                    }}
                  >
                    <PlusIcon size={15} />
                    <span>Tạo tài khoản khác</span>
                  </button>
                </div>
              </div>
            ) : (
              <form onSubmit={handleCreateUser}>
                <div className="modal-body">
                  <div className="form-group-admin">
                    <label>Mã thẻ / MSSV (*):</label>
                    <input
                      type="text"
                      className="admin-input"
                      value={createForm.cardCode}
                      onChange={(e) => setCreateForm({ ...createForm, cardCode: e.target.value })}
                      maxLength={50}
                      required
                      autoFocus
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Họ và tên (*):</label>
                    <input
                      type="text"
                      className="admin-input"
                      value={createForm.fullName}
                      onChange={(e) => setCreateForm({ ...createForm, fullName: e.target.value })}
                      required
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Email đăng nhập (*):</label>
                    <input
                      type="email"
                      className="admin-input"
                      value={createForm.email}
                      onChange={(e) => setCreateForm({ ...createForm, email: e.target.value })}
                      required
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Số điện thoại:</label>
                    <input
                      type="tel"
                      className="admin-input"
                      value={createForm.phoneNumber}
                      onChange={(e) => setCreateForm({ ...createForm, phoneNumber: e.target.value })}
                      placeholder="VD: 0912345678"
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Khoa / Đơn vị trực thuộc (*):</label>
                    <select
                      className="admin-input"
                      value={createForm.departmentId}
                      onChange={(e) =>
                        setCreateForm({
                          ...createForm,
                          departmentId: e.target.value ? Number(e.target.value) : "",
                        })
                      }
                      required
                    >
                      <option value="">-- Chọn Khoa / Đơn vị --</option>
                      {departments.map((d) => (
                        <option key={d.id} value={d.id}>
                          {d.name}{" "}
                          {d.type
                            ? `(${d.type === "Faculty" ? "Khoa đào tạo" : d.type})`
                            : ""}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="grid-2-col">
                    <div className="form-group-admin">
                      <label>Vai trò hệ thống:</label>
                      <select
                        className="admin-input"
                        value={createForm.role}
                        onChange={(e) => setCreateForm({ ...createForm, role: e.target.value })}
                      >
                        <option value="Student">Sinh viên</option>
                        <option value="Lecturer">Giảng viên</option>
                        <option value="Employee">Nhân viên</option>
                        <option value="Manager">Quản lý đơn vị</option>
                        <option value="Admin">Quản trị viên</option>
                      </select>
                    </div>

                    <div className="form-group-admin">
                      <label>Mật khẩu khởi tạo:</label>
                      <input
                        type="text"
                        className="admin-input"
                        value={createForm.password}
                        onChange={(e) => setCreateForm({ ...createForm, password: e.target.value })}
                        placeholder="Mặc định: Huit@123"
                        minLength={6}
                      />
                    </div>
                  </div>
                </div>

                <div className="modal-footer">
                  <button type="button" className="btn-cancel" onClick={() => setCreateOpen(false)}>
                    Hủy bỏ
                  </button>
                  <button
                    type="submit"
                    className="btn-confirm-save flex items-center gap-1.5"
                    disabled={createSubmitting}
                  >
                    {createSubmitting ? (
                      "Đang tạo..."
                    ) : (
                      <>
                        <PlusIcon size={15} />
                        <span>Tạo tài khoản</span>
                      </>
                    )}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
