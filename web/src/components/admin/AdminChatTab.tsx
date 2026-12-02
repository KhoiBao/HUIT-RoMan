import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useAuth } from "../../auth/AuthContext";
import { formatRole } from "../../lib/auth";
import type {
  ChatMessageItem,
  ChatConversationItem,
  OnDutyStaffItem,
} from "../../lib/chat";
import {
  assignConversation,
  closeConversation,
  deleteConversation,
  fetchConversationById,
  fetchOnDutyStaff,
  fetchStaffConversations,
  joinConversationGroup,
  leaveConversationGroup,
  markConversationAsRead,
  onHubConnectionChange,
  sendHubMessage,
  sendHubTyping,
  startChatHub,
} from "../../lib/chat";
import {
  SearchIcon,
  RefreshCwIcon,
  TrashIcon,
  BanIcon,
  ChatIcon,
  AlertTriangleIcon,
} from "../Icon";
import { useConfirm } from "../../context/ConfirmContext";
import { formatTime24h } from "../../lib/dateTimeFormat";

interface Props {
  onNotify: (msg: string, type?: "success" | "warning" | "info") => void;
}

export default function AdminChatTab({ onNotify }: Props) {
  const { user } = useAuth();
  const { confirm } = useConfirm();
  const [conversations, setConversations] = useState<ChatConversationItem[]>([]);
  const [selectedConvId, setSelectedConvId] = useState<number | null>(null);
  const [activeConv, setActiveConv] = useState<ChatConversationItem | null>(null);
  const [messages, setMessages] = useState<ChatMessageItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingConv, setLoadingConv] = useState(false);
  const [inputText, setInputText] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<"ALL" | "Open" | "Closed">("Open");
  const [assignmentFilter, setAssignmentFilter] = useState<"ALL" | "MINE" | "UNASSIGNED">("ALL");
  const [onDutyStaff, setOnDutyStaff] = useState<OnDutyStaffItem[]>([]);
  const [isUserTyping, setIsUserTyping] = useState(false);

  const messagesEndRef = useRef<HTMLDivElement | null>(null);
  const typingTimeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const onNotifyRef = useRef(onNotify);
  onNotifyRef.current = onNotify;

  const selectedConvIdRef = useRef<number | null>(selectedConvId);
  selectedConvIdRef.current = selectedConvId;

  const userRef = useRef(user);
  userRef.current = user;

  const onDutyStaffRef = useRef<OnDutyStaffItem[]>(onDutyStaff);
  onDutyStaffRef.current = onDutyStaff;
  const onDutyLoadedRef = useRef(false);

  const hasLoadedOnceRef = useRef(false);

  const scrollToBottom = useCallback((smooth = true) => {
    messagesEndRef.current?.scrollIntoView({
      behavior: smooth ? "smooth" : "auto",
    });
  }, []);

  // Tải danh sách hội thoại
  const loadConversations = useCallback(async (showLoading = false) => {
    try {
      if (showLoading || !hasLoadedOnceRef.current) {
        setLoading(true);
      }
      const data = await fetchStaffConversations({
        status: statusFilter === "ALL" ? undefined : statusFilter,
        search: search.trim() || undefined,
      });
      setConversations(data);
      hasLoadedOnceRef.current = true;
    } catch (err) {
      console.error("Lỗi tải danh sách hội thoại:", err);
      onNotifyRef.current("Không thể tải danh sách cuộc trò chuyện.", "warning");
    } finally {
      setLoading(false);
    }
  }, [statusFilter, search]);

  const loadConversationsRef = useRef(loadConversations);
  loadConversationsRef.current = loadConversations;

  // Tải nhân viên trực
  useEffect(() => {
    fetchOnDutyStaff()
      .then((data) => {
        setOnDutyStaff(data);
        onDutyLoadedRef.current = true;
      })
      .catch((err) => {
        console.warn("Lỗi tải nhân viên trực:", err);
      });
  }, []);

  // Tải hội thoại khi filter/search thay đổi
  useEffect(() => {
    loadConversations();
  }, [loadConversations]);

  // Đồng bộ lại khi SignalR vừa kết nối / kết nối lại
  useEffect(() => {
    let firstCheck = true;
    return onHubConnectionChange((connected) => {
      if (firstCheck) {
        firstCheck = false;
        return;
      }
      if (!connected) return;
      loadConversationsRef.current();
      const curSelId = selectedConvIdRef.current;
      if (curSelId) {
        fetchConversationById(curSelId)
          .then((conv) => {
            if (selectedConvIdRef.current === curSelId) {
              setActiveConv(conv);
              setMessages(conv.messages || []);
            }
          })
          .catch(() => {});
      }
    });
  }, []);

  // Kết nối SignalR cho Staff
  useEffect(() => {
    let hubMounted = true;
    let attachedHub: Awaited<ReturnType<typeof startChatHub>> = null;

    const isMgrOrAdminUser = (role?: string | null) => {
      const normalized = (role || "").trim().toLowerCase();
      return (
        normalized === "admin" ||
        normalized === "manager" ||
        normalized === "departmentmanager" ||
        normalized === "department_manager" ||
        normalized === "quan-tri" ||
        normalized === "quan-ly" ||
        normalized === "quản trị viên" ||
        normalized === "quản lý" ||
        normalized === "quản lý đơn vị" ||
        normalized === "quản lý phòng"
      );
    };

    const handleNewSupportMessage = (data: {
      conversation: ChatConversationItem;
      message: ChatMessageItem;
    }) => {
      if (!hubMounted) return;
      const curSelId = selectedConvIdRef.current;
      const currentUser = userRef.current;
      const isMgrOrAdmin = isMgrOrAdminUser(currentUser?.role);

      // Khi 1 nhân viên đã tiếp nhận độc quyền thì ẩn cho các nhân viên khác (trừ Quản lý/Admin)
      if (
        !isMgrOrAdmin &&
        data.conversation.assignedStaffUserId &&
        data.conversation.assignedStaffUserId !== currentUser?.id
      ) {
        setConversations((prev) => prev.filter((c) => c.id !== data.conversation.id));
        if (curSelId === data.conversation.id) {
          setSelectedConvId(null);
          setActiveConv(null);
          setMessages([]);
          onNotifyRef.current("Cuộc trò chuyện này đã do cán bộ khác tiếp nhận độc quyền.", "info");
        }
        return;
      }

      // Nếu chưa được gán: nếu đã tải xong danh sách ca trực và đang không mở hội thoại này thì lọc theo ca trực
      if (
        !isMgrOrAdmin &&
        !data.conversation.assignedStaffUserId &&
        onDutyLoadedRef.current &&
        curSelId !== data.conversation.id
      ) {
        const isCurrentlyOnDuty = onDutyStaffRef.current.some(
          (s) => s.userId === currentUser?.id && s.isActiveShift
        );
        if (!isCurrentlyOnDuty) {
          return;
        }
      }

      setConversations((prev) => {
        const existingIndex = prev.findIndex((c) => c.id === data.conversation.id);
        if (existingIndex >= 0) {
          const updated = [...prev];
          const newUnread =
            curSelId === data.conversation.id
              ? 0
              : (data.conversation.unreadCount ?? (updated[existingIndex].unreadCount || 0) + 1);

          updated[existingIndex] = {
            ...updated[existingIndex],
            ...data.conversation,
            lastMessageContent: data.message.content,
            lastMessageTime: data.message.sentAt,
            status: "Open",
            unreadCount: newUnread,
          };
          return updated;
        }
        return [
          {
            ...data.conversation,
            lastMessageContent: data.message.content,
            lastMessageTime: data.message.sentAt,
            unreadCount: curSelId === data.conversation.id ? 0 : (data.conversation.unreadCount || 1),
          },
          ...prev,
        ];
      });

      if (curSelId === data.conversation.id) {
        setMessages((prev) => {
          if (prev.some((m) => m.id === data.message.id)) return prev;
          return [...prev, data.message];
        });
        scrollToBottom();
        markConversationAsRead(data.conversation.id).catch(() => {});
      } else {
        onNotifyRef.current(
          `Tin nhắn mới từ ${data.conversation.userName || "Sinh viên"}: "${data.message.content.slice(0, 30)}..."`,
          "info"
        );
      }
    };

    const handleReceiveMessage = (msg: ChatMessageItem) => {
      if (!hubMounted) return;
      const curSelId = selectedConvIdRef.current;

      if (curSelId === msg.chatConversationId) {
        setMessages((prev) => {
          if (prev.some((m) => m.id === msg.id)) return prev;
          return [...prev, msg];
        });
        scrollToBottom();
        if (!msg.isFromStaff) {
          markConversationAsRead(curSelId).catch(() => {});
        }
      }

      setConversations((prev) => {
        const idx = prev.findIndex((c) => c.id === msg.chatConversationId);
        if (idx < 0) return prev;
        const updated = [...prev];
        updated[idx] = {
          ...updated[idx],
          lastMessageContent: msg.content,
          lastMessageTime: msg.sentAt,
          unreadCount: curSelId === msg.chatConversationId ? 0 : updated[idx].unreadCount,
        };
        return updated;
      });
    };

    const handleConversationClosed = ({ conversationId }: { conversationId: number }) => {
      if (!hubMounted) return;
      setConversations((prev) =>
        prev.map((c) => (c.id === conversationId ? { ...c, status: "Closed" } : c))
      );
      if (selectedConvIdRef.current === conversationId) {
        setActiveConv((prev) => (prev ? { ...prev, status: "Closed" } : null));
      }
    };

    const handleConversationAssigned = (updatedConv: ChatConversationItem) => {
      if (!hubMounted) return;
      const curSelId = selectedConvIdRef.current;
      const currentUser = userRef.current;
      const isMgrOrAdmin = isMgrOrAdminUser(currentUser?.role);

      if (
        !isMgrOrAdmin &&
        updatedConv.assignedStaffUserId &&
        updatedConv.assignedStaffUserId !== currentUser?.id
      ) {
        setConversations((prev) => prev.filter((c) => c.id !== updatedConv.id));
        if (curSelId === updatedConv.id) {
          setSelectedConvId(null);
          setActiveConv(null);
          setMessages([]);
          onNotifyRef.current("Cuộc trò chuyện này đã được cán bộ khác tiếp nhận.", "info");
        }
        return;
      }

      setConversations((prev) =>
        prev.map((c) => (c.id === updatedConv.id ? { ...c, ...updatedConv } : c))
      );
      if (curSelId === updatedConv.id) {
        setActiveConv((prev) => (prev ? { ...prev, ...updatedConv } : updatedConv));
      }
    };

    const handleConversationDeleted = ({ conversationId }: { conversationId: number }) => {
      if (!hubMounted) return;
      setConversations((prev) => prev.filter((c) => c.id !== conversationId));
      if (selectedConvIdRef.current === conversationId) {
        setSelectedConvId(null);
        setActiveConv(null);
        setMessages([]);
      }
    };

    const handleUserTyping = (data: {
      conversationId: number;
      isStaff: boolean;
      isTyping: boolean;
    }) => {
      if (!hubMounted) return;
      const curSelId = selectedConvIdRef.current;
      if (curSelId === data.conversationId && !data.isStaff) {
        setIsUserTyping(data.isTyping);
        if (data.isTyping) scrollToBottom();
      }
    };

    async function initStaffHub() {
      try {
        const hub = await startChatHub();
        if (hub && hubMounted) {
          attachedHub = hub;
          hub.on("NewSupportMessage", handleNewSupportMessage);
          hub.on("ReceiveMessage", handleReceiveMessage);
          hub.on("ConversationClosed", handleConversationClosed);
          hub.on("ConversationAssigned", handleConversationAssigned);
          hub.on("ConversationDeleted", handleConversationDeleted);
          hub.on("UserTyping", handleUserTyping);
        }
      } catch (err) {
        console.warn("Lỗi kết nối Staff SignalR:", err);
      }
    }

    initStaffHub();

    return () => {
      hubMounted = false;
      if (attachedHub) {
        attachedHub.off("NewSupportMessage", handleNewSupportMessage);
        attachedHub.off("ReceiveMessage", handleReceiveMessage);
        attachedHub.off("ConversationClosed", handleConversationClosed);
        attachedHub.off("ConversationAssigned", handleConversationAssigned);
        attachedHub.off("ConversationDeleted", handleConversationDeleted);
        attachedHub.off("UserTyping", handleUserTyping);
      }
    };
  }, [scrollToBottom]);

  // Chọn một conversation để xem chi tiết
  const handleSelectConversation = async (convId: number) => {
    try {
      if (selectedConvId) {
        await leaveConversationGroup(selectedConvId).catch(() => { });
      }

      setSelectedConvId(convId);
      setLoadingConv(true);
      setIsUserTyping(false);

      const conv = await fetchConversationById(convId);
      setActiveConv(conv);
      setMessages(conv.messages || []);

      // Tham gia phòng SignalR của cuộc hội thoại
      await joinConversationGroup(convId);

      // Đánh dấu đã đọc trên server và trong state local
      markConversationAsRead(convId).catch(() => { });
      setConversations((prev) =>
        prev.map((c) => (c.id === convId ? { ...c, unreadCount: 0 } : c))
      );

      setTimeout(() => scrollToBottom(false), 80);
    } catch (err) {
      console.error("Lỗi chọn cuộc hội thoại:", err);
      onNotify("Không thể mở cuộc trò chuyện này.", "warning");
    } finally {
      setLoadingConv(false);
    }
  };

  // Tự động cuộn xuống khi có tin nhắn mới hoặc người dùng đang gõ
  useEffect(() => {
    scrollToBottom(true);
  }, [messages.length, isUserTyping, scrollToBottom]);

  // Gửi tin nhắn từ phía nhân viên trực ban
  const handleSendMessage = async (customText?: string) => {
    const textToSend = (customText ?? inputText).trim();
    if (!textToSend || !selectedConvId || isSending) return;
    if (activeConv?.status === "Closed") {
      onNotify("Phiên hỗ trợ này đã kết thúc, không thể gửi tin nhắn.", "warning");
      return;
    }

    try {
      setIsSending(true);
      if (!customText) {
        setInputText("");
      }

      sendHubTyping(selectedConvId, false).catch(() => { });

      const sentMsg = await sendHubMessage(selectedConvId, textToSend);

      if (sentMsg) {
        setMessages((prev) => {
          if (prev.some((m) => m.id === sentMsg.id)) return prev;
          return [...prev, sentMsg];
        });
      }

      // Cập nhật last message và cán bộ phụ trách trong danh sách bên trái
      setConversations((prev) =>
        prev.map((c) =>
          c.id === selectedConvId
            ? {
              ...c,
              assignedStaffUserId: c.assignedStaffUserId ?? user?.id,
              assignedStaffName: c.assignedStaffName ?? user?.fullName,
              assignedStaffCardCode: c.assignedStaffCardCode ?? user?.cardCode,
              lastMessageContent: textToSend,
              lastMessageTime: new Date().toISOString(),
              messages: sentMsg
                ? c.messages?.some((m) => m.id === sentMsg.id)
                  ? c.messages
                  : [...(c.messages || []), sentMsg]
                : c.messages,
            }
            : c
        )
      );

      setActiveConv((prev) =>
        prev && prev.id === selectedConvId
          ? {
            ...prev,
            assignedStaffUserId: prev.assignedStaffUserId ?? user?.id,
            assignedStaffName: prev.assignedStaffName ?? user?.fullName,
            assignedStaffCardCode: prev.assignedStaffCardCode ?? user?.cardCode,
          }
          : prev
      );

      scrollToBottom();
    } catch (err: any) {
      console.error("Lỗi gửi tin nhắn:", err);
      const errMsg =
        err.response?.data?.message ||
        err.response?.data?.title ||
        err.message ||
        "Gửi tin nhắn thất bại. Vui lòng thử lại.";
      onNotify(errMsg, "warning");
    } finally {
      setIsSending(false);
    }
  };

  const [isAssigning, setIsAssigning] = useState(false);

  // Tiếp nhận cuộc trò chuyện độc quyền
  const handleAssignConversation = async () => {
    if (!selectedConvId || isAssigning) return;
    try {
      setIsAssigning(true);
      const updated = await assignConversation(selectedConvId);
      setConversations((prev) =>
        prev.map((c) => (c.id === selectedConvId ? { ...c, ...updated } : c))
      );
      setActiveConv((prev) => (prev ? { ...prev, ...updated } : updated));
      onNotify("Bạn đã tiếp nhận hỗ trợ cuộc trò chuyện thành công.", "success");
    } catch (err: any) {
      console.error("Lỗi tiếp nhận cuộc trò chuyện:", err);
      const msg = err.response?.data?.message || "Không thể tiếp nhận cuộc trò chuyện.";
      onNotify(msg, "warning");
    } finally {
      setIsAssigning(false);
    }
  };

  // Đóng phiên hỗ trợ
  const handleCloseConversation = async () => {
    if (!selectedConvId) return;
    const isConfirmed = await confirm({
      title: "Xác nhận đóng phiên hỗ trợ",
      message: "Bạn có chắc chắn muốn đóng phiên hỗ trợ này không?",
      subMessage: "Phiên hỗ trợ sẽ chuyển sang trạng thái Đã đóng và sinh viên sẽ nhận được thông báo kết thúc.",
      confirmText: "Đóng phiên hỗ trợ",
      cancelText: "Tiếp tục hỗ trợ",
      type: "warning",
    });
    if (!isConfirmed) return;

    try {
      await closeConversation(selectedConvId);
      onNotify("Đã đóng phiên hỗ trợ thành công.", "success");

      setActiveConv((prev) => (prev ? { ...prev, status: "Closed" } : null));
      setConversations((prev) =>
        prev.map((c) => (c.id === selectedConvId ? { ...c, status: "Closed" } : c))
      );
    } catch (err) {
      console.error("Lỗi đóng phiên hỗ trợ:", err);
      onNotify("Không thể đóng phiên hỗ trợ.", "warning");
    }
  };

  // Xóa toàn bộ cuộc hội thoại (Dành cho Quản lý đơn vị hoặc Quản trị viên)
  const handleDeleteConversation = async (convId: number) => {
    const isConfirmed = await confirm({
      title: "Xác nhận xóa cuộc hội thoại",
      message: "Bạn có chắc chắn muốn xóa toàn bộ cuộc hội thoại này cùng tất cả tin nhắn liên quan?",
      subMessage: "Dữ liệu cuộc hội thoại sẽ bị xóa hoàn toàn khỏi hệ thống và không thể khôi phục.",
      confirmText: "Xác nhận xóa",
      cancelText: "Hủy bỏ",
      type: "danger",
    });
    if (!isConfirmed) return;

    try {
      await deleteConversation(convId);
      setConversations((prev) => prev.filter((c) => c.id !== convId));
      if (selectedConvId === convId) {
        setSelectedConvId(null);
        setActiveConv(null);
        setMessages([]);
      }
      onNotify("Đã xóa toàn bộ cuộc hội thoại thành công.", "info");
    } catch (err: any) {
      console.error("Lỗi xóa cuộc hội thoại:", err);
      const errorMsg =
        err.response?.data?.message ||
        err.response?.data?.title ||
        err.message ||
        "Không thể xóa cuộc hội thoại.";
      onNotify(errorMsg, "warning");
    }
  };

  const handleInputChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setInputText(e.target.value);
    if (!selectedConvId) return;

    sendHubTyping(selectedConvId, true).catch(() => { });
    if (typingTimeoutRef.current) clearTimeout(typingTimeoutRef.current);
    typingTimeoutRef.current = setTimeout(() => {
      if (selectedConvId) {
        sendHubTyping(selectedConvId, false).catch(() => { });
      }
    }, 1500);
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter" && !e.shiftKey) {
      e.preventDefault();
      handleSendMessage();
    }
  };

  const normalizedRole = (user?.role || "").trim().toLowerCase();
  const isAdmin = normalizedRole === "admin" || normalizedRole === "quan-tri" || normalizedRole === "quản trị viên";
  const isManager = normalizedRole === "manager" || normalizedRole === "quan-ly" || normalizedRole === "quản lý" || normalizedRole === "quản lý đơn vị" || normalizedRole === "departmentmanager";
  const isEmployee = normalizedRole === "employee" || normalizedRole === "nhan-vien" || normalizedRole === "nhân viên" || normalizedRole === "thủ thư";
  const isManagerOrAdmin = isAdmin || isManager;
  const canDeleteConversation = isAdmin || isManager || isEmployee;

  const myShift = onDutyStaff.find((s) => s.userId === user?.id);
  const isUserActuallyOnDuty = Boolean(myShift?.isActiveShift);
  const isUserOnDuty = isUserActuallyOnDuty || isManagerOrAdmin;

  const myAssignedCount = useMemo(() => {
    return conversations.filter((c) => c.assignedStaffUserId === user?.id).length;
  }, [conversations, user?.id]);

  const unassignedCount = useMemo(() => {
    return conversations.filter((c) => !c.assignedStaffUserId).length;
  }, [conversations]);

  const totalVisibleCount = useMemo(() => {
    if (isManagerOrAdmin) return conversations.length;
    return conversations.filter(
      (c) => c.assignedStaffUserId === user?.id || (!c.assignedStaffUserId && isUserOnDuty)
    ).length;
  }, [conversations, isManagerOrAdmin, user?.id, isUserOnDuty]);

  const displayedConversations = useMemo(() => {
    return conversations.filter((c) => {
      // QUY TẮC HIỂN THỊ CA TRỰC VÀ ẨN CUỘC HỘI THOẠI ĐÃ ĐƯỢC NHÂN VIÊN TIẾP NHẬN:
      // "Nếu có ca trực của nhân viên nào thì hiển thị cho nhân viên đó, khi nhân viên này nhận tin nhắn thì sẽ ẩn cho tất cả nhân viên khác trừ quản lý đơn vị, admin"
      if (!isManagerOrAdmin) {
        // Khi 1 nhân viên đã nhận tin nhắn / tiếp nhận: ẩn hoàn toàn đối với tất cả nhân viên khác
        if (c.assignedStaffUserId && c.assignedStaffUserId !== user?.id) {
          return false;
        }
        // Khi chưa có người nhận: chỉ hiển thị cho nhân viên đang có ca trực
        if (!c.assignedStaffUserId && !isUserOnDuty) {
          return false;
        }
      }

      if (assignmentFilter === "MINE") {
        return c.assignedStaffUserId === user?.id;
      }
      if (assignmentFilter === "UNASSIGNED") {
        return !c.assignedStaffUserId;
      }
      return true;
    });
  }, [conversations, assignmentFilter, user?.id, isManagerOrAdmin, isUserOnDuty]);

  function getAvatarColor(role?: string) {
    if (role === "Lecturer") return { bg: "#f3e8ff", text: "#7e22ce" };
    if (role === "Student") return { bg: "#dcfce7", text: "#15803d" };
    if (role === "Manager") return { bg: "#fef3c7", text: "#b45309" };
    return { bg: "#e0e7ff", text: "#3730a3" };
  }

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: "12px", width: "100%" }}>
      {/* ── TOP COMPACT STATUS STRIP ───────────────────────────── */}
      <div
        style={{
          display: "flex",
          alignItems: "center",
          justifyContent: "space-between",
          padding: "10px 18px",
          backgroundColor: "#ffffff",
          borderRadius: "12px",
          border: "1px solid #e2e8f0",
          boxShadow: "0 1px 3px rgba(0,0,0,0.04)",
          flexWrap: "wrap",
          gap: "10px",
        }}
      >
        <div style={{ display: "flex", alignItems: "center", gap: "12px" }}>
          <div
            style={{
              width: "36px",
              height: "36px",
              borderRadius: "10px",
              backgroundColor: "#eff6ff",
              color: "#2563eb",
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
            }}
          >
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
            </svg>
          </div>
          <div>
            <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>
              <span style={{ fontSize: "14px", fontWeight: 700, color: "#0f172a" }}>
                Bàn trực hỗ trợ Thư viện HUIT
              </span>
            </div>
            <div style={{ fontSize: "11.5px", color: "#64748b", marginTop: "1px" }}>
              Cán bộ: <strong>{user?.fullName || "Thủ thư trực ban"}</strong> ({user?.cardCode || "TV002"})
              {myShift && myShift.shiftTimeRange && myShift.shiftName !== "Chưa có ca trực hôm nay"
                ? ` • ${myShift.shiftName} (${myShift.shiftTimeRange})`
                : isUserActuallyOnDuty
                ? ` • ${myShift?.shiftName || "Đang trực"}`
                : ""}
            </div>
          </div>
        </div>

        <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>
          {isUserActuallyOnDuty ? (
            <span
              style={{
                backgroundColor: "#ecfdf5",
                color: "#166534",
                border: "1px solid #bbf7d0",
                padding: "5px 10px",
                borderRadius: "8px",
                fontSize: "12px",
                fontWeight: 600,
                display: "inline-flex",
                alignItems: "center",
                gap: "6px",
              }}
              title="Bạn đang trong ca trực hoạt động tại thời điểm này và được hệ thống phân công tiếp nhận hỗ trợ."
            >
              <span style={{ width: "7px", height: "7px", borderRadius: "50%", backgroundColor: "#16a34a" }} />
              <span>Đang trong ca trực • {myShift?.shiftName} ({myShift?.shiftTimeRange})</span>
            </span>
          ) : myShift && myShift.shiftTimeRange && myShift.shiftName !== "Chưa có ca trực hôm nay" ? (
            <span
              style={{
                backgroundColor: "#fffbeb",
                color: "#92400e",
                border: "1px solid #fde68a",
                padding: "5px 10px",
                borderRadius: "8px",
                fontSize: "12px",
                fontWeight: 600,
                display: "inline-flex",
                alignItems: "center",
                gap: "6px",
              }}
              title={`Lịch trực hôm nay của bạn là ${myShift.shiftName} (${myShift.shiftTimeRange}). Hiện tại chưa đến giờ trực hoặc đã qua ca trực.`}
            >
              <span style={{ width: "7px", height: "7px", borderRadius: "50%", backgroundColor: "#d97706" }} />
              <span>Chưa đến ca trực • {myShift.shiftName} ({myShift.shiftTimeRange})</span>
            </span>
          ) : isAdmin ? (
            <span
              style={{
                backgroundColor: "#f5f3ff",
                color: "#6b21a8",
                border: "1px solid #ddd6fe",
                padding: "5px 10px",
                borderRadius: "8px",
                fontSize: "12px",
                fontWeight: 600,
                display: "inline-flex",
                alignItems: "center",
                gap: "6px",
              }}
              title="Bạn đang đăng nhập với vai trò Quản trị viên (Toàn quyền giám sát hội thoại)."
            >
              <span style={{ width: "7px", height: "7px", borderRadius: "50%", backgroundColor: "#9333ea" }} />
              <span>Quản trị viên (Giám sát)</span>
            </span>
          ) : isManager ? (
            <span
              style={{
                backgroundColor: "#f5f3ff",
                color: "#6b21a8",
                border: "1px solid #ddd6fe",
                padding: "5px 10px",
                borderRadius: "8px",
                fontSize: "12px",
                fontWeight: 600,
                display: "inline-flex",
                alignItems: "center",
                gap: "6px",
              }}
              title="Bạn đang đăng nhập với vai trò Quản lý đơn vị (Quyền giám sát hội thoại)."
            >
              <span style={{ width: "7px", height: "7px", borderRadius: "50%", backgroundColor: "#9333ea" }} />
              <span>Quản lý đơn vị (Giám sát)</span>
            </span>
          ) : (
            <span
              style={{
                backgroundColor: "#f8fafc",
                color: "#64748b",
                border: "1px solid #e2e8f0",
                padding: "5px 10px",
                borderRadius: "8px",
                fontSize: "12px",
                fontWeight: 600,
                display: "inline-flex",
                alignItems: "center",
                gap: "6px",
              }}
              title="Bạn không có ca trực tại thời điểm hiện tại. Bạn chỉ có quyền theo dõi đoạn chat."
            >
              <span style={{ width: "7px", height: "7px", borderRadius: "50%", backgroundColor: "#94a3b8" }} />
              <span>Ngoài ca trực (Chỉ xem)</span>
            </span>
          )}

          <button
            type="button"
            onClick={() => loadConversations(true)}
            style={{
              padding: "6px 12px",
              borderRadius: "8px",
              border: "1px solid #cbd5e1",
              backgroundColor: "#ffffff",
              color: "#475569",
              cursor: "pointer",
              fontSize: "12px",
              fontWeight: 600,
              display: "flex",
              alignItems: "center",
              gap: "5px",
            }}
            title="Làm mới danh sách hội thoại"
          >
            <RefreshCwIcon size={14} />
            <span>Làm mới</span>
          </button>
        </div>
      </div>

      {/* ── MAIN WORKSPACE: UNIFIED DUAL PANE CHAT CONSOLE ──────────── */}
      <div
        style={{
          display: "flex",
          flexDirection: "row",
          height: "calc(100vh - 215px)",
          minHeight: "620px",
          backgroundColor: "#ffffff",
          borderRadius: "16px",
          border: "1px solid #e2e8f0",
          boxShadow: "0 4px 20px -2px rgba(15, 23, 42, 0.08)",
          overflow: "hidden",
        }}
      >
        {/* ── CỘT TRÁI (340px CỐ ĐỊNH): DANH SÁCH CUỘC HỘI THOẠI ─────────── */}
        <div
          style={{
            width: "340px",
            minWidth: "340px",
            maxWidth: "340px",
            flexShrink: 0,
            display: "flex",
            flexDirection: "column",
            borderRight: "1px solid #e2e8f0",
            backgroundColor: "#ffffff",
          }}
        >
          {/* Header tìm kiếm & Lọc */}
          <div style={{ padding: "14px 16px", borderBottom: "1px solid #e2e8f0", display: "flex", flexDirection: "column", gap: "10px", backgroundColor: "#f8fafc" }}>
            {/* Input Search */}
            <div style={{ position: "relative" }}>
              <span style={{ position: "absolute", left: "10px", top: "50%", transform: "translateY(-50%)", color: "#94a3b8" }}>
                <SearchIcon size={15} />
              </span>
              <input
                type="text"
                placeholder="Tìm theo MSSV, họ tên, email..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                style={{
                  width: "100%",
                  padding: "8px 10px 8px 32px",
                  borderRadius: "8px",
                  border: "1px solid #cbd5e1",
                  fontSize: "12.5px",
                  outline: "none",
                  backgroundColor: "#ffffff",
                  boxSizing: "border-box",
                }}
              />
            </div>

            {/* Bộ lọc trạng thái: Đang mở / Tất cả / Đã đóng */}
            <div style={{ display: "flex", gap: "4px", backgroundColor: "#e2e8f0", padding: "3px", borderRadius: "8px" }}>
              {(["Open", "ALL", "Closed"] as const).map((st) => {
                const label = st === "Open" ? "Đang mở" : st === "ALL" ? "Tất cả" : "Đã đóng";
                const isSelected = statusFilter === st;
                return (
                  <button
                    key={st}
                    type="button"
                    onClick={() => setStatusFilter(st)}
                    style={{
                      flex: 1,
                      padding: "5px 6px",
                      borderRadius: "6px",
                      border: "none",
                      backgroundColor: isSelected ? "#ffffff" : "transparent",
                      color: isSelected ? "#1d4ed8" : "#64748b",
                      fontSize: "11.5px",
                      fontWeight: isSelected ? 700 : 500,
                      cursor: "pointer",
                      boxShadow: isSelected ? "0 1px 3px rgba(0,0,0,0.08)" : "none",
                      transition: "all 0.15s ease",
                    }}
                  >
                    {label}
                  </button>
                );
              })}
            </div>

            {/* Bộ lọc phân công phụ trách độc quyền: Tất cả / Của tôi / Chờ nhận */}
            <div style={{ display: "flex", gap: "4px", backgroundColor: "#ffffff", padding: "2px", borderRadius: "8px", border: "1px solid #e2e8f0" }}>
              {(
                [
                  { key: "ALL", label: `Tất cả (${totalVisibleCount})` },
                  { key: "MINE", label: `Của tôi (${myAssignedCount})` },
                  { key: "UNASSIGNED", label: `Chờ nhận (${unassignedCount})` },
                ] as const
              ).map((tab) => {
                const isSelected = assignmentFilter === tab.key;
                return (
                  <button
                    key={tab.key}
                    type="button"
                    onClick={() => setAssignmentFilter(tab.key)}
                    style={{
                      flex: 1,
                      padding: "4px 6px",
                      borderRadius: "6px",
                      border: "none",
                      backgroundColor: isSelected ? "#eff6ff" : "transparent",
                      color: isSelected ? "#1d4ed8" : "#64748b",
                      fontSize: "11px",
                      fontWeight: isSelected ? 700 : 500,
                      cursor: "pointer",
                      transition: "all 0.15s ease",
                      whiteSpace: "nowrap",
                    }}
                  >
                    {tab.label}
                  </button>
                );
              })}
            </div>
          </div>

          {/* Danh sách các item cuộc trò chuyện */}
          <div style={{ flex: 1, overflowY: "auto", display: "flex", flexDirection: "column" }}>
            {loading ? (
              <div style={{ padding: "40px 20px", textAlign: "center", color: "#94a3b8", fontSize: "13px" }}>
                Đang tải danh sách hội thoại...
              </div>
            ) : displayedConversations.length === 0 ? (
              <div style={{ padding: "50px 20px", textAlign: "center", color: "#94a3b8" }}>
                <svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="#94a3b8" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" style={{ margin: "0 auto 8px", display: "block" }}>
                  <polyline points="22 12 16 12 14 15 10 15 8 12 2 12" />
                  <path d="M5.45 5.11L2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z" />
                </svg>
                <div style={{ fontSize: "13px", fontWeight: 600 }}>Không có cuộc trò chuyện nào</div>
                <div style={{ fontSize: "11.5px", marginTop: "4px" }}>
                  {assignmentFilter === "MINE"
                    ? "Bạn chưa phụ trách cuộc trò chuyện nào."
                    : assignmentFilter === "UNASSIGNED"
                      ? "Hiện không có cuộc hội thoại nào đang chờ tiếp nhận."
                      : "Khi người dùng gửi tin nhắn hỗ trợ, danh sách sẽ hiển thị tại đây."}
                </div>
              </div>
            ) : (
              displayedConversations.map((c) => {
                const isSelected = selectedConvId === c.id;
                const hasUnread = c.status !== "Closed" && (c.unreadCount || 0) > 0;
                const avatarStyle = getAvatarColor(c.userRole);
                const initial = c.userName ? c.userName.charAt(0).toUpperCase() : "U";

                return (
                  <div
                    key={c.id}
                    onClick={() => handleSelectConversation(c.id)}
                    style={{
                      padding: "12px 14px",
                      borderBottom: "1px solid #f1f5f9",
                      cursor: "pointer",
                      backgroundColor: isSelected
                        ? "#eff6ff"
                        : hasUnread
                          ? "#f8fafc"
                          : "#ffffff",
                      borderLeft: isSelected ? "4px solid #2563eb" : "4px solid transparent",
                      transition: "all 0.15s ease",
                      display: "flex",
                      alignItems: "flex-start",
                      gap: "10px",
                    }}
                    onMouseEnter={(e) => {
                      if (!isSelected) e.currentTarget.style.backgroundColor = "#f8fafc";
                    }}
                    onMouseLeave={(e) => {
                      if (!isSelected) {
                        e.currentTarget.style.backgroundColor = hasUnread ? "#f8fafc" : "#ffffff";
                      }
                    }}
                  >
                    {/* Avatar circle */}
                    <div
                      style={{
                        width: "36px",
                        height: "36px",
                        borderRadius: "50%",
                        backgroundColor: avatarStyle.bg,
                        color: avatarStyle.text,
                        display: "flex",
                        alignItems: "center",
                        justifyContent: "center",
                        fontWeight: 700,
                        fontSize: "13px",
                        flexShrink: 0,
                        marginTop: "2px",
                      }}
                    >
                      {initial}
                    </div>

                    {/* Content */}
                    <div style={{ flex: 1, minWidth: 0 }}>
                      <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginBottom: "2px" }}>
                        <span style={{ fontWeight: 700, fontSize: "13px", color: isSelected ? "#1d4ed8" : "#0f172a", overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
                          {c.userName || "Người dùng"}
                        </span>
                        <span style={{ fontSize: "10.5px", color: "#94a3b8", flexShrink: 0, marginLeft: "6px" }}>
                          {c.lastMessageTime ? formatTime24h(c.lastMessageTime) : ""}
                        </span>
                      </div>

                      <div style={{ display: "flex", alignItems: "center", gap: "5px", marginBottom: "3px", flexWrap: "wrap" }}>
                        <span
                          style={{
                            backgroundColor: "#f1f5f9",
                            color: "#475569",
                            fontSize: "9.5px",
                            padding: "1px 5px",
                            borderRadius: "4px",
                            fontWeight: 600,
                          }}
                        >
                          {c.userCardCode}
                        </span>
                        <span
                          style={{
                            backgroundColor:
                              c.userRole === "Lecturer"
                                ? "#f3e8ff"
                                : c.userRole === "Student"
                                  ? "#ecfdf5"
                                  : "#e0f2fe",
                            color:
                              c.userRole === "Lecturer"
                                ? "#7e22ce"
                                : c.userRole === "Student"
                                  ? "#047857"
                                  : "#0369a1",
                            fontSize: "9.5px",
                            padding: "1px 5px",
                            borderRadius: "4px",
                            fontWeight: 600,
                          }}
                        >
                          {formatRole(c.userRole)}
                        </span>
                        {/* Phân công độc quyền */}
                        {c.assignedStaffUserId === user?.id ? (
                          <span
                            style={{
                              backgroundColor: "#dbeafe",
                              color: "#1e40af",
                              fontSize: "9.5px",
                              padding: "1px 5px",
                              borderRadius: "4px",
                              fontWeight: 700,
                              display: "inline-flex",
                              alignItems: "center",
                              gap: "3px",
                            }}
                          >
                            <span style={{ width: "5px", height: "5px", borderRadius: "50%", backgroundColor: "#2563eb" }} />
                            Bạn phụ trách
                          </span>
                        ) : c.assignedStaffUserId ? (
                          <span
                            style={{
                              backgroundColor: "#fef3c7",
                              color: "#92400e",
                              fontSize: "9.5px",
                              padding: "1px 5px",
                              borderRadius: "4px",
                              fontWeight: 600,
                              display: "inline-flex",
                              alignItems: "center",
                              gap: "3px",
                            }}
                            title={`Cán bộ phụ trách: ${c.assignedStaffName || "Cán bộ khác"}`}
                          >

                          </span>
                        ) : (
                          <span
                            style={{
                              backgroundColor: "#f8fafc",
                              color: "#64748b",
                              border: "1px solid #cbd5e1",
                              fontSize: "9px",
                              padding: "1px 4px",
                              borderRadius: "4px",
                              fontWeight: 500,
                            }}
                          >
                            ○ Chờ nhận
                          </span>
                        )}
                        {c.departmentName && (
                          <span style={{ fontSize: "10.5px", color: "#64748b", overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap", maxWidth: "120px" }}>
                            {c.departmentName}
                          </span>
                        )}
                      </div>

                      <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: "6px" }}>
                        <p
                          style={{
                            margin: 0,
                            fontSize: "11.5px",
                            color: hasUnread ? "#0f172a" : "#64748b",
                            fontWeight: hasUnread ? 600 : 400,
                            overflow: "hidden",
                            textOverflow: "ellipsis",
                            whiteSpace: "nowrap",
                            flex: 1,
                          }}
                        >
                          {c.lastMessageContent || "Bắt đầu cuộc trò chuyện..."}
                        </p>

                        <div style={{ display: "flex", alignItems: "center", gap: "4px", flexShrink: 0 }}>
                          {hasUnread && (
                            <span
                              style={{
                                backgroundColor: "#ef4444",
                                color: "#ffffff",
                                borderRadius: "10px",
                                padding: "1px 6px",
                                fontSize: "10px",
                                fontWeight: 700,
                              }}
                            >
                              {c.unreadCount}
                            </span>
                          )}
                          {canDeleteConversation && (
                            <button
                              type="button"
                              onClick={(e) => {
                                e.stopPropagation();
                                handleDeleteConversation(c.id);
                              }}
                              title="Xóa cuộc hội thoại này"
                              style={{
                                border: "none",
                                background: "transparent",
                                color: "#94a3b8",
                                cursor: "pointer",
                                padding: "2px",
                                borderRadius: "4px",
                                display: "inline-flex",
                                alignItems: "center",
                              }}
                              onMouseEnter={(ev) => (ev.currentTarget.style.color = "#dc2626")}
                              onMouseLeave={(ev) => (ev.currentTarget.style.color = "#94a3b8")}
                            >
                              <TrashIcon size={12} />
                            </button>
                          )}
                        </div>
                      </div>
                    </div>
                  </div>
                );
              })
            )}
          </div>
        </div>

        {/* ── CỘT PHẢI (FLEX 1): KHUNG CHAT CHI TIẾT ─────────────────────── */}
        <div style={{ flex: 1, minWidth: 0, display: "flex", flexDirection: "column", height: "100%", backgroundColor: "#f8fafc" }}>
          {!activeConv ? (
            <div
              style={{
                flex: 1,
                display: "flex",
                flexDirection: "column",
                alignItems: "center",
                justifyContent: "center",
                color: "#94a3b8",
                padding: "40px",
                textAlign: "center",
              }}
            >
              <div
                style={{
                  width: "64px",
                  height: "64px",
                  borderRadius: "50%",
                  backgroundColor: "#eff6ff",
                  color: "#2563eb",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  marginBottom: "16px",
                  boxShadow: "0 4px 12px rgba(37, 99, 235, 0.1)",
                }}
              >
                <svg width="30" height="30" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
                </svg>
              </div>
              <h3 style={{ fontSize: "16px", fontWeight: 700, color: "#334155", margin: "0 0 6px 0" }}>
                Chưa chọn cuộc trò chuyện
              </h3>
              <p style={{ maxWidth: "380px", fontSize: "12.5px", lineHeight: 1.5, margin: 0, color: "#64748b" }}>
                Vui lòng chọn một cuộc trò chuyện từ danh sách bên trái để xem nội dung và phản hồi trực tiếp cho người dùng.
              </p>
            </div>
          ) : (
            <>
              {/* TOP HEADER CỦA CONVERSATION */}
              <div
                style={{
                  padding: "12px 20px",
                  borderBottom: "1px solid #e2e8f0",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "space-between",
                  backgroundColor: "#ffffff",
                  flexShrink: 0,
                }}
              >
                <div style={{ display: "flex", alignItems: "center", gap: "12px" }}>
                  <div
                    style={{
                      width: "42px",
                      height: "42px",
                      borderRadius: "50%",
                      backgroundImage: "linear-gradient(135deg, #1e40af 0%, #3b82f6 100%)",
                      color: "#ffffff",
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                      fontWeight: 700,
                      fontSize: "15px",
                      boxShadow: "0 2px 6px rgba(30, 64, 175, 0.25)",
                    }}
                  >
                    {activeConv.userName ? activeConv.userName.charAt(0).toUpperCase() : "U"}
                  </div>

                  <div>
                    <div style={{ display: "flex", alignItems: "center", gap: "8px", flexWrap: "wrap" }}>
                      <span style={{ fontWeight: 700, fontSize: "15px", color: "#0f172a" }}>
                        {activeConv.userName}
                      </span>
                      <span
                        style={{
                          backgroundColor:
                            activeConv.userRole === "Lecturer"
                              ? "#f3e8ff"
                              : activeConv.userRole === "Student"
                                ? "#ecfdf5"
                                : "#e0f2fe",
                          color:
                            activeConv.userRole === "Lecturer"
                              ? "#7e22ce"
                              : activeConv.userRole === "Student"
                                ? "#047857"
                                : "#0369a1",
                          fontSize: "11px",
                          fontWeight: 600,
                          padding: "2px 8px",
                          borderRadius: "10px",
                        }}
                      >
                        {formatRole(activeConv.userRole)}
                      </span>
                      <span
                        style={{
                          backgroundColor: activeConv.status === "Open" ? "#ecfdf5" : "#f1f5f9",
                          color: activeConv.status === "Open" ? "#15803d" : "#64748b",
                          fontSize: "11px",
                          fontWeight: 600,
                          padding: "2px 8px",
                          borderRadius: "10px",
                          display: "inline-flex",
                          alignItems: "center",
                          gap: "5px",
                        }}
                      >
                        <span style={{ width: "6px", height: "6px", borderRadius: "50%", backgroundColor: activeConv.status === "Open" ? "#16a34a" : "#94a3b8" }} />
                        {activeConv.status === "Open" ? "Đang mở" : "Đã kết thúc"}
                      </span>

                      {/* Trạng thái phân công phụ trách độc quyền */}
                      {activeConv.assignedStaffUserId ? (
                        <span
                          style={{
                            backgroundColor: activeConv.assignedStaffUserId === user?.id ? "#dbeafe" : "#fef3c7",
                            color: activeConv.assignedStaffUserId === user?.id ? "#1e40af" : "#92400e",
                            border: `1px solid ${activeConv.assignedStaffUserId === user?.id ? "#bfdbfe" : "#fde68a"}`,
                            fontSize: "11px",
                            fontWeight: 600,
                            padding: "2px 8px",
                            borderRadius: "10px",
                            display: "inline-flex",
                            alignItems: "center",
                            gap: "5px",
                          }}
                        >
                          {activeConv.assignedStaffUserId === user?.id ? (
                            <>
                              <span style={{ width: "6px", height: "6px", borderRadius: "50%", backgroundColor: "#2563eb" }} />
                              <span>Bạn phụ trách</span>
                            </>
                          ) : (
                            <>

                            </>
                          )}
                        </span>
                      ) : (
                        <span
                          style={{
                            backgroundColor: "#f1f5f9",
                            color: "#475569",
                            border: "1px solid #cbd5e1",
                            fontSize: "11px",
                            fontWeight: 600,
                            padding: "2px 8px",
                            borderRadius: "10px",
                            display: "inline-flex",
                            alignItems: "center",
                            gap: "5px",
                          }}
                        >
                          <span>○</span>
                          <span>Chờ cán bộ tiếp nhận</span>
                        </span>
                      )}
                    </div>

                    <div style={{ fontSize: "11.5px", color: "#64748b", marginTop: "2px", display: "flex", gap: "10px", flexWrap: "wrap" }}>
                      <span>Mã: <strong>{activeConv.userCardCode}</strong></span>
                      {activeConv.departmentName && <span>Khoa: <strong>{activeConv.departmentName}</strong></span>}
                      {activeConv.userEmail && <span>Email: <strong>{activeConv.userEmail}</strong></span>}
                    </div>
                  </div>
                </div>

                {/* NÚT THAO TÁC */}
                <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>
                  {activeConv.status === "Open" && !activeConv.assignedStaffUserId && (isUserActuallyOnDuty || isManagerOrAdmin) && (
                    <button
                      type="button"
                      onClick={handleAssignConversation}
                      disabled={isAssigning}
                      style={{
                        padding: "6px 14px",
                        borderRadius: "8px",
                        backgroundColor: "#2563eb",
                        color: "#ffffff",
                        border: "none",
                        fontSize: "12px",
                        fontWeight: 600,
                        cursor: isAssigning ? "not-allowed" : "pointer",
                        display: "flex",
                        alignItems: "center",
                        gap: "6px",
                        boxShadow: "0 1px 3px rgba(37,99,235,0.25)",
                        transition: "all 0.15s ease",
                      }}
                      title="Tiếp nhận hỗ trợ cuộc trò chuyện này"
                    >
                      <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                        <polyline points="20 6 9 17 4 12" />
                      </svg>
                      <span>{isAssigning ? "Đang nhận..." : "Tiếp nhận hỗ trợ"}</span>
                    </button>
                  )}

                  {activeConv.status === "Open" && (activeConv.assignedStaffUserId === user?.id || isAdmin) && (
                    <button
                      type="button"
                      onClick={handleCloseConversation}
                      style={{
                        padding: "6px 12px",
                        borderRadius: "8px",
                        backgroundColor: "#fef2f2",
                        color: "#dc2626",
                        border: "1px solid #fecaca",
                        fontSize: "12px",
                        fontWeight: 600,
                        cursor: "pointer",
                        display: "flex",
                        alignItems: "center",
                        gap: "5px",
                        transition: "all 0.15s ease",
                      }}
                      onMouseEnter={(e) => (e.currentTarget.style.backgroundColor = "#fee2e2")}
                      onMouseLeave={(e) => (e.currentTarget.style.backgroundColor = "#fef2f2")}
                    >
                      <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round">
                        <line x1="18" y1="6" x2="6" y2="18" />
                        <line x1="6" y1="6" x2="18" y2="18" />
                      </svg>
                      <span>Kết thúc hỗ trợ</span>
                    </button>
                  )}

                  {canDeleteConversation && (
                    <button
                      type="button"
                      onClick={() => handleDeleteConversation(activeConv.id)}
                      style={{
                        padding: "6px 12px",
                        borderRadius: "8px",
                        backgroundColor: "#ffffff",
                        color: "#64748b",
                        border: "1px solid #cbd5e1",
                        fontSize: "12px",
                        fontWeight: 600,
                        cursor: "pointer",
                        display: "flex",
                        alignItems: "center",
                        gap: "5px",
                        transition: "all 0.15s ease",
                      }}
                      title="Xóa toàn bộ cuộc hội thoại này"
                      onMouseEnter={(e) => {
                        e.currentTarget.style.color = "#dc2626";
                        e.currentTarget.style.borderColor = "#fecaca";
                        e.currentTarget.style.backgroundColor = "#fff1f2";
                      }}
                      onMouseLeave={(e) => {
                        e.currentTarget.style.color = "#64748b";
                        e.currentTarget.style.borderColor = "#cbd5e1";
                        e.currentTarget.style.backgroundColor = "#ffffff";
                      }}
                    >
                      <TrashIcon size={12} />
                      <span>Xóa</span>
                    </button>
                  )}
                </div>
              </div>

              {/* KHU VỰC TIN NHẮN */}
              <div
                style={{
                  flex: 1,
                  padding: "20px 24px",
                  overflowY: "auto",
                  display: "flex",
                  flexDirection: "column",
                  gap: "14px",
                  backgroundColor: "#f8fafc",
                }}
              >
                {loadingConv ? (
                  <div style={{ textAlign: "center", color: "#94a3b8", padding: "40px", fontSize: "13px" }}>
                    Đang tải lịch sử tin nhắn...
                  </div>
                ) : (
                  messages.map((m) => {
                    const isStaffSide = m.isFromStaff; // Tin cán bộ/nhân sự hiển thị bên phải, tin độc giả bên trái
                    const isActuallyMe = Boolean(
                      user && (
                        (m.userId && Number(m.userId) === Number(user.id)) ||
                        (m.senderCardCode && user.cardCode === m.senderCardCode)
                      )
                    );

                    // Sử dụng formatRole chuẩn toàn hệ thống (Admin -> Quản trị viên, Manager -> Quản lý đơn vị, Employee -> Nhân viên...)
                    const roleDisplay = formatRole(m.senderRole || (m.isFromStaff ? (user?.role || "Employee") : activeConv?.userRole));

                    const senderDisplayName = isActuallyMe ? "Bạn" : (m.senderName || (m.isFromStaff ? "Cán bộ trực" : "Người dùng"));
                    const initial = m.senderName ? m.senderName.charAt(0).toUpperCase() : (isStaffSide ? "C" : "U");
                    const myInitial = user?.fullName ? user.fullName.charAt(0).toUpperCase() : "T";
                    const avatarLetter = isActuallyMe ? myInitial : initial;
                    const avatarStyle = getAvatarColor(m.senderRole || activeConv?.userRole);

                    return (
                      <div
                        key={m.id || `${m.userId}-${m.sentAt}`}
                        style={{
                          display: "flex",
                          flexDirection: isStaffSide ? "row-reverse" : "row",
                          alignItems: "flex-start",
                          gap: "10px",
                        }}
                      >
                        {/* Avatar tròn */}
                        <div
                          style={{
                            width: "32px",
                            height: "32px",
                            borderRadius: "50%",
                            backgroundColor: isStaffSide ? "#1d4ed8" : avatarStyle.bg,
                            color: isStaffSide ? "#ffffff" : avatarStyle.text,
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            fontWeight: 700,
                            fontSize: "12px",
                            flexShrink: 0,
                            boxShadow: "0 1px 3px rgba(0,0,0,0.08)",
                          }}
                        >
                          {avatarLetter}
                        </div>

                        {/* Nội dung tin nhắn + header */}
                        <div
                          style={{
                            display: "flex",
                            flexDirection: "column",
                            alignItems: isStaffSide ? "flex-end" : "flex-start",
                            maxWidth: "70%",
                          }}
                        >
                          <div
                            style={{
                              fontSize: "11px",
                              fontWeight: 600,
                              color: isStaffSide ? "#1d4ed8" : "#334155",
                              display: "flex",
                              alignItems: "center",
                              gap: "6px",
                              marginBottom: "3px",
                            }}
                          >
                            <span>{senderDisplayName}</span>
                            <span
                              style={{
                                backgroundColor: isStaffSide
                                  ? "#dbeafe"
                                  : m.senderRole === "Lecturer"
                                    ? "#f3e8ff"
                                    : "#ecfdf5",
                                color: isStaffSide
                                  ? "#1e40af"
                                  : m.senderRole === "Lecturer"
                                    ? "#7e22ce"
                                    : "#047857",
                                fontSize: "9px",
                                padding: "1px 6px",
                                borderRadius: "4px",
                                fontWeight: 600,
                              }}
                            >
                              {roleDisplay}
                            </span>
                          </div>

                          {/* Bong bóng tin nhắn */}
                          <div
                            style={{
                              padding: "10px 15px",
                              borderRadius: isStaffSide
                                ? "16px 16px 4px 16px"
                                : "16px 16px 16px 4px",
                              backgroundColor: isStaffSide ? "#1d4ed8" : "#ffffff",
                              backgroundImage: isStaffSide
                                ? "linear-gradient(135deg, #1d4ed8 0%, #2563eb 100%)"
                                : "none",
                              color: isStaffSide ? "#ffffff" : "#0f172a",
                              fontSize: "13px",
                              lineHeight: 1.5,
                              boxShadow: isStaffSide
                                ? "0 2px 8px rgba(37, 99, 235, 0.25)"
                                : "0 1px 4px rgba(0, 0, 0, 0.05)",
                              border: isStaffSide ? "none" : "1px solid #e2e8f0",
                              wordBreak: "break-word",
                            }}
                          >
                            {m.content}
                          </div>

                          {/* Thời gian gửi */}
                          <span
                            style={{
                              fontSize: "10px",
                              color: "#94a3b8",
                              marginTop: "3px",
                              padding: "0 2px",
                            }}
                          >
                            {formatTime24h(m.sentAt)}
                          </span>
                        </div>
                      </div>
                    );
                  })
                )}

                {/* Trạng thái người dùng đang gõ */}
                {isUserTyping && (
                  <div style={{ fontSize: "11px", color: "#64748b", fontStyle: "italic", marginLeft: "42px", display: "flex", alignItems: "center", gap: "6px" }}>
                    <span style={{ display: "inline-flex", gap: "3px" }}>
                      <span style={{ width: "4px", height: "4px", borderRadius: "50%", backgroundColor: "#94a3b8" }} />
                      <span style={{ width: "4px", height: "4px", borderRadius: "50%", backgroundColor: "#94a3b8" }} />
                      <span style={{ width: "4px", height: "4px", borderRadius: "50%", backgroundColor: "#94a3b8" }} />
                    </span>
                    <span>{activeConv?.userRole === "Lecturer" ? "Giảng viên" : "Sinh viên"} đang soạn tin...</span>
                  </div>
                )}

                <div ref={messagesEndRef} />
              </div>

              {/* PHIÊN HỖ TRỢ ĐÃ KẾT THÚC / BỊ KHÓA ĐỘC QUYỀN / NGOÀI CA TRỰC */}
              {activeConv.status === "Closed" ? (
                <div
                  style={{
                    padding: "16px 20px",
                    backgroundColor: "#f8fafc",
                    borderTop: "1px solid #e2e8f0",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    gap: "8px",
                    color: "#64748b",
                    fontSize: "13px",
                    fontWeight: 500,
                  }}
                >
                  <BanIcon size={16} className="text-slate-400" />
                  <span>Phiên hỗ trợ này đã kết thúc. Không thể gửi thêm tin nhắn.</span>
                </div>
              ) : activeConv.assignedStaffUserId && activeConv.assignedStaffUserId !== user?.id && !isAdmin ? (
                <div
                  style={{
                    padding: "16px 20px",
                    backgroundColor: "#fffbeb",
                    borderTop: "1px solid #fef3c7",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    gap: "10px",
                    color: "#92400e",
                    fontSize: "13px",
                    fontWeight: 600,
                  }}
                >
                  <BanIcon size={18} className="text-amber-600" />
                  <span>
                    Đoạn chat này đang do cán bộ <strong>{activeConv.assignedStaffName || "khác"}</strong> phụ trách. Bạn chỉ có quyền xem, không thể can thiệp vào đoạn chat này.
                  </span>
                </div>
              ) : !isUserOnDuty && !isAdmin && !activeConv.assignedStaffUserId ? (
                <div
                  style={{
                    padding: "16px 20px",
                    backgroundColor: "#f8fafc",
                    borderTop: "1px solid #e2e8f0",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    gap: "8px",
                    color: "#64748b",
                    fontSize: "13px",
                    fontWeight: 500,
                  }}
                >
                  <AlertTriangleIcon size={16} className="text-amber-500" />
                  <span>Bạn hiện không trong ca trực. Chỉ nhân viên đang có ca trực mới được tiếp nhận cuộc trò chuyện này.</span>
                </div>
              ) : (
                <>
                  {/* KHAY GỢI Ý TRẢ LỜI NHANH (CANNED RESPONSES) */}
                  <div
                    style={{
                      padding: "8px 18px",
                      backgroundColor: "#ffffff",
                      borderTop: "1px solid #f1f5f9",
                      display: "flex",
                      gap: "8px",
                      overflowX: "auto",
                      whiteSpace: "nowrap",
                    }}
                  >
                    {[
                      "Chào bạn! Mình có thể hỗ trợ gì cho bạn?",
                      "Yêu cầu mượn phòng đã được kiểm tra và duyệt thành công.",
                      "Thiết bị phòng đã được nhân viên kiểm tra đầy đủ.",
                      "Cảm ơn bạn đã liên hệ thư viện HUIT!",
                    ].map((quickText) => (
                      <button
                        key={quickText}
                        type="button"
                        onClick={() => handleSendMessage(quickText)}
                        style={{
                          backgroundColor: "#f8fafc",
                          border: "1px solid #e2e8f0",
                          borderRadius: "14px",
                          padding: "4px 10px",
                          fontSize: "11px",
                          color: "#334155",
                          cursor: "pointer",
                          whiteSpace: "nowrap",
                          display: "inline-flex",
                          alignItems: "center",
                          gap: "5px",
                          flexShrink: 0,
                          transition: "all 0.15s ease",
                        }}
                        onMouseEnter={(e) => {
                          e.currentTarget.style.backgroundColor = "#eff6ff";
                          e.currentTarget.style.borderColor = "#bfdbfe";
                          e.currentTarget.style.color = "#1d4ed8";
                        }}
                        onMouseLeave={(e) => {
                          e.currentTarget.style.backgroundColor = "#f8fafc";
                          e.currentTarget.style.borderColor = "#e2e8f0";
                          e.currentTarget.style.color = "#334155";
                        }}
                      >
                        <ChatIcon size={13} style={{ flexShrink: 0 }} /> <span>{quickText}</span>
                      </button>
                    ))}
                  </div>

                  {/* THANH NHẬP LIỆU PHẢN HỒI */}
                  <div
                    style={{
                      padding: "12px 18px",
                      backgroundColor: "#ffffff",
                      borderTop: "1px solid #e2e8f0",
                      display: "flex",
                      alignItems: "center",
                      gap: "10px",
                    }}
                  >
                    <input
                      type="text"
                      placeholder="Nhập nội dung phản hồi... (Nhấn Enter để gửi)"
                      value={inputText}
                      onChange={handleInputChange}
                      onKeyDown={handleKeyDown}
                      disabled={isSending}
                      style={{
                        flex: 1,
                        padding: "10px 16px",
                        borderRadius: "22px",
                        border: "1.5px solid #cbd5e1",
                        fontSize: "13px",
                        outline: "none",
                        transition: "border-color 0.15s ease",
                      }}
                      onFocus={(e) => (e.target.style.borderColor = "#2563eb")}
                      onBlur={(e) => (e.target.style.borderColor = "#cbd5e1")}
                    />

                    <button
                      type="button"
                      onClick={() => handleSendMessage()}
                      disabled={!inputText.trim() || isSending}
                      style={{
                        padding: "10px 18px",
                        borderRadius: "22px",
                        backgroundColor: inputText.trim() ? "#1d4ed8" : "#e2e8f0",
                        color: inputText.trim() ? "#ffffff" : "#94a3b8",
                        border: "none",
                        fontSize: "13px",
                        fontWeight: 600,
                        cursor: inputText.trim() ? "pointer" : "default",
                        display: "flex",
                        alignItems: "center",
                        gap: "6px",
                        transition: "all 0.15s ease",
                        boxShadow: inputText.trim() ? "0 2px 6px rgba(29, 78, 216, 0.25)" : "none",
                      }}
                      onMouseEnter={(e) => {
                        if (inputText.trim()) e.currentTarget.style.backgroundColor = "#1e40af";
                      }}
                      onMouseLeave={(e) => {
                        if (inputText.trim()) e.currentTarget.style.backgroundColor = "#1d4ed8";
                      }}
                    >
                      <span>Gửi</span>
                      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round">
                        <line x1="22" y1="2" x2="11" y2="13" />
                        <polygon points="22 2 15 22 11 13 2 9 22 2" />
                      </svg>
                    </button>
                  </div>
                </>
              )}
            </>
          )}
        </div>
      </div>
    </div>
  );
}
