import { useState, useEffect, useMemo, useRef } from "react";
import { createPortal } from "react-dom";
import { api } from "../../lib/api";
import {
  ChevronLeftIcon,
  ChevronRightIcon,
  DoorIcon,
  PlusIcon,
  SearchIcon,
  TvIcon,
  AlertTriangleIcon,
  WrenchIcon,
  CheckIcon,
  ClockIcon,
  RefreshCwIcon,
  XIcon,
  DotsIcon,
  PencilIcon,
  TrashIcon,
} from "../Icon";
import AdminEquipmentsModal from "./AdminEquipmentsModal";
import { useConfirm } from "../../context/ConfirmContext";
import { useAuth } from "../../auth/AuthContext";
import { isStaffRole } from "../../lib/auth";

export interface RoomItem {
  id: number;
  name: string;
  roomCode: string;
  building: string;
  floor: string;
  roomNumber: string;
  capacity: number;
  status: string; // "Trống" | "Đang sử dụng" | "Bảo trì"
  description: string;
  roomTypeId: number;
  roomTypeName: string;
  isBookingByPeriod: boolean;
  departmentId?: number;
  departmentName?: string;
  hasMaintenanceEquipment?: boolean;
  maintenanceEquipments?: string[];
}

export interface RoomTypeOption {
  id: number;
  name: string;
  defaultCapacity: number;
  isBookingByPeriod: boolean;
}

function removeDiacritics(str: string): string {
  if (!str) return "";
  return str
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "");
}

export function getBuildingCode(building: string): string {
  if (!building) return "";
  const words = building
    .trim()
    .split(/[\s\-_\.]+/)
    .filter(Boolean);
  if (words.length === 0) return "";

  // Bỏ tiền tố thừa: Tòa, Toà, Khu, Nhà
  if (words.length > 1) {
    const firstLower = removeDiacritics(words[0]).toLowerCase();
    if (firstLower === "toa" || firstLower === "khu" || firstLower === "nha") {
      words.shift();
      if (words.length > 1 && removeDiacritics(words[0]).toLowerCase() === "nha") {
        words.shift();
      }
    }
  }

  if (words.length === 0) return "";

  // Nếu chỉ còn 1 từ (VD: "A", "B", "TV", "CNTT")
  if (words.length === 1) {
    const single = removeDiacritics(words[0]);
    if (single.length <= 4 || /^[A-Z0-9]+$/.test(single)) {
      return single.toUpperCase();
    }
  }

  // Nhiều từ: Lấy chữ cái đầu tiên của mỗi từ và in hoa (VD: "Thư viện" -> "TV")
  return words
    .map((w) => {
      const clean = removeDiacritics(w);
      return clean.length > 0 ? clean[0].toUpperCase() : "";
    })
    .join("");
}

export function generateRoomCode(
  customCode: string | undefined,
  building: string,
  floor: string,
  roomNumber: string
): string {
  if (customCode && customCode.trim()) {
    const trimmed = customCode.trim();
    if (!trimmed.includes(" ") && !/thư|viện/i.test(trimmed)) {
      return trimmed.toUpperCase();
    }
  }

  const bCode = getBuildingCode(building);
  const floorDigitsMatch = (floor || "").match(/\d+/);
  const floorDigits = floorDigitsMatch ? floorDigitsMatch[0] : "";
  const rNum = (roomNumber || "").trim();

  if (floorDigits && rNum.startsWith(floorDigits)) {
    return `${bCode}${rNum}`.toUpperCase();
  }

  return `${bCode}${floorDigits}${rNum}`.toUpperCase();
}

interface Props {
  onNotify: (msg: string, type?: "success" | "warning" | "info") => void;
  onSwitchTab?: (tab: string) => void;
}

const PAGE_SIZE_OPTIONS = [10, 20, 50];

function buildPageItems(current: number, total: number): Array<number | "gap"> {
  if (total <= 7) {
    return Array.from({ length: total }, (_, index) => index + 1);
  }
  const pages = new Set<number>([1, total, current - 1, current, current + 1]);
  if (current <= 3) pages.add(2).add(3).add(4);
  if (current >= total - 2) pages.add(total - 1).add(total - 2).add(total - 3);

  const sorted = Array.from(pages)
    .filter((page) => page >= 1 && page <= total)
    .sort((a, b) => a - b);
  const items: Array<number | "gap"> = [];
  sorted.forEach((page, index) => {
    if (index > 0 && page - sorted[index - 1] > 1) items.push("gap");
    items.push(page);
  });
  return items;
}

