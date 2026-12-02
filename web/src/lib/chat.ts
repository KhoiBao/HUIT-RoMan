import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from "@microsoft/signalr";
import { api, API_BASE_URL, TOKEN_KEY } from "./api";

export interface ChatMessageItem {
  id: number;
  chatConversationId: number;
  userId: number;
  senderName: string;
  senderCardCode: string;
  senderRole: string;
  isFromStaff: boolean;
  content: string;
  sentAt: string;
  isRead: boolean;
}

export interface ChatConversationItem {
  id: number;
  userId: number;
  userName: string;
  userCardCode: string;
  userEmail: string;
  departmentName?: string;
  userRole?: string;
  startTime: string;
  endTime?: string;
  status: "Open" | "Closed" | string;
  assignedStaffUserId?: number | null;
  assignedStaffName?: string | null;
  assignedStaffCardCode?: string | null;
  assignedStaffRole?: string | null;
  assignedStaffPosition?: string | null;
  assignedStaffShiftName?: string | null;
  lastMessageContent?: string;
  lastMessageTime?: string;
  unreadCount: number;
  messages: ChatMessageItem[];
}

export interface OnDutyStaffItem {
  employeeId: number;
  userId: number;
  code: string;
  fullName: string;
  position: string;
  departmentId?: number;
  departmentName: string;
  role?: string;
  shiftName: string;
  shiftTimeRange: string;
  isActiveShift: boolean;
  isOnline: boolean;
}

export interface SendMessagePayload {
  conversationId: number;
  content: string;
}

// ─────────────────────────────────────────────────────────────────
// SIGNALR CLIENT CONNECTION SINGLETON
// ─────────────────────────────────────────────────────────────────
let hubConnection: HubConnection | null = null;
let startPromise: Promise<HubConnection | null> | null = null;
let stopPromise: Promise<void> | null = null;
const joinedConversations = new Set<number>();
const connectionListeners = new Set<(connected: boolean) => void>();

function notifyConnectionState(connected: boolean): void {
  connectionListeners.forEach((listener) => {
    try {
      listener(connected);
    } catch {
      // Ignore listener error
    }
  });
}

export function onHubConnectionChange(listener: (connected: boolean) => void): () => void {
  connectionListeners.add(listener);
  listener(hubConnection?.state === HubConnectionState.Connected);
  return () => {
    connectionListeners.delete(listener);
  };
}

function getToken(): string {
  return (
    localStorage.getItem(TOKEN_KEY) ??
    sessionStorage.getItem(TOKEN_KEY) ??
    ""
  );
}

