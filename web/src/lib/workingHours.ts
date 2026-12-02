import { api } from "./api";

export interface WorkingHourDay {
  dayOfWeek: number;
  openTime: string;
  closeTime: string;
  isClosed: boolean;
}

export const WEEKDAY_LABELS: Record<number, string> = {
  0: "Chủ Nhật",
  1: "Thứ Hai",
  2: "Thứ Ba",
  3: "Thứ Tư",
  4: "Thứ Năm",
  5: "Thứ Sáu",
  6: "Thứ Bảy",
};

/** Thứ Hai → Chủ Nhật. */
export const WEEK_DISPLAY_ORDER = [1, 2, 3, 4, 5, 6, 0];

export async function fetchLibraryWorkingHours(): Promise<WorkingHourDay[]> {
  const res = await api.get("/api/WorkingHours/library");
  const data = res.data?.data ?? res.data;
  return Array.isArray(data) ? (data as WorkingHourDay[]) : [];
}

export async function updateLibraryWorkingHours(
  days: WorkingHourDay[]
): Promise<void> {
  await api.put("/api/WorkingHours/library", { days });
}

export const DEFAULT_LIBRARY_OPEN_TIME = "07:00";
export const DEFAULT_LIBRARY_CLOSE_TIME = "20:00";

export function normalizeWorkingTime(
  value: string | undefined | null,
  fallback: string
): string {
  const trimmed = (value ?? "").trim();
  if (/^\d{2}:\d{2}/.test(trimmed)) {
    return trimmed.slice(0, 5);
  }
  return fallback;
}

export function getDefaultLibraryWorkingHours(): WorkingHourDay[] {
  return WEEK_DISPLAY_ORDER.map((dayOfWeek) => ({
    dayOfWeek,
    openTime: DEFAULT_LIBRARY_OPEN_TIME,
    closeTime: DEFAULT_LIBRARY_CLOSE_TIME,
    isClosed: dayOfWeek === 0,
  }));
}

export function getLibraryDayConfig(
  workingHours: WorkingHourDay[] | undefined,
  dateInput: string | Date | undefined | null
): WorkingHourDay {
  let dayOfWeek = new Date().getDay();
  if (dateInput instanceof Date && !Number.isNaN(dateInput.getTime())) {
    dayOfWeek = dateInput.getDay();
  } else if (typeof dateInput === "string" && /^\d{4}-\d{2}-\d{2}$/.test(dateInput)) {
    const [y, m, d] = dateInput.split("-").map(Number);
    const parsed = new Date(y, m - 1, d);
    if (!Number.isNaN(parsed.getTime())) {
      dayOfWeek = parsed.getDay();
    }
  }

  const found = workingHours?.find((item) => item.dayOfWeek === dayOfWeek);
  if (found) {
    return {
      dayOfWeek,
      openTime: normalizeWorkingTime(found.openTime, DEFAULT_LIBRARY_OPEN_TIME),
      closeTime: normalizeWorkingTime(found.closeTime, DEFAULT_LIBRARY_CLOSE_TIME),
      isClosed: Boolean(found.isClosed),
    };
  }

  return {
    dayOfWeek,
    openTime: DEFAULT_LIBRARY_OPEN_TIME,
    closeTime: DEFAULT_LIBRARY_CLOSE_TIME,
    isClosed: dayOfWeek === 0,
  };
}

export function formatDayHours(day: WorkingHourDay): string {
  return day.isClosed ? "Nghỉ" : `${day.openTime} – ${day.closeTime}`;
}