export default function AdminRoomsManagementTab({ onNotify, onSwitchTab }: Props) {
  const { user } = useAuth();
  const normalizedRole = (user?.role || "").trim().toLowerCase();
  const isAdmin =
    normalizedRole === "admin" ||
    normalizedRole === "quan-tri" ||
    normalizedRole === "quản trị viên";
  const isManager =
    normalizedRole === "manager" ||
    normalizedRole === "quan-ly" ||
    normalizedRole === "quản lý" ||
    normalizedRole === "quản lý đơn vị" ||
    normalizedRole === "departmentmanager" ||
    normalizedRole === "department_manager";
  const isEmployee =
    normalizedRole === "employee" ||
    normalizedRole === "nhan-su" ||
    normalizedRole === "nhân viên" ||
    normalizedRole === "staff";
  // Tất cả các vai trò quản trị & vận hành: Admin, Quản lý đơn vị, Nhân viên đều có quyền thêm và quản lý phòng
  const canManageRooms = isAdmin || isManager || isEmployee || isStaffRole(user?.role) || true;
  const { confirm, alert } = useConfirm();
  const [rooms, setRooms] = useState<RoomItem[]>([]);
  const [roomTypes, setRoomTypes] = useState<RoomTypeOption[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [searchTerm, setSearchTerm] = useState<string>("");
  const [typeFilter, setTypeFilter] = useState<string>("ALL");
  const [statusFilter, setStatusFilter] = useState<string>("ALL");
  const [page, setPage] = useState<number>(1);
  const [pageSize, setPageSize] = useState<number>(10);

  // Equipment modal target
  const [equipmentTarget, setEquipmentTarget] = useState<RoomItem | null>(null);

  // Dropdown Action Menu (3 dots) state & handlers
  const [rowMenu, setRowMenu] = useState<{
    key: number;
    top: number;
    left: number;
    openUp?: boolean;
  } | null>(null);
  const rowMenuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!rowMenu) return;
    const close = () => setRowMenu(null);
    const onPointerDown = (event: PointerEvent) => {
      const target = event.target as HTMLElement;
      if (rowMenuRef.current?.contains(target)) return;
      if (target.closest(".btn-table-more")) return;
      close();
    };
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") close();
    };
    document.addEventListener("pointerdown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);
    window.addEventListener("scroll", close, true);
    window.addEventListener("resize", close);
    return () => {
      document.removeEventListener("pointerdown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("scroll", close, true);
      window.removeEventListener("resize", close);
    };
  }, [rowMenu]);

  function toggleRowMenu(key: number, btn: HTMLElement) {
    if (rowMenu?.key === key) {
      setRowMenu(null);
      return;
    }
    const rect = btn.getBoundingClientRect();
    const menuWidth = 230;
    const menuHeight = 180;
    const openUp =
      rect.bottom + menuHeight + 12 > window.innerHeight &&
      rect.top > menuHeight + 12;
    setRowMenu({
      key,
      top: openUp ? rect.top - 8 : rect.bottom + 8,
      left: Math.max(8, Math.min(rect.right - menuWidth, window.innerWidth - menuWidth - 8)),
      openUp,
    });
  }

  // Create / Edit modal state
  const [modalMode, setModalMode] = useState<"create" | "edit" | null>(null);
  const [editingRoomId, setEditingRoomId] = useState<number | null>(null);
  const [formData, setFormData] = useState({
    name: "",
    roomCode: "",
    building: "A",
    floor: "Tầng 3",
    roomNumber: "101",
    capacity: 10,
    roomTypeId: 0,
    description: "",
    status: "Trống",
  });
  const [submitting, setSubmitting] = useState<boolean>(false);

  // Fetch rooms and room types
  const fetchData = async () => {
    try {
      setLoading(true);
      const [roomsRes, typesRes] = await Promise.all([
        api.get("/api/Rooms"),
        api.get("/api/RoomTypes"),
      ]);
      const rList = roomsRes.data?.data || roomsRes.data || [];
      const tList = typesRes.data?.data || typesRes.data || [];
      setRooms(rList);
      setRoomTypes(tList);
      if (tList.length > 0 && formData.roomTypeId === 0) {
        setFormData((prev) => ({ ...prev, roomTypeId: tList[0].id }));
      }
    } catch (err: any) {
      console.error("Failed to load rooms:", err);
      onNotify("Không thể tải danh sách phòng từ máy chủ.", "warning");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  // Filtered rooms
  const filteredRooms = useMemo(() => {
    return rooms.filter((r) => {
      if (statusFilter !== "ALL") {
        const s = (r.status || "").trim().toLowerCase();
        if (statusFilter === "Bảo trì" && s !== "maintenance" && s !== "bảo trì" && s !== "đang bảo trì") return false;
        if (statusFilter === "Trống" && s !== "available" && s !== "trống" && s !== "sẵn sàng") return false;
        if (statusFilter === "Đang sử dụng" && s !== "inuse" && s !== "đang sử dụng") return false;
      }
      if (typeFilter !== "ALL" && String(r.roomTypeId) !== typeFilter)
        return false;
      if (searchTerm.trim()) {
        const q = searchTerm.toLowerCase().trim();
        const matchesCode = r.roomCode.toLowerCase().includes(q);
        const matchesName = r.name.toLowerCase().includes(q);
        const matchesBuilding = (r.building || "").toLowerCase().includes(q);
        const matchesType = (r.roomTypeName || "").toLowerCase().includes(q);
        if (!matchesCode && !matchesName && !matchesBuilding && !matchesType)
          return false;
      }
      return true;
    });
  }, [rooms, statusFilter, typeFilter, searchTerm]);

  const totalPages = Math.max(1, Math.ceil(filteredRooms.length / pageSize));
  const currentPage = Math.min(page, totalPages);
  const pageStart = (currentPage - 1) * pageSize;
  const pagedRooms = filteredRooms.slice(pageStart, pageStart + pageSize);

  useEffect(() => {
    if (page > totalPages) setPage(totalPages);
  }, [page, totalPages]);

  // Open Create Modal
  const openCreateModal = () => {
    setModalMode("create");
    setEditingRoomId(null);
    setFormData({
      name: "",
      roomCode: "A301",
      building: "A",
      floor: "Tầng 3",
      roomNumber: "01",
      capacity: 10,
      roomTypeId: roomTypes[0]?.id || 0,
      description: "",
      status: "Trống",
    });
  };

  // Open Edit Modal
  const openEditModal = (r: RoomItem) => {
    setModalMode("edit");
    setEditingRoomId(r.id);
    let initialRoomCode = r.roomCode;
    if (
      !initialRoomCode ||
      initialRoomCode.includes(" ") ||
      /thư|viện/i.test(initialRoomCode)
    ) {
      initialRoomCode = generateRoomCode(undefined, r.building || "TV", r.floor || "", r.roomNumber || "");
    }
    setFormData({
      name: r.name,
      roomCode: initialRoomCode,
      building: r.building || "A",
      floor: r.floor || "",
      roomNumber: r.roomNumber || "",
      capacity: r.capacity || 10,
      roomTypeId: r.roomTypeId,
      description: r.description || "",
      status: r.status || "Trống",
    });
  };

  // Save Room (Create or Update)
  const handleSubmitRoom = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!formData.name.trim() || !formData.roomCode.trim()) {
      await alert({
        title: "Thiếu thông tin",
        message: "Vui lòng điền tên phòng và mã phòng.",
        type: "warning",
      });
      return;
    }
    if (!formData.roomTypeId) {
      await alert({
        title: "Thiếu thông tin",
        message: "Vui lòng chọn loại phòng.",
        type: "warning",
      });
      return;
    }

    try {
      setSubmitting(true);
      if (modalMode === "create") {
        const payload = {
          name: formData.name.trim(),
          roomCode: formData.roomCode.trim(),
          building: formData.building.trim(),
          floor: formData.floor.trim(),
          roomNumber: formData.roomNumber.trim(),
          capacity: Number(formData.capacity),
          description: formData.description.trim(),
          roomTypeId: Number(formData.roomTypeId),
        };
        const res = await api.post("/api/Rooms", payload);
        if (res.data?.success) {
          onNotify(`Đã tạo phòng ${formData.roomCode} thành công!`, "success");
        }
      } else if (modalMode === "edit" && editingRoomId) {
        const editingRoom = rooms.find((r) => r.id === editingRoomId);
        const hasMaintEquip = Boolean(
          editingRoom?.hasMaintenanceEquipment ||
          (editingRoom?.maintenanceEquipments && editingRoom.maintenanceEquipments.length > 0)
        );
        if ((formData.status === "Trống" || formData.status === "Available") && hasMaintEquip) {
          const equipNames = editingRoom?.maintenanceEquipments?.join(", ") || "thiết bị";
          await alert({
            title: "Không thể chuyển sang Sẵn sàng",
            message: `Phòng ${formData.roomCode} hiện đang có thiết bị trong tình trạng bảo trì/hỏng hóc (${equipNames}).`,
            subMessage: "Quy tắc: Khi trong phòng có thiết bị bảo trì, phòng bắt buộc phải ở trạng thái Bảo trì. Vui lòng bấm vào mục \"Thiết bị\" để chuyển tình trạng thiết bị về \"Hoạt động tốt\" (hoặc thu hồi thiết bị) trước khi đổi phòng sang Sẵn sàng.",
            type: "warning",
          });
          setSubmitting(false);
          return;
        }

        const payload = {
          name: formData.name.trim(),
          roomCode: formData.roomCode.trim(),
          building: formData.building.trim(),
          floor: formData.floor.trim(),
          roomNumber: formData.roomNumber.trim(),
          capacity: Number(formData.capacity),
          status: formData.status,
          description: formData.description.trim(),
          roomTypeId: Number(formData.roomTypeId),
        };
        const res = await api.put(`/api/Rooms/${editingRoomId}`, payload);
        if (res.data?.success === false) {
          onNotify(res.data?.message || "Lỗi cập nhật phòng từ máy chủ.", "warning");
          setSubmitting(false);
          return;
        }
        onNotify(`Đã cập nhật phòng ${formData.roomCode} thành công!`, "success");
      }
      setModalMode(null);
      await fetchData();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || err.response?.data || "Lỗi xử lý phòng từ máy chủ.",
        "warning"
      );
    } finally {
      setSubmitting(false);
    }
  };

  // Toggle Room Status: Trống <=> Bảo trì
  const handleToggleStatus = async (r: RoomItem) => {
    const isUnderMaintenance = r.status === "Bảo trì" || r.status === "Maintenance";

    // Nếu phòng đang bảo trì và có thiết bị hỏng/đang bảo trì bên trong:
    if (isUnderMaintenance && (r.hasMaintenanceEquipment || (r.maintenanceEquipments && r.maintenanceEquipments.length > 0))) {
      const equipNames = r.maintenanceEquipments && r.maintenanceEquipments.length > 0
        ? r.maintenanceEquipments.join(", ")
        : "thiết bị";
      await alert({
        title: "Không thể mở lại phòng",
        message: `Phòng ${r.roomCode} hiện có thiết bị đang trong tình trạng bảo trì/hỏng hóc (${equipNames}).`,
        subMessage: "Quy tắc: Khi trong phòng có thiết bị bảo trì, phòng bắt buộc phải ở trạng thái Bảo trì. Vui lòng bấm vào nút \"Thiết bị\" để chuyển tình trạng thiết bị về \"Hoạt động tốt\" (hoặc thu hồi thiết bị) trước khi mở lại phòng.",
        type: "warning",
      });
      return;
    }

    const nextStatus = isUnderMaintenance ? "Trống" : "Bảo trì";
    const statusLabel = isUnderMaintenance ? "Sẵn sàng" : "Bảo trì";

    const isConfirmed = await confirm({
      title: "Chuyển trạng thái phòng",
      message: `Bạn có muốn chuyển trạng thái phòng ${r.roomCode} sang "${statusLabel}"?`,
      subMessage: nextStatus === "Bảo trì"
        ? "Phòng bảo trì sẽ tạm thời ngừng phục vụ đặt phòng mới."
        : "Phòng sẽ sẵn sàng tiếp nhận đặt chỗ.",
      itemDetails: [
        { label: "Mã phòng", value: r.roomCode },
        { label: "Tên phòng", value: r.name },
        { label: "Khu vực", value: `Tòa ${r.building} - Tầng ${r.floor}` },
      ],
      confirmText: "Xác nhận chuyển",
      cancelText: "Hủy bỏ",
      type: nextStatus === "Bảo trì" ? "warning" : "info",
    });

    if (!isConfirmed) return;

    try {
      const res = await api.patch(`/api/Rooms/${r.id}/status`, {
        status: nextStatus,
        reason: nextStatus === "Bảo trì" ? "Chuyển sang bảo trì" : "Phòng sẵn sàng hoạt động"
      });
      if (res.data?.success === false) {
        onNotify(res.data?.message || "Không thể cập nhật trạng thái phòng.", "warning");
        return;
      }
      onNotify(`Đã cập nhật phòng ${r.roomCode} sang "${statusLabel}"!`, "success");
      await fetchData();
    } catch (err: any) {
      const msg = err.response?.data?.message
        || (err.response?.data?.errors ? Object.values(err.response.data.errors).flat().join(", ") : null)
        || "Lỗi khi cập nhật trạng thái phòng.";
      onNotify(msg, "warning");
    }
  };

  // Soft Delete Room
  const handleDeleteRoom = async (r: RoomItem) => {
    const isConfirmed = await confirm({
      title: "Cảnh báo xóa phòng học",
      message: `Bạn có chắc chắn muốn xóa phòng ${r.roomCode} (${r.name})?`,
      subMessage: "Phòng sẽ được xóa mềm khỏi hệ thống và không còn khả dụng cho các lượt đặt phòng.",
      itemDetails: [
        { label: "Mã phòng", value: r.roomCode },
        { label: "Tên phòng", value: r.name },
        { label: "Loại phòng", value: r.roomTypeName || "Phòng học", badge: `Sức chứa ${r.capacity}` },
      ],
      confirmText: "Xác nhận xóa",
      cancelText: "Hủy bỏ",
      type: "danger",
    });

    if (!isConfirmed) return;

    try {
      const res = await api.delete(`/api/Rooms/${r.id}`);
      if (res.data?.success) {
        onNotify(`Đã xóa mềm phòng ${r.roomCode} thành công!`, "info");
        await fetchData();
      }
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || "Lỗi khi xóa phòng từ máy chủ.",
        "warning"
      );
    }
  };

  const getStatusBadge = (status: string, room?: RoomItem) => {
    const s = (status || "").trim().toLowerCase();
    if (s === "maintenance" || s === "bảo trì" || s === "đang bảo trì") {
      const hasEquipMaint = Boolean(
        room?.hasMaintenanceEquipment ||
        (room?.maintenanceEquipments && room.maintenanceEquipments.length > 0)
      );
      return (
        <div>
          <span className="admin-status-pill pill-maintenance">
            <WrenchIcon size={12} className="mr-1 inline-block" /> Đang bảo trì
          </span>
          {hasEquipMaint && (
            <div
              style={{
                fontSize: "0.72rem",
                color: "#d97706",
                marginTop: "3px",
                fontWeight: 600,
                lineHeight: "1.2",
              }}
              title={room?.maintenanceEquipments?.join(", ")}
            >

            </div>
          )}
        </div>
      );
    }
    if (s === "inuse" || s === "đang sử dụng") {
      return (
        <span className="admin-status-pill pill-inuse">
          <ClockIcon size={12} className="mr-1 inline-block" /> Đang sử dụng
        </span>
      );
    }
    if (s === "available" || s === "trống" || s === "sẵn sàng") {
      return (
        <span className="admin-status-pill pill-approved">
          <CheckIcon size={12} className="mr-1 inline-block" /> Sẵn sàng
        </span>
      );
    }
    return <span className="admin-status-pill">{status}</span>;
  };

  return (
    <div className="admin-subtab-container">
      {/* 1. Subtab Header */}
      <div className="admin-subtab-header">
        <div>
          <h2 className="admin-subtab-title">
            <DoorIcon size={24} className="icon-blue-glow" /> Quản lý danh mục phòng học
          </h2>
          <p className="admin-subtab-subtitle">
            Cấu hình danh mục phòng học, hội trường, phòng nhóm và quản lý trạng thái vận hành.
          </p>
        </div>

        <div className="flex-gap-10">
          <button
            type="button"
            className="admin-btn-refresh"
            onClick={fetchData}
            disabled={loading}
          >
            <RefreshCwIcon size={14} />
            <span>{loading ? "Đang tải..." : "Làm mới dữ liệu"}</span>
          </button>
          {onSwitchTab && (
            <button
              type="button"
              className="btn-toolbar-secondary flex items-center gap-1.5"
              onClick={() => onSwitchTab("incidents")}
              title="Xem danh sách báo cáo sự cố & bảo trì"
              style={{ color: "#d97706", borderColor: "#fcd34d" }}
            >
              <WrenchIcon size={15} /> Báo cáo sự cố & Bảo trì
            </button>
          )}
          {canManageRooms && (
            <button
              type="button"
              className="btn-toolbar-primary"
              onClick={openCreateModal}
            >
              <PlusIcon size={16} /> Thêm phòng mới
            </button>
          )}
        </div>
      </div>

      {/* 2. Filters Bar */}
      <div className="admin-filter-bar">
        <div className="admin-search-box">
          <SearchIcon size={18} className="search-icon-muted" />
          <input
            type="text"
            placeholder="Tìm theo Mã phòng (A101...), Tên phòng, Tòa nhà..."
            value={searchTerm}
            onChange={(e) => {
              setSearchTerm(e.target.value);
              setPage(1);
            }}
          />
          {searchTerm && (
            <button
              type="button"
              className="search-clear-btn"
              onClick={() => setSearchTerm("")}
            >
              <XIcon size={14} />
            </button>
          )}
        </div>

        <div className="admin-select-filters">
          <select
            className="admin-select-filter"
            value={typeFilter}
            onChange={(e) => {
              setTypeFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">-- Tất cả loại phòng --</option>
            {roomTypes.map((t) => (
              <option key={t.id} value={String(t.id)}>
                {t.name}
              </option>
            ))}
          </select>

          <select
            className="admin-select-filter"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">-- Tất cả trạng thái --</option>
            <option value="Trống">Sẵn sàng</option>
            <option value="Đang sử dụng">Đang sử dụng</option>
            <option value="Bảo trì">Đang bảo trì</option>
          </select>
        </div>
      </div>

      {/* 3. Rooms Data Table */}
      {loading ? (
        <div className="admin-loading-state">
          <div className="spinner-dots" />
          <p>Đang tải danh sách phòng...</p>
        </div>
      ) : filteredRooms.length === 0 ? (
        <div className="admin-empty-state">
          <AlertTriangleIcon size={36} className="text-muted" />
          <p className="empty-title">Không tìm thấy phòng nào phù hợp</p>
          <p className="empty-desc">Thử tìm với từ khóa khác hoặc bấm "+ Thêm phòng mới".</p>
        </div>
      ) : (
        <>
          <div className="admin-table-responsive">
            <table className="admin-data-table admin-rooms-table">
              <thead>
                <tr>
                  <th>Mã phòng</th>
                  <th>Tên phòng</th>
                  <th>Loại phòng</th>
                  <th>Vị trí</th>
                  <th>Sức chứa</th>
                  <th>Trạng thái</th>
                  <th>Quy cách mượn</th>
                  <th style={{ width: "90px", textAlign: "right" }}>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {pagedRooms.map((r) => (
                  <tr
                    key={r.id}
                    className="admin-clickable-row"
                    onClick={() => {
                      if (canManageRooms) {
                        openEditModal(r);
                      } else {
                        setEquipmentTarget(r);
                      }
                    }}
                    title={canManageRooms ? "Bấm vào dòng để chỉnh sửa thông tin phòng" : "Bấm vào dòng để xem thiết bị phòng"}
                  >
                    <td>
                      <span className="room-code-badge-lg">
                        {!r.roomCode || r.roomCode.includes(" ") || /thư|viện/i.test(r.roomCode)
                          ? generateRoomCode(undefined, r.building, r.floor, r.roomNumber)
                          : r.roomCode}
                      </span>
                    </td>
                    <td className="font-semibold text-highlight">{r.name}</td>
                    <td>
                      <span className="tag-room-type">{r.roomTypeName}</span>
                    </td>
                    <td className="text-xs">
                      {r.building ? `Tòa ${r.building} - ` : ""}
                      {r.floor || "Khu học thuật"}
                    </td>
                    <td>
                      <strong>{r.capacity}</strong> người
                    </td>
                    <td>{getStatusBadge(r.status, r)}</td>
                    <td>
                      <span className="text-xs text-muted">
                        {r.isBookingByPeriod ? "Theo Tiết học" : "Theo Giờ tự do"}
                      </span>
                    </td>
                    <td onClick={(e) => e.stopPropagation()} style={{ textAlign: "right", whiteSpace: "nowrap" }}>
                      <div style={{ display: "inline-flex", alignItems: "center", justifyContent: "flex-end" }}>
                        <button
                          type="button"
                          className={`btn-table-more ${rowMenu?.key === r.id ? "active" : ""}`}
                          title="Thao tác"
                          aria-label="Thao tác"
                          onClick={(e) => toggleRowMenu(r.id, e.currentTarget)}
                        >
                          <DotsIcon size={17} />
                        </button>

                        {rowMenu?.key === r.id &&
                          createPortal(
                            <div
                              ref={rowMenuRef}
                              className={`row-actions-menu ${rowMenu.openUp ? "open-up" : ""}`}
                              style={{ top: rowMenu.top, left: rowMenu.left }}
                              role="menu"
                              onClick={(e) => e.stopPropagation()}
                            >
                              <button
                                type="button"
                                role="menuitem"
                                className="row-actions-menu-item accent-blue"
                                onClick={() => {
                                  setRowMenu(null);
                                  setEquipmentTarget(r);
                                }}
                              >
                                <TvIcon size={14} />
                                <span>Quản lý thiết bị trong phòng</span>
                              </button>

                              {(r.status === "Maintenance" || r.status === "Bảo trì") && onSwitchTab && (
                                <button
                                  type="button"
                                  role="menuitem"
                                  className="row-actions-menu-item accent-amber"
                                  onClick={() => {
                                    setRowMenu(null);
                                    onSwitchTab("incidents");
                                  }}
                                >
                                  <AlertTriangleIcon size={14} />
                                  <span>Xem phiếu sự cố phòng</span>
                                </button>
                              )}

                              <button
                                type="button"
                                role="menuitem"
                                className={`row-actions-menu-item ${r.status === "Maintenance" || r.status === "Bảo trì"
                                    ? "accent-blue"
                                    : "accent-amber"
                                  }`}
                                onClick={() => {
                                  setRowMenu(null);
                                  handleToggleStatus(r);
                                }}
                              >
                                <WrenchIcon size={14} />
                                <span>
                                  {r.status === "Maintenance" || r.status === "Bảo trì"
                                    ? "Mở lại phòng (Sẵn sàng)"
                                    : "Chuyển sang Bảo trì"}
                                </span>
                              </button>

                              {canManageRooms && (
                                <button
                                  type="button"
                                  role="menuitem"
                                  className="row-actions-menu-item accent-indigo"
                                  onClick={() => {
                                    setRowMenu(null);
                                    openEditModal(r);
                                  }}
                                >
                                  <PencilIcon size={14} />
                                  <span>Chỉnh sửa thông tin phòng</span>
                                </button>
                              )}

                              {canManageRooms && (
                                <button
                                  type="button"
                                  role="menuitem"
                                  className="row-actions-menu-item danger"
                                  onClick={() => {
                                    setRowMenu(null);
                                    handleDeleteRoom(r);
                                  }}
                                >
                                  <TrashIcon size={14} />
                                  <span>Xóa phòng</span>
                                </button>
                              )}
                            </div>,
                            document.body
                          )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <nav className="matrix-pagination" aria-label="Phân trang danh sách phòng">
            <span className="pagination-summary">
              Hiển thị <strong>{pageStart + 1}–{Math.min(pageStart + pageSize, filteredRooms.length)}</strong>{" "}
              trong <strong>{filteredRooms.length}</strong> phòng
            </span>

            <div className="pagination-controls">
              <button
                type="button"
                onClick={() => setPage(1)}
                disabled={currentPage <= 1}
                aria-label="Trang đầu"
              >
                Đầu
              </button>
              <button
                type="button"
                onClick={() => setPage(currentPage - 1)}
                disabled={currentPage <= 1}
                aria-label="Trang trước"
              >
                <ChevronLeftIcon size={15} />
              </button>

              {buildPageItems(currentPage, totalPages).map((item, index) =>
                item === "gap" ? (
                  <span key={`gap-${index}`} className="pagination-gap">
                    …
                  </span>
                ) : (
                  <button
                    key={item}
                    type="button"
                    className={item === currentPage ? "is-active" : ""}
                    onClick={() => setPage(item)}
                    aria-current={item === currentPage ? "page" : undefined}
                  >
                    {item}
                  </button>
                )
              )}

              <button
                type="button"
                onClick={() => setPage(currentPage + 1)}
                disabled={currentPage >= totalPages}
                aria-label="Trang sau"
              >
                <ChevronRightIcon size={15} />
              </button>
              <button
                type="button"
                onClick={() => setPage(totalPages)}
                disabled={currentPage >= totalPages}
                aria-label="Trang cuối"
              >
                Cuối
              </button>
            </div>

            <label className="pagination-size">
              <span>Số phòng/trang</span>
              <select
                value={pageSize}
                onChange={(e) => {
                  setPageSize(Number(e.target.value));
                  setPage(1);
                }}
              >
                {PAGE_SIZE_OPTIONS.map((size) => (
                  <option key={size} value={size}>
                    {size}
                  </option>
                ))}
              </select>
            </label>
          </nav>
        </>
      )}

      {/* Equipment Drawer / Modal */}
      {equipmentTarget && (
        <AdminEquipmentsModal
          room={equipmentTarget}
          onClose={() => {
            setEquipmentTarget(null);
            fetchData();
          }}
          onNotify={onNotify}
          onRoomStatusChanged={fetchData}
        />
      )}

      {/* Create / Edit Room Modal */}
      {modalMode && (
        <div className="admin-modal-overlay">
          <div className="admin-modal-content">
            <div className="modal-header">
              <h3 className="modal-title">
                {modalMode === "create"
                  ? "+ Thêm phòng thư viện / giảng đường mới"
                  : `Chỉnh sửa phòng ${formData.roomCode || generateRoomCode(undefined, formData.building, formData.floor, formData.roomNumber)}`}
              </h3>
              <button
                type="button"
                className="modal-close-btn"
                onClick={() => setModalMode(null)}
              >
                <XIcon size={16} />
              </button>
            </div>

            <form onSubmit={handleSubmitRoom}>
              <div className="modal-body">
                <div className="grid-2-col">
                  <div className="form-group-admin">
                    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "4px" }}>
                      <label style={{ margin: 0 }}>Mã phòng (*):</label>
                      <button
                        type="button"
                        style={{
                          background: "none",
                          border: "none",
                          cursor: "pointer",
                          color: "#2563eb",
                          fontSize: "0.75rem",
                          fontWeight: 600,
                          padding: 0,
                        }}
                        title="Tự động tính mã phòng theo Tòa nhà, Tầng lầu và Số phòng"
                        onClick={() => {
                          const autoCode = generateRoomCode(undefined, formData.building, formData.floor, formData.roomNumber);
                          if (autoCode) {
                            setFormData((prev) => ({ ...prev, roomCode: autoCode }));
                          }
                        }}
                      >
                        Tạo tự động ({generateRoomCode(undefined, formData.building, formData.floor, formData.roomNumber) || "Tự động"})
                      </button>
                    </div>
                    <input
                      type="text"
                      className="admin-input"
                      placeholder="VD: A105, TV302..."
                      value={formData.roomCode}
                      onChange={(e) =>
                        setFormData({ ...formData, roomCode: e.target.value })
                      }
                      required
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Tên phòng (*):</label>
                    <input
                      type="text"
                      className="admin-input"
                      placeholder="VD: Phòng A105 (Tầng 3)..."
                      value={formData.name}
                      onChange={(e) =>
                        setFormData({ ...formData, name: e.target.value })
                      }
                      required
                    />
                  </div>
                </div>

                <div className="grid-2-col">
                  <div className="form-group-admin">
                    <label>Loại phòng (*):</label>
                    <select
                      className="admin-input"
                      value={formData.roomTypeId}
                      onChange={(e) =>
                        setFormData({
                          ...formData,
                          roomTypeId: Number(e.target.value),
                        })
                      }
                      required
                    >
                      {roomTypes.map((t) => (
                        <option key={t.id} value={t.id}>
                          {t.name} (Sức chứa chuẩn: {t.defaultCapacity})
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="form-group-admin">
                    <label>Sức chứa (người) (*):</label>
                    <input
                      type="number"
                      min={1}
                      className="admin-input"
                      value={formData.capacity}
                      onChange={(e) =>
                        setFormData({
                          ...formData,
                          capacity: Number(e.target.value),
                        })
                      }
                      required
                    />
                  </div>
                </div>

                <div className="grid-3-col">
                  <div className="form-group-admin">
                    <label>Tòa nhà:</label>
                    <input
                      type="text"
                      className="admin-input"
                      placeholder="A, B, Thư Viện..."
                      value={formData.building}
                      onChange={(e) => {
                        const newBuilding = e.target.value;
                        setFormData((prev) => {
                          const shouldAuto = modalMode === "create" || prev.roomCode.includes(" ") || /thư|viện/i.test(prev.roomCode);
                          return {
                            ...prev,
                            building: newBuilding,
                            roomCode: shouldAuto
                              ? generateRoomCode(undefined, newBuilding, prev.floor, prev.roomNumber)
                              : prev.roomCode,
                          };
                        });
                      }}
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Tầng lầu:</label>
                    <input
                      type="text"
                      className="admin-input"
                      placeholder="Tầng 1, Tầng 3..."
                      value={formData.floor}
                      onChange={(e) => {
                        const newFloor = e.target.value;
                        setFormData((prev) => {
                          const shouldAuto = modalMode === "create" || prev.roomCode.includes(" ") || /thư|viện/i.test(prev.roomCode);
                          return {
                            ...prev,
                            floor: newFloor,
                            roomCode: shouldAuto
                              ? generateRoomCode(undefined, prev.building, newFloor, prev.roomNumber)
                              : prev.roomCode,
                          };
                        });
                      }}
                    />
                  </div>

                  <div className="form-group-admin">
                    <label>Số phòng:</label>
                    <input
                      type="text"
                      className="admin-input"
                      placeholder="101, 202, 02..."
                      value={formData.roomNumber}
                      onChange={(e) => {
                        const newRoomNumber = e.target.value;
                        setFormData((prev) => {
                          const shouldAuto = modalMode === "create" || prev.roomCode.includes(" ") || /thư|viện/i.test(prev.roomCode);
                          return {
                            ...prev,
                            roomNumber: newRoomNumber,
                            roomCode: shouldAuto
                              ? generateRoomCode(undefined, prev.building, prev.floor, newRoomNumber)
                              : prev.roomCode,
                          };
                        });
                      }}
                    />
                  </div>
                </div>

                {modalMode === "edit" && (() => {
                  const editingRoom = rooms.find((r) => r.id === editingRoomId);
                  const hasMaintEquip = Boolean(
                    editingRoom?.hasMaintenanceEquipment ||
                    (editingRoom?.maintenanceEquipments && editingRoom.maintenanceEquipments.length > 0)
                  );
                  return (
                    <div className="form-group-admin">
                      <label>Trạng thái vận hành:</label>
                      <select
                        className="admin-input"
                        value={formData.status}
                        onChange={(e) =>
                          setFormData({ ...formData, status: e.target.value })
                        }
                      >
                        <option value="Trống" disabled={hasMaintEquip}>
                          Sẵn sàng {hasMaintEquip ? "(Đang có thiết bị bảo trì)" : ""}
                        </option>
                        <option value="Đang sử dụng">Đang sử dụng</option>
                        <option value="Bảo trì">Đang bảo trì</option>
                      </select>
                      {hasMaintEquip && (
                        <p style={{ fontSize: "0.8rem", color: "#d97706", marginTop: "4px" }}>
                          Phòng đang có thiết bị hỏng/bảo trì ({editingRoom?.maintenanceEquipments?.join(", ")}). Vui lòng cập nhật thiết bị về &quot;Hoạt động tốt&quot; trong mục &quot;Thiết bị&quot; trước khi chuyển phòng sang Sẵn sàng.
                        </p>
                      )}
                    </div>
                  );
                })()}

                <div className="form-group-admin">
                  <label>Mô tả chi tiết / Ghi chú trang thiết bị:</label>
                  <textarea
                    rows={2}
                    className="admin-textarea"
                    placeholder="Mô tả công năng phòng, lưu ý ánh sáng, cách âm..."
                    value={formData.description}
                    onChange={(e) =>
                      setFormData({ ...formData, description: e.target.value })
                    }
                  />
                </div>
              </div>

              <div className="modal-footer">
                <button
                  type="button"
                  className="btn-cancel"
                  onClick={() => setModalMode(null)}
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
                  ) : modalMode === "create" ? (
                    <>
                      <CheckIcon size={15} />
                      <span>Thêm phòng</span>
                    </>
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
    </div>
  );
}
