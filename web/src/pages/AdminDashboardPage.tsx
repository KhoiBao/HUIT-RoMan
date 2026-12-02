import { useState, useEffect, useMemo, useCallback, type FormEvent } from "react";
import { api } from "../lib/api";
import { useAuth } from "../auth/AuthContext";
import { formatRole } from "../lib/auth";
import { useConfirm } from "../context/ConfirmContext";
import AdminBookingApprovalTab from "../components/admin/AdminBookingApprovalTab";
import AdminRoomsManagementTab from "../components/admin/AdminRoomsManagementTab";
import AdminEquipmentsManagementTab from "../components/admin/AdminEquipmentsManagementTab";
import AdminRoomTypesTab from "../components/admin/AdminRoomTypesTab";
import AdminWorkingHoursTab from "../components/admin/AdminWorkingHoursTab";
import AdminDepartmentsTab from "../components/admin/AdminDepartmentsTab";
import AdminEmployeesTab from "../components/admin/AdminEmployeesTab";
import AdminUsersTab from "../components/admin/AdminUsersTab";
import AdminUsageSessionsTab from "../components/admin/AdminUsageSessionsTab";
import AdminViolationsTab from "../components/admin/AdminViolationsTab";
import AdminShiftsTab from "../components/admin/AdminShiftsTab";
import AdminReportsTab from "../components/admin/AdminReportsTab";
import AdminChatTab from "../components/admin/AdminChatTab";
import AdminIncidentsTab from "../components/admin/AdminIncidentsTab";
import AdminGlobalSearchModal from "../components/admin/AdminGlobalSearchModal";
import NotificationCenter from "../components/NotificationCenter";
import SchedulePage from "./SchedulePage";
import { TimeSelect24h } from "../components/common/TimeSelect24h";
import {
  fetchPeriodsApi,
  formatPeriodLabel,
  type Period,
} from "../lib/schedule";
import {
  fetchAvailableRoomsApi,
  groupPeriodsByRoomType,
} from "../lib/booking";
import { getIncidentStats } from "../lib/incidents";

import {
  ClockIcon,
  DoorIcon,
  CheckCircleIcon,
  AlertTriangleIcon,
  BellRingIcon,
  ShieldCheckIcon,
  ClipboardListIcon,
  TvIcon,
  PlusIcon,
  SearchIcon,
  TagIcon,
  BriefcaseIcon,
  GraduationCapIcon,
  BankIcon,
  CalendarIcon,
  XIcon,
  ChatIcon,
  GridIcon,
  SunIcon,
  MoonIcon,
  SidebarIcon,
  LogOutIcon,
  WrenchIcon,
} from "../components/Icon";

export type AdminTabType =
  | "overview"
  | "approvals"
  | "sessions"
  | "violations"
  | "shifts"
  | "reports"
  | "chat"
  | "rooms"
  | "incidents"
  | "equipments"
  | "roomTypes"
  | "workingHours"
  | "departments"
  | "employees"
  | "users"
  | "timeline";

export interface SystemUserOption {
  id: number;
  userName: string;
  cardCode?: string;
  fullName: string;
  email: string;
  phoneNumber?: string;
  departmentName?: string;
  role: string;
}

export interface DbRoomOption {
  id: number;
  roomCode: string;
  name: string;
  capacity: number;
  status: string;
  roomTypeId?: number;
  roomTypeName?: string;
  isBookingByPeriod?: boolean;
  departmentId?: number;
  departmentName?: string;
  description?: string;
}