export function getChatHubConnection(): HubConnection {
  if (hubConnection) {
    return hubConnection;
  }

  hubConnection = new HubConnectionBuilder()
    .withUrl(`${API_BASE_URL}/hubs/chat`, {
      accessTokenFactory: () => getToken(),
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .configureLogging(LogLevel.Warning)
    .build();

  hubConnection.onreconnecting(() => {
    notifyConnectionState(false);
  });

  hubConnection.onreconnected(async () => {
    notifyConnectionState(true);
    for (const convId of joinedConversations) {
      try {
        if (hubConnection?.state === HubConnectionState.Connected) {
          await hubConnection.invoke("JoinConversation", convId);
        }
      } catch {
        // Ignore rejoin error
      }
    }
  });

  hubConnection.onclose((error) => {
    notifyConnectionState(false);
    if (error) {
      console.warn("[SignalR Chat] Kết nối đóng do lỗi:", error);
    }
  });

  const noop = () => {};
  const events = [
    "ConnectedSuccess", "connectedsuccess",
    "JoinedConversation", "joinedconversation",
    "MessagesMarkedAsRead", "messagesmarkedasread",
    "NewSupportMessage", "newsupportmessage",
    "ReceiveMessage", "receivemessage",
    "UserTyping", "usertyping",
    "ConversationClosed", "conversationclosed",
    "ConversationReopened", "conversationreopened",
    "ConversationAssigned", "conversationassigned",
    "ConversationDeleted", "conversationdeleted",
    "MessageDeleted", "messagedeleted",
    "ErrorMessage", "errormessage",
  ];
  events.forEach((evt) => hubConnection?.on(evt, noop));

  return hubConnection;
}

export async function startChatHub(): Promise<HubConnection | null> {
  if (stopPromise) {
    await stopPromise.catch(() => {});
  }

  const token = getToken();
  if (!token) return null;

  const connection = getChatHubConnection();
  if (connection.state === HubConnectionState.Connected) {
    notifyConnectionState(true);
    return connection;
  }

  if (startPromise) {
    return await startPromise;
  }

  if (connection.state === HubConnectionState.Disconnected) {
    startPromise = (async () => {
      try {
        await connection.start();
        if (connection.state === HubConnectionState.Connected) {
          notifyConnectionState(true);
          console.log("[SignalR Chat] Kết nối realtime thành công!");
          return connection;
        }
        return null;
      } catch (err) {
        notifyConnectionState(false);
        console.warn("[SignalR Chat] Không thể bắt đầu kết nối:", err);
        return null;
      } finally {
        startPromise = null;
      }
    })();
    return await startPromise;
  }

  return connection.state === HubConnectionState.Reconnecting ? connection : null;
}

export async function stopChatHub(): Promise<void> {
  joinedConversations.clear();
  if (startPromise) {
    await startPromise.catch(() => null);
  }
  if (stopPromise) {
    return await stopPromise;
  }
  if (hubConnection && hubConnection.state !== HubConnectionState.Disconnected) {
    stopPromise = (async () => {
      try {
        await hubConnection?.stop();
      } catch {
        // Ignore cleanup error
      } finally {
        notifyConnectionState(false);
        stopPromise = null;
      }
    })();
    await stopPromise;
  }
}

export async function joinConversationGroup(conversationId: number): Promise<void> {
  joinedConversations.add(conversationId);
  let connection = getChatHubConnection();
  if (connection.state !== HubConnectionState.Connected) {
    const started = await startChatHub();
    if (!started) return;
    connection = started;
  }
  if (connection.state === HubConnectionState.Connected) {
    await connection.invoke("JoinConversation", conversationId);
  }
}

export async function leaveConversationGroup(conversationId: number): Promise<void> {
  joinedConversations.delete(conversationId);
  const connection = getChatHubConnection();
  if (connection.state === HubConnectionState.Connected) {
    await connection.invoke("LeaveConversation", conversationId);
  }
}

export async function sendHubMessage(conversationId: number, content: string): Promise<ChatMessageItem | null> {
  const connection = getChatHubConnection();
  if (connection.state === HubConnectionState.Connected) {
    try {
      const res = await connection.invoke<ChatMessageItem>("SendMessage", conversationId, content);
      return res;
    } catch (err) {
      console.warn("SignalR SendMessage invoke thất bại, fallback qua REST API:", err);
      return await sendChatMessage(conversationId, content);
    }
  } else {
    // Fallback qua REST API nếu SignalR chưa sẵn sàng
    return await sendChatMessage(conversationId, content);
  }
}

export async function sendHubTyping(conversationId: number, isTyping: boolean): Promise<void> {
  const connection = getChatHubConnection();
  if (connection.state === HubConnectionState.Connected) {
    await connection.invoke("SendTyping", conversationId, isTyping);
  }
}

// ─────────────────────────────────────────────────────────────────
// REST API HELPERS
// ─────────────────────────────────────────────────────────────────
export async function fetchMyActiveConversation(initialMessage?: string): Promise<ChatConversationItem> {
  const res = await api.get("/api/Chat/my-active", {
    params: initialMessage ? { initialMessage } : undefined,
  });
  return res.data?.data || res.data;
}

export async function fetchStaffConversations(params?: {
  status?: string;
  search?: string;
}): Promise<ChatConversationItem[]> {
  const res = await api.get("/api/Chat/staff/conversations", { params });
  return res.data?.data || res.data || [];
}

export async function fetchConversationById(id: number): Promise<ChatConversationItem> {
  const res = await api.get(`/api/Chat/conversations/${id}`);
  return res.data?.data || res.data;
}

export async function sendChatMessage(conversationId: number, content: string): Promise<ChatMessageItem> {
  const res = await api.post("/api/Chat/send", { conversationId, content });
  return res.data?.data || res.data;
}

export async function closeConversation(id: number): Promise<boolean> {
  const res = await api.post(`/api/Chat/conversations/${id}/close`);
  return res.data?.success ?? true;
}

export async function markConversationAsRead(id: number): Promise<boolean> {
  const res = await api.post(`/api/Chat/conversations/${id}/read`);
  return res.data?.success ?? true;
}

export async function createNewConversation(params?: {
  initialMessage?: string;
  roomId?: number;
}): Promise<ChatConversationItem> {
  const payload = {
    initialMessage: params?.initialMessage,
    roomId: params?.roomId,
  };
  try {
    const res = await api.post("/api/Chat/new-conversation", payload);
    return res.data?.data || res.data;
  } catch (err: unknown) {
    const axiosErr = err as { response?: { status?: number } };
    if (axiosErr?.response?.status === 404) {
      const res = await api.post("/api/Chat/start-new", payload);
      return res.data?.data || res.data;
    }
    // Fallback: nếu lỗi endpoint, gọi my-active để tự tạo phiên mới
    try {
      const activeRes = await api.get("/api/Chat/my-active", {
        params: payload.initialMessage ? { initialMessage: payload.initialMessage } : undefined,
      });
      const data = activeRes.data?.data || activeRes.data;
      if (data) return data;
    } catch {
      // Ignore fallback
    }
    throw err;
  }
}

export async function reopenConversation(id: number): Promise<boolean> {
  const res = await api.post(`/api/Chat/conversations/${id}/reopen`);
  return res.data?.success ?? true;
}

export async function assignConversation(id: number): Promise<ChatConversationItem> {
  const res = await api.post(`/api/Chat/conversations/${id}/assign`);
  return res.data?.data || res.data;
}

export async function deleteChatMessage(messageId: number): Promise<boolean> {
  const res = await api.delete(`/api/Chat/messages/${messageId}`);
  return res.data?.success ?? true;
}

export async function deleteConversation(conversationId: number): Promise<boolean> {
  const res = await api.delete(`/api/Chat/conversations/${conversationId}`);
  return res.data?.success ?? true;
}

export async function fetchOnDutyStaff(
  roomId?: number,
  departmentId?: number
): Promise<OnDutyStaffItem[]> {
  const res = await api.get("/api/Chat/on-duty-staff", {
    params: {
      ...(roomId ? { roomId } : {}),
      ...(departmentId ? { departmentId } : {}),
    },
  });
  return res.data?.data || res.data || [];
}