export default function AdminDashboardPage() {
  const { user, logout } = useAuth();
  const { alert: confirmAlert } = useConfirm();
  const isAdmin = user?.role === "Admin" || user?.role === "quan-tri" || user?.role === "Quản trị viên";
  const normalizedUserRole = (user?.role || "").trim().toLowerCase();
  const isManager = normalizedUserRole === "manager" || normalizedUserRole === "quan-ly" || normalizedUserRole === "quản lý" || normalizedUserRole === "quản lý đơn vị" || normalizedUserRole === "departmentmanager";
  // Navigation active tab: overview | approvals | rooms | roomTypes | departments | employees | users | timeline
  const [activeTab, setActiveTab] = useState<AdminTabType>("overview");
  const [sidebarCollapsed, setSidebarCollapsed] = useState<boolean>(false);
  const [isDarkMode, setIsDarkMode] = useState<boolean>(() => {
    try {
      return localStorage.getItem("roman-admin-theme") === "dark";
    } catch {
      return false;
    }
  });
  const [isNarrow, setIsNarrow] = useState<boolean>(() =>
    typeof window !== "undefined"
      ? window.matchMedia("(max-width: 1024px)").matches
      : false
  );
  const [isMobileNavOpen, setIsMobileNavOpen] = useState<boolean>(false);

  useEffect(() => {
    try {
      localStorage.setItem("roman-admin-theme", isDarkMode ? "dark" : "light");
    } catch {
      // storage bị chặn thì bỏ qua, theme vẫn đổi trong phiên
    }
  }, [isDarkMode]);

  useEffect(() => {
    const mq = window.matchMedia("(max-width: 1024px)");
    const handleChange = (event: MediaQueryListEvent) => {
      setIsNarrow(event.matches);
      if (!event.matches) setIsMobileNavOpen(false);
    };
    mq.addEventListener("change", handleChange);
    return () => mq.removeEventListener("change", handleChange);
  }, []);

  // Trên mobile sidebar luôn mở rộng trong drawer, không dùng trạng thái thu gọn
  const isSidebarCompact = sidebarCollapsed && !isNarrow;


  const [pendingCount, setPendingCount] = useState<number>(0);
  const [approvalRefreshKey, setApprovalRefreshKey] = useState<number>(0);

  // Real-time live ticking clock (e.g. 09:14:22)
  const [liveClock, setLiveClock] = useState<string>("09:14:22");

  useEffect(() => {
    const updateTime = () => {
      const d = new Date();
      const hh = String(d.getHours()).padStart(2, "0");
      const mm = String(d.getMinutes()).padStart(2, "0");
      const ss = String(d.getSeconds()).padStart(2, "0");
      setLiveClock(`${hh}:${mm}:${ss}`);
    };
    updateTime();
    const interval = setInterval(updateTime, 1000);
    return () => clearInterval(interval);
  }, []);

  // System bookings state for instant real-time room conflict checking
  const [systemBookings, setSystemBookings] = useState<any[]>([]);

  // Fetch pending bookings count and system bookings for slot conflict checking
  const fetchPending = useCallback(async () => {
    try {
      const res = await api.get("/api/Bookings");
      const list = res.data?.data || res.data?.Data || res.data || [];
      if (Array.isArray(list)) {
        setSystemBookings(list);
        const count = list.filter((b: any) => (b.status ?? b.Status) === "Chờ duyệt").length;
        setPendingCount(count);
      }
    } catch {
      // ignore
    }
  }, []);

  useEffect(() => {
    fetchPending();
    const poll = setInterval(fetchPending, 15000);
    return () => clearInterval(poll);
  }, [fetchPending]);

  // Toast notification state
  const [toastMsg, setToastMsg] = useState<{
    text: string;
    type?: "success" | "warning" | "info";
  } | null>(null);

  const showToast = useCallback((
    text: string,
    type: "success" | "warning" | "info" = "success"
  ) => {
    setToastMsg({ text, type });
    setTimeout(() => {
      setToastMsg(null);
    }, 4500);
  }, []);

  // Modals state
  const [showManualModal, setShowManualModal] = useState<boolean>(false);
  const [showGlobalSearchModal, setShowGlobalSearchModal] = useState<boolean>(false);
  const [pendingViolationsCount, setPendingViolationsCount] = useState<number>(0);
  const [activeIncidentsCount, setActiveIncidentsCount] = useState<number>(0);

  // Keyboard shortcut Ctrl+K to open Global Search
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        setShowGlobalSearchModal((prev) => !prev);
      }
    };
    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, []);

  // Fetch pending violations count & active incidents count
  useEffect(() => {
    const fetchCounts = async () => {
      try {
        const res = await api.get("/api/Violations/stats");
        if (res.data?.data) {
          setPendingViolationsCount(res.data.data.pendingRecords || 0);
        }
      } catch {
        // ignore
      }
      try {
        const stats = await getIncidentStats();
        setActiveIncidentsCount(stats.pending + stats.inMaintenance);
      } catch {
        // ignore
      }
    };
    fetchCounts();
    const interval = setInterval(fetchCounts, 20000);
    return () => clearInterval(interval);
  }, []);

  // Manual booking form state
  const [manualBookingMode, setManualBookingMode] = useState<"time" | "period">("time");
  const [periods, setPeriods] = useState<Period[]>([]);
  const [startPeriodId, setStartPeriodId] = useState<number | null>(null);
  const [endPeriodId, setEndPeriodId] = useState<number | null>(null);
  const [periodRoomTypeId, setPeriodRoomTypeId] = useState<number | null>(null);
  const [availableRoomIds, setAvailableRoomIds] = useState<Set<number> | null>(null);
  const [isLoadingAvailableRooms, setIsLoadingAvailableRooms] = useState<boolean>(false);

  const getInitialManualSlot = () => {
    const now = new Date();
    const isPastEvening = now.getHours() >= 18;
    const targetDate = isPastEvening
      ? new Date(Date.now() + 86400000)
      : now;
    const dateStr = targetDate.toISOString().split("T")[0];

    let start = "08:00";
    let end = "10:00";
    if (!isPastEvening && now.getHours() >= 7 && now.getHours() < 17) {
      const nextHour = now.getHours() + 1;
      start = `${String(nextHour).padStart(2, "0")}:00`;
      end = `${String(Math.min(nextHour + 2, 20)).padStart(2, "0")}:00`;
    }
    return { date: dateStr, startTime: start, endTime: end };
  };

  const initialSlot = getInitialManualSlot();

  const [manualForm, setManualForm] = useState({
    roomId: 0,
    roomCode: "",
    borrowerName: "",
    studentId: "",
    unit: "",
    email: "",
    phone: "",
    bookingDate: initialSlot.date,
    startTime: initialSlot.startTime,
    endTime: initialSlot.endTime,
    guestCount: 6,
    purpose: "",
  });

  // System users for manual booking and direct account selection
  const [systemUsers, setSystemUsers] = useState<SystemUserOption[]>([]);
  const [availableDbRooms, setAvailableDbRooms] = useState<DbRoomOption[]>([]);
  const [selectedUserId, setSelectedUserId] = useState<number | "">("");
  const [userSearchQuery, setUserSearchQuery] = useState("");
  const [submittingManual, setSubmittingManual] = useState<boolean>(false);

  // Group periods by room type (Phòng lý thuyết / thực hành...)
  const periodGroups = useMemo(() => groupPeriodsByRoomType(periods), [periods]);
  const activePeriodGroup = useMemo(() => {
    const explicit = periodGroups.find((g) => g.roomTypeId === periodRoomTypeId);
    return explicit ?? periodGroups[0] ?? null;
  }, [periodGroups, periodRoomTypeId]);
  const activePeriods = activePeriodGroup?.periods ?? periods;

  // Initialize period selection
  useEffect(() => {
    if (manualBookingMode === "period" && activePeriods.length > 0) {
      const startValid = activePeriods.some((p) => p.id === startPeriodId);
      const endValid = activePeriods.some((p) => p.id === endPeriodId);
      if (!startValid || !endValid) {
        setStartPeriodId(activePeriods[0].id);
        setEndPeriodId(activePeriods[1]?.id ?? activePeriods[0].id);
      }
    }
  }, [manualBookingMode, activePeriods, startPeriodId, endPeriodId]);

  // Fetch users, rooms & periods from system
  useEffect(() => {
    const fetchUsers = async () => {
      try {
        const res = await api.get("/api/Users");
        const list = res.data?.data || res.data || [];
        if (Array.isArray(list) && list.length > 0) {
          setSystemUsers(list);
          return;
        }
      } catch {
        // Fallback to search endpoint
      }
      try {
        const resSearch = await api.get("/api/Users/search");
        const listSearch = resSearch.data?.data || resSearch.data || [];
        if (Array.isArray(listSearch)) {
          setSystemUsers(listSearch);
        }
      } catch (err) {
        console.warn("Could not load users for manual booking:", err);
      }
    };

    const fetchRooms = async () => {
      try {
        const res = await api.get("/api/Rooms");
        const list = res.data?.data || res.data || [];
        if (Array.isArray(list) && list.length > 0) {
          setAvailableDbRooms(list);
        }
      } catch (err) {
        console.warn("Could not load rooms for manual booking:", err);
      }
    };

    const fetchPeriods = async () => {
      try {
        const list = await fetchPeriodsApi();
        setPeriods(list);
      } catch (err) {
        console.warn("Could not load periods:", err);
      }
    };

    fetchUsers();
    fetchRooms();
    fetchPeriods();
  }, []);

  // Filter available rooms for the selected date & time / periods to hide booked ones
  const fetchAvailableRoomsForSlot = useCallback(async () => {
    if (!manualForm.bookingDate) return;

    setIsLoadingAvailableRooms(true);
    try {
      const params: {
        date: string;
        startTime?: string;
        endTime?: string;
        startPeriodId?: number;
        endPeriodId?: number;
      } = { date: manualForm.bookingDate };

      if (manualBookingMode === "period") {
        if (!startPeriodId || !endPeriodId) {
          setIsLoadingAvailableRooms(false);
          return;
        }
        params.startPeriodId = startPeriodId;
        params.endPeriodId = endPeriodId;
      } else {
        if (!manualForm.startTime || !manualForm.endTime) {
          setIsLoadingAvailableRooms(false);
          return;
        }
        const s =
          manualForm.startTime.length === 5
            ? `${manualForm.startTime}:00`
            : manualForm.startTime;
        const e =
          manualForm.endTime.length === 5
            ? `${manualForm.endTime}:00`
            : manualForm.endTime;
        if (s >= e) {
          setIsLoadingAvailableRooms(false);
          return;
        }
        params.startTime = s;
        params.endTime = e;
      }

      const availableList = await fetchAvailableRoomsApi(params);
      const idSet = new Set<number>();
      if (Array.isArray(availableList)) {
        for (const item of availableList) {
          const id = (item as any).roomId ?? (item as any).RoomId ?? (item as any).id ?? (item as any).Id;
          if (id != null) {
            idSet.add(Number(id));
          }
        }
      }
      setAvailableRoomIds(idSet);
    } catch (err) {
      console.warn("Could not fetch available rooms for slot:", err);
      // Fallback: If API returns error (e.g. past window validation), keep null so all rooms remain visible
      setAvailableRoomIds(null);
    } finally {
      setIsLoadingAvailableRooms(false);
    }
  }, [
    manualForm.bookingDate,
    manualForm.startTime,
    manualForm.endTime,
    manualBookingMode,
    startPeriodId,
    endPeriodId,
  ]);

  useEffect(() => {
    if (showManualModal) {
      const timer = setTimeout(() => {
        fetchAvailableRoomsForSlot();
      }, 200);
      return () => clearTimeout(timer);
    }
  }, [showManualModal, fetchAvailableRoomsForSlot]);

  // Danh sách phòng khả dụng theo hình thức mượn và đã ẩn các phòng trùng lịch / bảo trì
  const filteredRoomsForBooking = useMemo(() => {
    return availableDbRooms.filter((r) => {
      // 0. Quản lý đơn vị nào chỉ đặt được phòng đơn vị đó (Admin được đặt tất cả)
      if (!isAdmin && user?.departmentId) {
        if (r.departmentId && r.departmentId !== user.departmentId) {
          return false;
        }
      }

      // Ẩn phòng đang bảo trì
      if (r.status === "Bảo trì" || r.status === "Maintenance") {
        return false;
      }

      // 1. Phân loại theo hình thức mượn (tiết vs giờ)
      if (manualBookingMode === "period") {
        if (!r.isBookingByPeriod) return false;
        const targetTypeId = periodRoomTypeId ?? activePeriodGroup?.roomTypeId;
        if (targetTypeId && r.roomTypeId && r.roomTypeId !== targetTypeId) {
          return false;
        }
      } else {
        // Trong chế độ theo giờ:
        // - Ưu tiên các phòng theo giờ (Thư viện / Hội trường)
        // - Với Quản trị viên (Admin), cho phép đặt tất cả các phòng kể cả phòng học nếu cần
        const hasTimeRooms = availableDbRooms.some((rm) => !rm.isBookingByPeriod);
        if (hasTimeRooms && r.isBookingByPeriod && !isAdmin) {
          return false;
        }
      }

      // 2. Ẩn phòng đã có lịch đặt trùng trong khung giờ / tiết đã chọn từ danh sách đơn hệ thống (kiểm tra tức thời 0ms)
      if (systemBookings && systemBookings.length > 0) {
        let hasConflict = false;
        if (manualBookingMode === "period") {
          if (startPeriodId && endPeriodId && manualForm.bookingDate) {
            for (const b of systemBookings) {
              const bStat = (b.status ?? b.Status ?? "").toString();
              if (bStat === "Từ chối" || bStat === "Đã hủy") continue;
              const details = b.details ?? b.Details ?? [];
              if (!Array.isArray(details)) continue;
              for (const d of details) {
                const dRoomId = Number(d.roomId ?? d.RoomId);
                if (dRoomId !== r.id) continue;
                const dStat = (d.status ?? d.Status ?? "").toString();
                if (dStat === "Từ chối" || dStat === "Đã hủy") continue;

                const dStartAt = d.startAt ?? d.StartAt;
                const dEndAt = d.endAt ?? d.EndAt;
                const dDate = dStartAt ? new Date(dStartAt).toLocaleDateString("en-CA") : "";
                if (dDate === manualForm.bookingDate) {
                  const dStartP = d.startPeriodId ?? d.StartPeriodId;
                  const dEndP = d.endPeriodId ?? d.EndPeriodId;
                  if (dStartP != null && dEndP != null) {
                    if (Number(dStartP) <= Number(endPeriodId) && Number(dEndP) >= Number(startPeriodId)) {
                      hasConflict = true;
                      break;
                    }
                  } else if (dStartAt && dEndAt) {
                    const sPeriod = periods.find((p) => p.id === startPeriodId);
                    const ePeriod = periods.find((p) => p.id === endPeriodId);
                    if (sPeriod && ePeriod) {
                      const curStart = new Date(`${manualForm.bookingDate}T${sPeriod.startTime}`).getTime();
                      const curEnd = new Date(`${manualForm.bookingDate}T${ePeriod.endTime}`).getTime();
                      const dStart = new Date(dStartAt).getTime();
                      const dEnd = new Date(dEndAt).getTime();
                      if (dStart < curEnd && dEnd > curStart) {
                        hasConflict = true;
                        break;
                      }
                    }
                  }
                }
              }
              if (hasConflict) break;
            }
          }
        } else {
          // Chế độ theo giờ: so sánh khung giờ [curStart, curEnd] với các đơn đặt phòng
          if (manualForm.startTime && manualForm.endTime && manualForm.bookingDate) {
            const sTime = manualForm.startTime.length === 5 ? `${manualForm.startTime}:00` : manualForm.startTime;
            const eTime = manualForm.endTime.length === 5 ? `${manualForm.endTime}:00` : manualForm.endTime;
            const curStart = new Date(`${manualForm.bookingDate}T${sTime}`).getTime();
            const curEnd = new Date(`${manualForm.bookingDate}T${eTime}`).getTime();

            for (const b of systemBookings) {
              const bStat = (b.status ?? b.Status ?? "").toString();
              if (bStat === "Từ chối" || bStat === "Đã hủy") continue;
              const details = b.details ?? b.Details ?? [];
              if (!Array.isArray(details)) continue;
              for (const d of details) {
                const dRoomId = Number(d.roomId ?? d.RoomId);
                if (dRoomId !== r.id) continue;
                const dStat = (d.status ?? d.Status ?? "").toString();
                if (dStat === "Từ chối" || dStat === "Đã hủy") continue;

                const dStartAt = d.startAt ?? d.StartAt;
                const dEndAt = d.endAt ?? d.EndAt;
                if (!dStartAt || !dEndAt) continue;
                const dStart = new Date(dStartAt).getTime();
                const dEnd = new Date(dEndAt).getTime();
                if (dStart < curEnd && dEnd > curStart) {
                  hasConflict = true;
                  break;
                }
              }
              if (hasConflict) break;
            }
          }
        }
        if (hasConflict) {
          return false;
        }
      }

      // 3. Ẩn phòng theo kết quả backend API (nếu đã tải xong)
      if (availableRoomIds !== null) {
        if (!availableRoomIds.has(r.id)) return false;
      }

      return true;
    });
  }, [
    availableDbRooms,
    isAdmin,
    user?.departmentId,
    manualBookingMode,
    periodRoomTypeId,
    activePeriodGroup?.roomTypeId,
    availableRoomIds,
    systemBookings,
    manualForm.bookingDate,
    manualForm.startTime,
    manualForm.endTime,
    startPeriodId,
    endPeriodId,
    periods,
  ]);

  // Tự động gán phòng hợp lệ đầu tiên khi danh sách phòng khả dụng thay đổi
  useEffect(() => {
    if (showManualModal && filteredRoomsForBooking.length > 0) {
      const isCurrentValid = filteredRoomsForBooking.some(
        (r) => r.id === manualForm.roomId
      );
      if (!isCurrentValid) {
        setManualForm((prev) => ({
          ...prev,
          roomId: filteredRoomsForBooking[0].id,
          roomCode: filteredRoomsForBooking[0].roomCode,
        }));
      }
    } else if (showManualModal && filteredRoomsForBooking.length === 0) {
      setManualForm((prev) => ({
        ...prev,
        roomId: 0,
        roomCode: "",
      }));
    }
  }, [showManualModal, filteredRoomsForBooking]);

  const handleManualModeChange = (mode: "time" | "period") => {
    setManualBookingMode(mode);
    setAvailableRoomIds(null);
    if (mode === "period" && activePeriods.length > 0) {
      setStartPeriodId(activePeriods[0].id);
      setEndPeriodId(activePeriods[1]?.id ?? activePeriods[0].id);
    }
  };

  const filteredSystemUsers = useMemo(() => {
    if (!userSearchQuery.trim()) return systemUsers;
    const q = userSearchQuery.toLowerCase().trim();
    return systemUsers.filter((u) => {
      const name = (u.fullName || "").toLowerCase();
      const code = (u.cardCode || u.userName || "").toLowerCase();
      const email = (u.email || "").toLowerCase();
      const dept = (u.departmentName || "").toLowerCase();
      return (
        name.includes(q) ||
        code.includes(q) ||
        email.includes(q) ||
        dept.includes(q)
      );
    });
  }, [systemUsers, userSearchQuery]);

  const handleUserSelect = (uid: number | "") => {
    setSelectedUserId(uid);
    if (!uid) {
      setManualForm((prev) => ({
        ...prev,
        borrowerName: "",
        studentId: "",
        unit: "",
        email: "",
        phone: "",
      }));
      return;
    }
    const found = systemUsers.find((u) => u.id === uid);
    if (found) {
      let deptName = found.departmentName || "";
      if (!deptName) {
        const r = (found.role || (found as any).roleName || "").toLowerCase();
        if (r.includes("student") || r.includes("sinh viên")) {
          deptName = "Khoa CNTT";
        } else if (r.includes("lecturer") || r.includes("giảng viên")) {
          deptName = "Khoa CNTT";
        }
      }
      setManualForm((prev) => ({
        ...prev,
        borrowerName: found.fullName || "",
        studentId: found.cardCode || found.userName || "",
        unit: deptName,
        email: found.email || "",
        phone: found.phoneNumber || "",
      }));
    }
  };

  // Xác định thẩm quyền hình thức đặt phòng theo đơn vị quản lý
  const isLibraryStaff = useMemo(() => {
    if (isAdmin) return false;
    const deptName = (user?.departmentName || "").toLowerCase();
    return (
      deptName.includes("thư viện") ||
      deptName.includes("thu vien") ||
      deptName.includes("library") ||
      !user?.departmentName
    );
  }, [isAdmin, user?.departmentName]);

  const isDaoTaoStaff = useMemo(() => {
    if (isAdmin) return false;
    const deptName = (user?.departmentName || "").toLowerCase();
    return deptName.includes("đào tạo") || deptName.includes("dao tao");
  }, [isAdmin, user?.departmentName]);

  const departmentRoomsForMode = useMemo(() => {
    if (isAdmin || !user?.departmentId) return availableDbRooms;
    return availableDbRooms.filter((r) => r.departmentId === user.departmentId);
  }, [isAdmin, user?.departmentId, availableDbRooms]);

  const canBookByTime = useMemo(() => {
    if (isAdmin) return true;
    if (isLibraryStaff) return true;
    if (isDaoTaoStaff) return false;
    if (departmentRoomsForMode.length === 0) return true;
    return departmentRoomsForMode.some((r) => !r.isBookingByPeriod);
  }, [isAdmin, isLibraryStaff, isDaoTaoStaff, departmentRoomsForMode]);

  const canBookByPeriod = useMemo(() => {
    if (isAdmin) return true;
    if (isLibraryStaff) return false; // Thủ thư quản lý thư viện chỉ đặt phòng theo khung giờ, ẩn đặt theo tiết
    if (isDaoTaoStaff) return true;
    if (departmentRoomsForMode.length === 0) return false;
    return departmentRoomsForMode.some((r) => r.isBookingByPeriod);
  }, [isAdmin, isLibraryStaff, isDaoTaoStaff, departmentRoomsForMode]);

  // Tự động đồng bộ chế độ nếu chế độ hiện tại không hợp lệ với đơn vị
  useEffect(() => {
    if (!canBookByPeriod && manualBookingMode === "period") {
      setManualBookingMode("time");
    } else if (!canBookByTime && manualBookingMode === "time") {
      setManualBookingMode("period");
    }
  }, [canBookByPeriod, canBookByTime, manualBookingMode]);

  const handleOpenManualModal = () => {
    fetchPending();
    const freshSlot = getInitialManualSlot();
    setManualForm((prev) => ({
      ...prev,
      bookingDate: freshSlot.date,
      startTime: freshSlot.startTime,
      endTime: freshSlot.endTime,
    }));

    if (!canBookByPeriod) {
      setManualBookingMode("time");
    } else if (!canBookByTime) {
      setManualBookingMode("period");
    } else {
      const isDaoTao = Boolean(user?.departmentName?.toLowerCase().includes("đào tạo"));
      setManualBookingMode(isDaoTao ? "period" : "time");
    }
    setShowManualModal(true);
    fetchAvailableRoomsForSlot();
  };

  const handleCloseManualModal = () => {
    setShowManualModal(false);
    setSelectedUserId("");
    setUserSearchQuery("");
    setAvailableRoomIds(null);
  };

  // Submit manual booking to API and update system
  const handleManualBookingSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!selectedUserId || !manualForm.borrowerName || !manualForm.studentId) {
      await confirmAlert({
        title: "Chưa chọn người đại diện",
        message: "Vui lòng chọn người đại diện từ danh sách hệ thống (*). Họ tên, MSSV và đơn vị sẽ được tự động điền theo tài khoản.",
        type: "warning",
      });
      return;
    }

    if (!manualForm.roomId) {
      await confirmAlert({
        title: "Chưa chọn phòng",
        message: "Vui lòng chọn phòng tiếp nhận còn trống trong danh sách.",
        type: "warning",
      });
      return;
    }

    const selectedRoom = availableDbRooms.find((r) => r.id === manualForm.roomId);
    if (!selectedRoom) {
      await confirmAlert({
        title: "Phòng không tồn tại",
        message: "Không tìm thấy thông tin phòng đã chọn.",
        type: "warning",
      });
      return;
    }

    if (!isAdmin && user?.departmentId && selectedRoom.departmentId && selectedRoom.departmentId !== user.departmentId) {
      await confirmAlert({
        title: "Không có quyền đặt phòng",
        message: "Bạn chỉ có quyền đặt phòng thuộc đơn vị/khoa do mình quản lý.",
        type: "warning",
      });
      return;
    }

    let startLocal: Date;
    let endLocal: Date;
    let detailStartPeriodId: number | undefined;
    let detailEndPeriodId: number | undefined;

    if (manualBookingMode === "period") {
      if (!startPeriodId || !endPeriodId) {
        await confirmAlert({
          title: "Chưa chọn tiết học",
          message: "Vui lòng chọn tiết bắt đầu và tiết kết thúc.",
          type: "warning",
        });
        return;
      }
      const startP = periods.find((p) => p.id === startPeriodId);
      const endP = periods.find((p) => p.id === endPeriodId);
      if (!startP || !endP) {
        await confirmAlert({
          title: "Tiết học không hợp lệ",
          message: "Không tìm thấy thông tin tiết học đã chọn.",
          type: "warning",
        });
        return;
      }

      startLocal = new Date(`${manualForm.bookingDate}T${startP.startTime}`);
      endLocal = new Date(`${manualForm.bookingDate}T${endP.endTime}`);
      if (endLocal <= startLocal) {
        await confirmAlert({
          title: "Khung tiết không hợp lệ",
          message: "Tiết kết thúc phải sau hoặc cùng tiết bắt đầu.",
          type: "warning",
        });
        return;
      }

      detailStartPeriodId = Number(startPeriodId);
      detailEndPeriodId = Number(endPeriodId);
    } else {
      const startTime =
        manualForm.startTime.length === 5
          ? `${manualForm.startTime}:00`
          : manualForm.startTime;
      const endTime =
        manualForm.endTime.length === 5
          ? `${manualForm.endTime}:00`
          : manualForm.endTime;
      startLocal = new Date(`${manualForm.bookingDate}T${startTime}`);
      endLocal = new Date(`${manualForm.bookingDate}T${endTime}`);

      if (endLocal <= startLocal) {
        await confirmAlert({
          title: "Khung giờ không hợp lệ",
          message: "Giờ kết thúc mượn phòng phải sau giờ bắt đầu.",
          type: "warning",
        });
        return;
      }
    }

    setSubmittingManual(true);
    try {
      const payload = {
        activityName:
          manualForm.purpose ||
          `Đặt phòng trực tiếp (${manualForm.borrowerName})`,
        purpose:
          manualForm.purpose ||
          (manualBookingMode === "period"
            ? "Giảng dạy / Học tập theo tiết"
            : "Sử dụng phòng học nhóm / nghiên cứu"),
        guestCount: Number(manualForm.guestCount) || 1,
        note: `Đăng ký thủ công tại quầy cho ${manualForm.borrowerName} (${manualForm.studentId}${manualForm.unit ? ` - ${manualForm.unit}` : ""})`,
        userId: Number(selectedUserId),
        cardCode: manualForm.studentId.trim(),
        autoApprove: true,
        details: [
          {
            roomId: selectedRoom.id,
            startAt: startLocal.toISOString(),
            endAt: endLocal.toISOString(),
            startPeriodId: detailStartPeriodId,
            endPeriodId: detailEndPeriodId,
            guestCount: Number(manualForm.guestCount) || 1,
            purpose:
              manualForm.purpose ||
              (manualBookingMode === "period"
                ? "Giảng dạy / Học tập theo tiết"
                : "Sử dụng phòng học nhóm / nghiên cứu"),
          },
        ],
      };

      const res = await api.post("/api/Bookings", payload);
      const createdBooking = res.data?.data;

      // If server created as "Chờ duyệt", approve immediately
      if (createdBooking?.id && createdBooking?.status === "Chờ duyệt") {
        try {
          await api.patch(`/api/Bookings/${createdBooking.id}/approve`, {
            decision: "Đã duyệt",
            rejectionReason: "",
          });
        } catch {
          // ignore
        }
      }

      handleCloseManualModal();
      setApprovalRefreshKey((k) => k + 1);
      showToast(
        `Khởi tạo thành công yêu cầu đặt phòng thủ công cho ${manualForm.borrowerName} (${selectedRoom.roomCode})! Đã duyệt vào hệ thống.`,
        "success"
      );
    } catch (err: any) {
      console.error("Manual booking error:", err);
      const errMsg =
        err.response?.data?.message ||
        (err.response?.data?.errors
          ? Object.values(err.response.data.errors).flat().join(", ")
          : null) ||
        err.message ||
        "Không thể lưu yêu cầu đặt phòng vào cơ sở dữ liệu.";

      await confirmAlert({
        title: "Khởi tạo đặt phòng thất bại",
        message: errMsg,
        type: "warning",
      });
    } finally {
      setSubmittingManual(false);
    }
  };

  const tabConfigList = useMemo(() => {
    const list = [
    {
      id: "overview" as AdminTabType,
      label: "Tổng quan",
      title: "Tổng quan điều hành & Báo cáo thống kê",
      icon: GridIcon,
    },
    {
      id: "approvals" as AdminTabType,
      label: "Duyệt đặt phòng",
      title: "Duyệt yêu cầu đặt phòng",
      icon: ClipboardListIcon,
      badge: pendingCount,
      badgeVariant: "primary" as const,
    },
    {
      id: "sessions" as AdminTabType,
      label: "Phiên sử dụng",
      title: "Phiên phòng & Khảo sát bàn giao",
      icon: ShieldCheckIcon,
    },
    {
      id: "rooms" as AdminTabType,
      label: "Quản lý phòng",
      title: "Quản lý phòng & Cơ sở vật chất",
      icon: DoorIcon,
    },
    {
      id: "incidents" as AdminTabType,
      label: "Báo cáo sự cố",
      title: "Quản lý Báo cáo sự cố & Lịch sử bảo trì",
      icon: WrenchIcon,
      badge: activeIncidentsCount > 0 ? activeIncidentsCount : undefined,
      badgeVariant: "danger" as const,
    },
    {
      id: "equipments" as AdminTabType,
      label: "Thiết bị",
      title: "Quản lý thiết bị & Tài sản",
      icon: TvIcon,
    },
    {
      id: "roomTypes" as AdminTabType,
      label: "Loại phòng",
      title: "Cấu hình phân loại phòng",
      icon: TagIcon,
    },
    {
      id: "workingHours" as AdminTabType,
      label: "Giờ phục vụ",
      title: "Giờ phục vụ Thư viện",
      icon: ClockIcon,
    },
    {
      id: "departments" as AdminTabType,
      label: "Khoa / Đơn vị",
      title: "Khoa & Đơn vị trực thuộc",
      icon: BankIcon,
    },
    {
      id: "employees" as AdminTabType,
      label: "Nhân sự",
      title: "Quản lý Nhân sự & Thủ thư",
      icon: BriefcaseIcon,
    },
    {
      id: "users" as AdminTabType,
      label: "Người dùng",
      title: "Tài khoản Sinh viên & Giảng viên",
      icon: GraduationCapIcon,
    },
    {
      id: "shifts" as AdminTabType,
      label: "Ca trực & Sổ trực",
      title: "Ca trực & Sổ trực nhật ký",
      icon: CalendarIcon,
    },
    {
      id: "violations" as AdminTabType,
      label: "Xử lý vi phạm",
      title: "Xử lý vi phạm & Chế tài mượn",
      icon: AlertTriangleIcon,
      badge: pendingViolationsCount,
      badgeVariant: "warning" as const,
    },
    {
      id: "chat" as AdminTabType,
      label: "Tin nhắn hỗ trợ",
      title: "Trung tâm tin nhắn trực tuyến",
      icon: ChatIcon,
    },
    {
      id: "timeline" as AdminTabType,
      label: "Lịch tổng thể",
      title: "Lịch tổng thể & Giám sát trực quan",
      icon: ClockIcon,
    },
    ];

    if (!isAdmin) {
      const adminOnlyTabs = new Set(
        isManager
          ? ["roomTypes", "workingHours", "departments", "users"]
          : ["roomTypes", "workingHours", "departments", "employees", "users"]
      );
      return list.filter((t) => !adminOnlyTabs.has(t.id));
    }

    return list;
  }, [pendingCount, pendingViolationsCount, activeIncidentsCount, isAdmin, isManager]);

  useEffect(() => {
    const forbiddenTabs = isManager
      ? ["roomTypes", "workingHours", "departments", "users"]
      : ["roomTypes", "workingHours", "departments", "employees", "users"];
    if (!isAdmin && forbiddenTabs.includes(activeTab)) {
      setActiveTab("overview");
    }
  }, [isAdmin, isManager, activeTab]);

  const activeTabConfig = useMemo(() => {
    return tabConfigList.find((t) => t.id === activeTab) || tabConfigList[0];
  }, [tabConfigList, activeTab]);

  const CurrentTabIcon = activeTabConfig.icon;

  return (
    <div className={`admin-workspace-layout ${isDarkMode ? "dark-mode" : ""}`}>
      {/* Toast Alert */}
      {toastMsg && (
        <div
          className={`admin-toast-alert toast-${toastMsg.type || "success"}`}
          role="status"
          aria-live="polite"
          aria-atomic="true"
        >
          <div className="toast-icon-wrap">
            {toastMsg.type === "warning" ? (
              <AlertTriangleIcon size={20} />
            ) : toastMsg.type === "info" ? (
              <BellRingIcon size={20} />
            ) : (
              <CheckCircleIcon size={20} />
            )}
          </div>
          <div className="toast-text-wrap">{toastMsg.text}</div>
          <button
            type="button"
            className="toast-close-btn"
            onClick={() => setToastMsg(null)}
            aria-label="Đóng thông báo"
          >
            <XIcon size={14} />
          </button>
        </div>
      )}

      {/* Mobile drawer backdrop */}
      <button
        type="button"
        aria-label="Đóng thanh điều hướng"
        tabIndex={isMobileNavOpen ? 0 : -1}
        className={`admin-sidebar-backdrop ${
          isMobileNavOpen ? "is-visible" : ""
        }`}
        onClick={() => setIsMobileNavOpen(false)}
      />

      {/* ── Left Sidebar Modern ───────────────────────────────── */}
      <aside
        className={`admin-sidebar-modern ${
          isSidebarCompact ? "is-collapsed" : ""
        } ${isMobileNavOpen ? "is-mobile-open" : ""}`}
      >
        <div className="admin-sidebar-top-section">
          {/* Brand header */}
          <div className="admin-sidebar-brand">
            <img
              src="/roman-logo-icon.png"
              alt="Hệ thống quản lý phòng họp thư viện HUIT"
              className="admin-brand-logo"
            />
            {!isSidebarCompact && (
              <div className="admin-brand-info">
                <span className="admin-brand-title">Quản lý phòng HUIT</span>
                <span className="admin-brand-sub">
                  HỆ THỐNG PHÒNG DÙNG CHUNG
                </span>
              </div>
            )}
          </div>

          {!isSidebarCompact && (
            <div style={{ padding: "0 14px 6px" }}>
              <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginBottom: "4px" }}>
                <span className="admin-sidebar-section-title" style={{ padding: 0 }}>WORKSPACE</span>
                <span
                  style={{
                    fontSize: "10px",
                    fontWeight: 800,
                    letterSpacing: "0.4px",
                    padding: "2px 6px",
                    borderRadius: "4px",
                    background: isAdmin ? "#DBEAFE" : "#FEF3C7",
                    color: isAdmin ? "#1D4ED8" : "#B45309",
                  }}
                >
                  {isAdmin ? "QUẢN LÝ" : "NHÂN VIÊN"}
                </span>
              </div>
            </div>
          )}

          {/* Nav Items */}
          <nav className="admin-sidebar-nav-list">
            {tabConfigList.map((t) => {
              const IconComp = t.icon;
              const isActive = activeTab === t.id;
              return (
                <button
                  key={t.id}
                  type="button"
                  className={`admin-nav-item-btn ${isActive ? "is-active" : ""}`}
                  onClick={() => {
                    setActiveTab(t.id);
                    setIsMobileNavOpen(false);
                  }}
                  title={isSidebarCompact ? t.label : undefined}
                >
                  <IconComp size={18} className="admin-nav-icon" />
                  {!isSidebarCompact && (
                    <>
                      <span className="admin-nav-label">{t.label}</span>
                      {t.badge != null && t.badge > 0 && (
                        <span
                          className={`admin-nav-badge ${
                            t.badgeVariant === "warning" ? "badge-warning" : ""
                          }`}
                        >
                          {t.badge}
                        </span>
                      )}
                    </>
                  )}
                </button>
              );
            })}
          </nav>
        </div>

        {/* Sidebar Footer User Capsule */}
        <div className="admin-sidebar-footer">
          {!isSidebarCompact ? (
            <div className="admin-user-capsule">
              <div className="admin-user-avatar-circle">
                {user?.fullName ? user.fullName[0].toUpperCase() : "A"}
              </div>
              <div className="admin-user-details">
                <span className="admin-user-name" title={user?.fullName || "Admin"}>
                  {user?.fullName || user?.cardCode || "Quản trị viên"}
                </span>
                <span className="admin-user-sub" title={user?.departmentName || formatRole(user?.role || "Admin")}>
                  {isAdmin ? "Quản trị viên toàn trường" : isManager ? `Quản lý đơn vị • ${user?.departmentName || "Thư viện"}` : `Nhân viên • ${user?.departmentName || "Thư viện"}`}
                </span>
              </div>
              <button
                type="button"
                className="admin-user-action-btn"
                title="Đăng xuất khỏi hệ thống"
                onClick={() => logout()}
              >
                <LogOutIcon size={16} />
              </button>
            </div>
          ) : (
            <button
              type="button"
              className="admin-user-action-btn"
              style={{ width: "100%", justifyContent: "center" }}
              title="Đăng xuất khỏi hệ thống"
              onClick={() => logout()}
            >
              <LogOutIcon size={18} />
            </button>
          )}
        </div>
      </aside>

      {/* ── Main Workspace Body ───────────────────────────────── */}
      <div className="admin-main-wrapper">
        {/* Topbar Modern */}
        <header className="admin-topbar-modern">
          <div className="admin-topbar-left">
            <button
              type="button"
              className="admin-sidebar-toggle-btn"
              onClick={() => {
                if (isNarrow) setIsMobileNavOpen((open) => !open);
                else setSidebarCollapsed((collapsed) => !collapsed);
              }}
              title={
                isNarrow
                  ? "Mở thanh điều hướng"
                  : isSidebarCompact
                  ? "Mở rộng sidebar"
                  : "Thu gọn sidebar"
              }
              aria-label="Mở thanh điều hướng"
              aria-expanded={isNarrow ? isMobileNavOpen : undefined}
            >
              <SidebarIcon size={18} />
            </button>

            {/* Pill Search Button (Ctrl+K) */}
            <button
              type="button"
              className="admin-search-pill-btn"
              onClick={() => setShowGlobalSearchModal(true)}
              title="Tìm kiếm nhanh phòng, đặt phòng, người dùng (Ctrl+K)"
            >
              <SearchIcon size={16} />
              <span className="admin-search-placeholder-text">
                Tìm phòng, yêu cầu đặt phòng, sinh viên, cán bộ... (Ctrl+K)
              </span>
              <kbd className="admin-search-shortcut-kbd">Ctrl+K</kbd>
            </button>
          </div>

          <div className="admin-topbar-right">
            {/* Notification Center */}
            <NotificationCenter />

            {/* Theme Toggle (Sun/Moon) */}
            <button
              type="button"
              className="admin-topbar-icon-action"
              onClick={() => setIsDarkMode(!isDarkMode)}
              title={isDarkMode ? "Chuyển sang giao diện sáng" : "Chuyển sang giao diện tối"}
              aria-label={isDarkMode ? "Chuyển sang giao diện sáng" : "Chuyển sang giao diện tối"}
              aria-pressed={isDarkMode}
            >
              {isDarkMode ? <SunIcon size={18} /> : <MoonIcon size={18} />}
            </button>
          </div>
        </header>

        {/* Content Body */}
        <div
          className={`admin-workspace-content ${
            activeTab === "timeline" ? "is-timeline" : ""
          }`}
        >
          {activeTab !== "timeline" && (
            <>
              {/* Breadcrumb */}
              <nav className="admin-breadcrumb-bar" aria-label="Breadcrumb">
                <span className="admin-breadcrumb-root">Không gian làm việc</span>
                <span className="admin-breadcrumb-separator">&gt;</span>
                <span className="admin-breadcrumb-current">{activeTabConfig.label}</span>
              </nav>

              {/* Page Header Row */}
              <div className="admin-page-hero-row">
                <div className="admin-page-hero-headings">
                  <div className="admin-hero-icon-square">
                    <CurrentTabIcon size={22} />
                  </div>
                  <div className="admin-hero-text-wrap">
                    <h1 className="admin-hero-main-title">{activeTabConfig.title}</h1>
                  </div>
                </div>

                <div className="admin-hero-actions-group">
                  {(activeTab === "overview" || activeTab === "reports") && (
                    <>
                      <button
                        type="button"
                        className="btn-admin-pill-primary"
                        onClick={handleOpenManualModal}
                      >
                        <PlusIcon size={15} />
                        <span>Đặt phòng nhanh</span>
                      </button>

                      <button
                        type="button"
                        className="btn-admin-pill-secondary"
                        onClick={() => setActiveTab("timeline")}
                      >
                        <span>Xem lịch phòng</span>
                      </button>
                    </>
                  )}

                  <div className="live-sync-pill" style={{ marginLeft: "4px" }} title="Thời gian thực">
                    <span className="live-pulse-dot" />
                    <span className="live-sync-label">{liveClock}</span>
                  </div>
                </div>
              </div>
            </>
          )}

          {/* ── Active Tab Contents ────────────────────────── */}
          <div className="admin-tab-pane" key={activeTab}>
          {(activeTab === "overview" || activeTab === "reports") && (
          <AdminReportsTab onNotify={showToast} />
        )}

        {activeTab === "approvals" && (
          <AdminBookingApprovalTab
            key={approvalRefreshKey}
            onNotify={showToast}
            canManageAutoApproval={isAdmin || isManager}
          />
        )}

        {activeTab === "sessions" && (
          <AdminUsageSessionsTab onNotify={showToast} />
        )}

        {activeTab === "violations" && (
          <AdminViolationsTab onNotify={showToast} />
        )}

        {activeTab === "shifts" && (
          <AdminShiftsTab onNotify={showToast} />
        )}

        {activeTab === "chat" && (
          <AdminChatTab onNotify={showToast} />
        )}

        {activeTab === "rooms" && (
          <AdminRoomsManagementTab onNotify={showToast} onSwitchTab={(tab) => setActiveTab(tab as AdminTabType)} />
        )}

        {activeTab === "incidents" && (
          <AdminIncidentsTab
            onNotify={showToast}
            onSwitchTab={(tab) => setActiveTab(tab as AdminTabType)}
          />
        )}

        {activeTab === "equipments" && (
          <AdminEquipmentsManagementTab onNotify={showToast} onSwitchTab={(tab) => setActiveTab(tab as AdminTabType)} />
        )}

        {activeTab === "roomTypes" && isAdmin && (
          <AdminRoomTypesTab onNotify={showToast} />
        )}

        {activeTab === "workingHours" && isAdmin && (
          <AdminWorkingHoursTab onNotify={showToast} />
        )}

        {activeTab === "departments" && isAdmin && (
          <AdminDepartmentsTab onNotify={showToast} />
        )}

        {activeTab === "employees" && (isAdmin || isManager) && (
          <AdminEmployeesTab onNotify={showToast} />
        )}

        {activeTab === "users" && isAdmin && (
          <AdminUsersTab onNotify={showToast} />
        )}

        {activeTab === "timeline" && (
          <div className="admin-embedded-schedule">
            <SchedulePage />
          </div>
        )}
          </div>
        </div>
      </div>

      {/* Floating Chat Trigger on bottom-right */}
      <div className="admin-floating-chat-wrap">
        {activeTab === "overview" && (
          <button
            type="button"
            className="btn-floating-chat-pill"
            onClick={() => setActiveTab("chat")}
          >
            + Chat mới
          </button>
        )}
        <button
          type="button"
          className="btn-floating-chat-bubble"
          onClick={() => setActiveTab("chat")}
          title="Mở tin nhắn trực tuyến"
          aria-label="Mở tin nhắn trực tuyến"
        >
          <ChatIcon size={18} />
        </button>
      </div>

      {/* ── Modal 1: Khởi tạo đặt phòng thủ công (+ Đặt phòng) ──────────── */}
      {showManualModal && (
        <div className="admin-modal-overlay">
          <div className="admin-modal-box" style={{ maxWidth: "660px" }}>
            <div className="modal-header">
              <h3 className="modal-title" style={{ display: "flex", alignItems: "center", gap: "6px" }}>
                <PlusIcon size={18} />
                <span>Khởi tạo đặt phòng thủ công</span>
              </h3>
              <button
                type="button"
                className="modal-close-btn"
                onClick={handleCloseManualModal}
                aria-label="Đóng hộp thoại đặt phòng thủ công"
              >
                <XIcon size={16} />
              </button>
            </div>

            <form onSubmit={handleManualBookingSubmit} className="modal-form">
              {/* Segmented control: Chỉ hiển thị khi có cả 2 hình thức (dành cho Admin) */}
              {canBookByTime && canBookByPeriod && (
                <div className="mode-segmented-control" style={{ marginBottom: "16px" }}>
                  <button
                    type="button"
                    className={`seg-btn ${manualBookingMode === "time" ? "active" : ""}`}
                    onClick={() => handleManualModeChange("time")}
                    style={{ display: "inline-flex", alignItems: "center", justifyContent: "center", gap: 6 }}
                  >
                    <ClockIcon size={14} />
                    <span>Đặt theo Khung giờ (Thư viện, Hội trường)</span>
                  </button>
                  <button
                    type="button"
                    className={`seg-btn ${manualBookingMode === "period" ? "active" : ""}`}
                    onClick={() => handleManualModeChange("period")}
                    style={{ display: "inline-flex", alignItems: "center", justifyContent: "center", gap: 6 }}
                  >
                    <GraduationCapIcon size={14} />
                    <span>Đặt theo Tiết học (Phòng Đào tạo, Giảng đường)</span>
                  </button>
                </div>
              )}

              <div className="form-group-grid">
                {/* Chọn người đại diện từ hệ thống */}
                <div className="form-field col-full">
                  <label style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                    <span>Chọn người đại diện từ danh sách hệ thống (*):</span>
                    {systemUsers.length > 0 && (
                      <span style={{ fontSize: "11px", fontWeight: "normal", color: "#64748b" }}>
                        ({systemUsers.length} tài khoản trong hệ thống)
                      </span>
                    )}
                  </label>
                  <div style={{ display: "grid", gridTemplateColumns: "1fr 2fr", gap: "8px" }}>
                    <div className="search-input-wrap">
                      <SearchIcon size={16} className="search-icon-inside" />
                      <input
                        type="text"
                        placeholder="Lọc tên / MSSV..."
                        value={userSearchQuery}
                        onChange={(e) => setUserSearchQuery(e.target.value)}
                      />
                    </div>
                    <select
                      value={selectedUserId}
                      onChange={(e) =>
                        handleUserSelect(e.target.value ? Number(e.target.value) : "")
                      }
                      style={{ height: "36px", fontSize: "13px", fontWeight: selectedUserId ? 600 : "normal" }}
                    >
                      <option value="">-- Chọn tài khoản người đại diện ({filteredSystemUsers.length}) --</option>
                      {filteredSystemUsers.map((u) => (
                        <option key={u.id} value={u.id}>
                          {u.fullName} - {u.cardCode || u.userName} [{formatRole(u.role)}] {u.departmentName ? `• ${u.departmentName}` : ""}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                <div className="form-field">
                  <label>Họ và tên người đại diện:</label>
                  <input
                    type="text"
                    required
                    readOnly
                    placeholder="Tự động hiển thị khi chọn người đại diện ở trên..."
                    value={manualForm.borrowerName}
                    style={{
                      backgroundColor: "#f8fafc",
                      color: manualForm.borrowerName ? "#0f172a" : "#94a3b8",
                      cursor: "not-allowed",
                      border: "1px solid #cbd5e1",
                      fontWeight: manualForm.borrowerName ? 600 : "normal",
                    }}
                    title="Thông tin được tự động lấy từ tài khoản người đại diện đã chọn"
                  />
                </div>

                <div className="form-field">
                  <label>MSSV / Mã Cán bộ:</label>
                  <input
                    type="text"
                    required
                    readOnly
                    placeholder="Tự động hiển thị khi chọn người đại diện ở trên..."
                    value={manualForm.studentId}
                    style={{
                      backgroundColor: "#f8fafc",
                      color: manualForm.studentId ? "#0f172a" : "#94a3b8",
                      cursor: "not-allowed",
                      border: "1px solid #cbd5e1",
                      fontWeight: manualForm.studentId ? 600 : "normal",
                    }}
                    title="Thông tin được tự động lấy từ tài khoản người đại diện đã chọn"
                  />
                </div>

                <div className="form-field">
                  <label>Đơn vị / Chi đoàn / Khoa:</label>
                  <input
                    type="text"
                    placeholder="Tự động theo tài khoản (VD: Khoa CNTT)..."
                    value={manualForm.unit}
                    onChange={(e) =>
                      setManualForm({ ...manualForm, unit: e.target.value })
                    }
                    title="Tự động điền theo tài khoản của người đại diện đã chọn (có thể tùy chỉnh nếu cần)"
                  />
                </div>

                <div className="form-field">
                  <label>Số lượng người tham gia:</label>
                  <input
                    type="number"
                    min="1"
                    max="100"
                    value={manualForm.guestCount}
                    onChange={(e) =>
                      setManualForm({
                        ...manualForm,
                        guestCount: Number(e.target.value),
                      })
                    }
                  />
                </div>

                <div className="form-field col-full">
                  <label>Ngày đặt phòng (*):</label>
                  <input
                    type="date"
                    required
                    value={manualForm.bookingDate}
                    onChange={(e) =>
                      setManualForm({
                        ...manualForm,
                        bookingDate: e.target.value,
                      })
                    }
                  />
                </div>

                {/* Chọn khung giờ (Theo Giờ) hoặc Tiết học (Theo Tiết) */}
                {manualBookingMode === "period" ? (
                  <>
                    {periodGroups.length > 1 && (
                      <div className="form-field col-full">
                        <label>Lịch tiết học (Loại phòng):</label>
                        <select
                          value={periodRoomTypeId ?? activePeriodGroup?.roomTypeId ?? ""}
                          onChange={(e) => {
                            const nextTypeId = Number(e.target.value);
                            setPeriodRoomTypeId(nextTypeId);
                            const group = periodGroups.find((g) => g.roomTypeId === nextTypeId);
                            if (group && group.periods.length > 0) {
                              setStartPeriodId(group.periods[0].id);
                              setEndPeriodId(group.periods[1]?.id ?? group.periods[0].id);
                            }
                          }}
                        >
                          {periodGroups.map((g) => (
                            <option key={g.roomTypeId} value={g.roomTypeId}>
                              {g.roomTypeName} ({g.periods.length} tiết)
                            </option>
                          ))}
                        </select>
                      </div>
                    )}

                    <div className="form-field">
                      <label>Tiết bắt đầu (*):</label>
                      <select
                        value={startPeriodId ?? ""}
                        onChange={(e) => {
                          const nextStartId = Number(e.target.value);
                          const nextStartIdx = activePeriods.findIndex((p) => p.id === nextStartId);
                          setStartPeriodId(nextStartId);
                          const currentEndIdx = activePeriods.findIndex((p) => p.id === endPeriodId);
                          if (currentEndIdx < nextStartIdx) {
                            setEndPeriodId(activePeriods[nextStartIdx + 1]?.id ?? nextStartId);
                          }
                        }}
                      >
                        {activePeriods.map((p) => (
                          <option key={p.id} value={p.id}>
                            {formatPeriodLabel(p)}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div className="form-field">
                      <label>Tiết kết thúc (*):</label>
                      <select
                        value={endPeriodId ?? ""}
                        onChange={(e) => {
                          const nextEndId = Number(e.target.value);
                          setEndPeriodId(nextEndId);
                        }}
                      >
                        {activePeriods.map((p, idx) => {
                          const startIdx = activePeriods.findIndex((item) => item.id === startPeriodId);
                          const isBeforeStart = startIdx !== -1 && idx < startIdx;
                          return (
                            <option key={p.id} value={p.id} disabled={isBeforeStart}>
                              {formatPeriodLabel(p)}{isBeforeStart ? " (trước tiết bắt đầu)" : ""}
                            </option>
                          );
                        })}
                      </select>
                    </div>
                  </>
                ) : (
                  <>
                    <div className="form-field">
                      <label>Giờ bắt đầu (*):</label>
                      <TimeSelect24h
                        required
                        value={manualForm.startTime}
                        minTime="06:30"
                        maxTime="23:00"
                        stepMinutes={15}
                        onChange={(val) =>
                          setManualForm({
                            ...manualForm,
                            startTime: val,
                          })
                        }
                      />
                    </div>

                    <div className="form-field">
                      <label>Giờ kết thúc (*):</label>
                      <TimeSelect24h
                        required
                        value={manualForm.endTime}
                        minTime={manualForm.startTime || "07:00"}
                        maxTime="23:00"
                        stepMinutes={15}
                        onChange={(val) =>
                          setManualForm({ ...manualForm, endTime: val })
                        }
                      />
                    </div>
                  </>
                )}

                {/* Chọn phòng tiếp nhận - Tự động ẩn các phòng đã có lịch đặt trùng */}
                <div className="form-field col-full">
                  <label style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                    <span style={{ display: "inline-flex", alignItems: "center", gap: "6px" }}>
                      <span>Chọn phòng tiếp nhận (*):</span>
                      {!isAdmin && user?.departmentName && (
                        <span
                          style={{
                            fontSize: "11px",
                            color: "#1d4ed8",
                            background: "#eff6ff",
                            border: "1px solid #bfdbfe",
                            padding: "1px 6px",
                            borderRadius: "4px",
                            fontWeight: 600,
                          }}
                        >
                          {user.departmentName}
                        </span>
                      )}
                    </span>
                    <span style={{ fontSize: "11px", fontWeight: "normal", color: "#64748b" }}>
                      {isLoadingAvailableRooms
                        ? "Đang kiểm tra phòng trống..."
                        : filteredRoomsForBooking.length > 0
                        ? `(${filteredRoomsForBooking.length} phòng trống khả dụng - Đã ẩn phòng đã đặt)`
                        : "(Hết phòng trống trong khung giờ này)"}
                    </span>
                  </label>
                  <select
                    value={manualForm.roomId || ""}
                    disabled={filteredRoomsForBooking.length === 0}
                    onChange={(e) => {
                      const val = Number(e.target.value);
                      const found = filteredRoomsForBooking.find((r) => r.id === val);
                      if (found) {
                        setManualForm({
                          ...manualForm,
                          roomId: found.id,
                          roomCode: found.roomCode,
                        });
                      }
                    }}
                  >
                    {filteredRoomsForBooking.length > 0 ? (
                      filteredRoomsForBooking.map((r) => (
                        <option key={r.id} value={r.id}>
                          {r.name} ({r.roomCode} - Sức chứa: {r.capacity} chỗ {r.roomTypeName ? `• ${r.roomTypeName}` : ""})
                        </option>
                      ))
                    ) : (
                      <option value="">
                        -- Không có phòng trống phù hợp trong khung giờ đã chọn --
                      </option>
                    )}
                  </select>
                  {filteredRoomsForBooking.length === 0 && !isLoadingAvailableRooms && (
                    <div style={{ marginTop: "6px", fontSize: "12px", color: "#dc2626", fontWeight: 500, display: "flex", alignItems: "center", gap: "6px" }}>
                      <AlertTriangleIcon size={14} />
                      <span>Tất cả phòng trong khung giờ này đã có lịch đặt hoặc đang bảo trì. Vui lòng chọn khung giờ hoặc ngày khác.</span>
                    </div>
                  )}
                </div>

                <div className="form-field col-full">
                  <label>Mục đích học thuật / Nội dung hoạt động:</label>
                  <input
                    type="text"
                    placeholder="VD: Ôn tập nhóm đồ án tốt nghiệp"
                    value={manualForm.purpose}
                    onChange={(e) =>
                      setManualForm({ ...manualForm, purpose: e.target.value })
                    }
                  />
                </div>
              </div>

              <div className="modal-footer-actions">
                <button
                  type="button"
                  className="btn-modal-cancel"
                  onClick={handleCloseManualModal}
                >
                  Hủy bỏ
                </button>
                <button
                  type="submit"
                  className="btn-modal-submit"
                  disabled={submittingManual || filteredRoomsForBooking.length === 0 || !manualForm.roomId}
                >
                  {submittingManual
                    ? "Đang lưu & Duyệt..."
                    : "Tiếp nhận & Duyệt ngay"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Global Unified Search Modal (Phòng, Người mượn, Phiếu mượn, Biên bản vi phạm) */}
      <AdminGlobalSearchModal
        isOpen={showGlobalSearchModal}
        onClose={() => setShowGlobalSearchModal(false)}
        onSelectCategory={(tab) => setActiveTab(tab)}
      />
    </div>
  );
}
