import { useState, useEffect, useMemo } from "react";
import { api } from "../../lib/api";
import { TvIcon, PlusIcon, AlertTriangleIcon, XIcon, CheckIcon, WrenchIcon, BanIcon, SearchIcon } from "../Icon";
import { useConfirm } from "../../context/ConfirmContext";

export interface RoomEquipmentItem {
  roomId: number;
  roomName: string;
  equipmentId: number;
  equipmentName: string;
  quantity: number;
  status: string;
}

export interface WarehouseEquipment {
  id: number;
  code: string;
  name: string;
  description: string;
  status: string;
  equipmentCategoryId: number;
  totalQuantity: number;
  availableQuantity: number;
  allocatedQuantity: number;
}

export interface EquipmentCategory {
  id: number;
  name: string;
  description: string;
}

function isUnderMaintenance(status?: string): boolean {
  if (!status) return false;
  const s = status.trim().toLowerCase();
  return s.includes("bảo trì") || s.includes("maintenance");
}

function formatEquipStatus(status?: string): string {
  if (!status) return "Đang hoạt động";
  const s = status.trim().toLowerCase();
  if (s === "active" || s === "hoạt động" || s === "hoạt động tốt" || s === "available" || s === "sẵn sàng" || s === "đang hoạt động") {
    return "Đang hoạt động";
  }
  if (s.includes("maintenance") || s.includes("bảo trì")) {
    return "Đang bảo trì";
  }
  if (s.includes("broken") || s.includes("hỏng")) {
    return "Hỏng hóc";
  }
  if (s.includes("disposed") || s.includes("thanh lý")) {
    return "Đã thanh lý";
  }
  return status;
}

interface Props {
  room: {
    id: number;
    roomCode: string;
    name: string;
  };
  onClose: () => void;
  onNotify: (msg: string, type?: "success" | "warning" | "info") => void;
  onRoomStatusChanged?: () => void;
}

export default function AdminEquipmentsModal({
  room,
  onClose,
  onNotify,
  onRoomStatusChanged,
}: Props) {
  const { confirm, alert } = useConfirm();
  const [activeSubTab, setActiveSubTab] = useState<"room" | "warehouse">("room");
  const [roomEquipments, setRoomEquipments] = useState<RoomEquipmentItem[]>([]);
  const [warehouseEquipments, setWarehouseEquipments] = useState<WarehouseEquipment[]>([]);
  const [categories, setCategories] = useState<EquipmentCategory[]>([]);
  const [loading, setLoading] = useState<boolean>(true);

  // Add equipment to room form
  const [showAddForm, setShowAddForm] = useState<boolean>(false);
  const [assignCategoryFilter, setAssignCategoryFilter] = useState<number | "ALL">("ALL");
  const [selectedEquipId, setSelectedEquipId] = useState<number | "">("");
  const [quantity, setQuantity] = useState<number>(1);
  const [equipStatus, setEquipStatus] = useState<string>("Hoạt động tốt");
  const [submitting, setSubmitting] = useState<boolean>(false);

  // Warehouse subtab filter & search
  const [warehouseCatFilter, setWarehouseCatFilter] = useState<number | "ALL">("ALL");
  const [warehouseSearchTerm, setWarehouseSearchTerm] = useState<string>("");

  // Filtered warehouse equipments for allocation to room
  const assignableWarehouseEquips = useMemo(() => {
    return warehouseEquipments.filter(
      (w) => assignCategoryFilter === "ALL" || w.equipmentCategoryId === Number(assignCategoryFilter)
    );
  }, [warehouseEquipments, assignCategoryFilter]);

  // Filtered warehouse equipments for Warehouse tab
  const filteredWarehouseEquipments = useMemo(() => {
    return warehouseEquipments.filter((w) => {
      if (warehouseCatFilter !== "ALL" && w.equipmentCategoryId !== Number(warehouseCatFilter)) {
        return false;
      }
      if (warehouseSearchTerm.trim()) {
        const q = warehouseSearchTerm.toLowerCase().trim();
        const matchesCode = (w.code || "").toLowerCase().includes(q);
        const matchesName = (w.name || "").toLowerCase().includes(q);
        const matchesDesc = (w.description || "").toLowerCase().includes(q);
        if (!matchesCode && !matchesName && !matchesDesc) return false;
      }
      return true;
    });
  }, [warehouseEquipments, warehouseCatFilter, warehouseSearchTerm]);

  // Update existing equipment status in room
  const handleUpdateEquipmentStatus = async (item: RoomEquipmentItem, newStatus: string) => {
    try {
      await api.post(`/api/Rooms/${room.id}/equipments`, {
        equipmentId: item.equipmentId,
        quantity: item.quantity,
        status: newStatus,
      });
      onNotify(`Đã cập nhật tình trạng thiết bị "${item.equipmentName}" thành "${newStatus}".`, "success");
      await fetchRoomEquipments();
      onRoomStatusChanged?.();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || "Lỗi khi cập nhật tình trạng thiết bị.",
        "warning"
      );
    }
  };

  // Add new equipment to warehouse form
  const [newEquipCode, setNewEquipCode] = useState<string>("");
  const [newEquipName, setNewEquipName] = useState<string>("");
  const [newEquipDesc, setNewEquipDesc] = useState<string>("");
  const [newEquipCatId, setNewEquipCatId] = useState<number | "">("");
  const [newEquipTotalQty, setNewEquipTotalQty] = useState<number>(10);

  // Fetch room equipments
  const fetchRoomEquipments = async () => {
    try {
      setLoading(true);
      const res = await api.get(`/api/Rooms/${room.id}/equipments`);
      setRoomEquipments(res.data?.data || res.data || []);
    } catch (err: any) {
      console.error("Failed to load room equipments:", err);
      onNotify("Không thể tải danh sách thiết bị của phòng.", "warning");
    } finally {
      setLoading(false);
    }
  };

  // Fetch warehouse equipment and categories
  const fetchWarehouseData = async () => {
    try {
      const [equipRes, catRes] = await Promise.all([
        api.get("/api/Equipments"),
        api.get("/api/EquipmentCategories"),
      ]);
      setWarehouseEquipments(equipRes.data?.data || equipRes.data || []);
      const cats = catRes.data?.data || catRes.data || [];
      setCategories(cats);
      if (cats.length > 0 && newEquipCatId === "") {
        setNewEquipCatId(cats[0].id);
      }
    } catch (err: any) {
      console.error("Failed to load warehouse equipments:", err);
    }
  };

  useEffect(() => {
    fetchRoomEquipments();
    fetchWarehouseData();
  }, [room.id]);

  // Handle assign equipment to room
  const handleAssignEquipment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedEquipId) {
      await alert({
        title: "Thiếu thông tin",
        message: "Vui lòng chọn thiết bị từ danh mục kho.",
        type: "warning",
      });
      return;
    }
    if (quantity < 1) {
      await alert({
        title: "Số lượng không hợp lệ",
        message: "Số lượng phải lớn hơn hoặc bằng 1.",
        type: "warning",
      });
      return;
    }

    const selectedEquip = warehouseEquipments.find((w) => w.id === Number(selectedEquipId));
    if (selectedEquip && isUnderMaintenance(selectedEquip.status)) {
      await alert({
        title: "Thiết bị đang bảo trì",
        message: "Thiết bị này đang trong trạng thái bảo trì, không được phép phân bổ vào phòng hoặc sử dụng!",
        type: "warning",
      });
      return;
    }

    const currentInRoom = roomEquipments.find((r) => r.equipmentId === Number(selectedEquipId))?.quantity || 0;
    const maxAllowed = (selectedEquip?.availableQuantity ?? 0) + currentInRoom;

    if (selectedEquip && quantity > maxAllowed) {
      await alert({
        title: "Vượt quá số lượng",
        message: `Số lượng phân bổ (${quantity}) vượt quá số lượng khả dụng trong kho (kho hiện còn ${selectedEquip.availableQuantity} chiếc khả dụng).`,
        type: "warning",
      });
      return;
    }

    try {
      setSubmitting(true);
      const res = await api.post(`/api/Rooms/${room.id}/equipments`, {
        equipmentId: Number(selectedEquipId),
        quantity: Number(quantity),
        status: equipStatus,
      });
      const msg = res.data?.message || `Đã phân bổ thiết bị vào phòng ${room.roomCode} thành công!`;
      onNotify(msg, "success");
      setShowAddForm(false);
      setSelectedEquipId("");
      setQuantity(1);
      await Promise.all([fetchRoomEquipments(), fetchWarehouseData()]);
      onRoomStatusChanged?.();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || err.response?.data || "Lỗi khi gán thiết bị vào phòng.",
        "warning"
      );
    } finally {
      setSubmitting(false);
    }
  };

  // Handle remove equipment from room
  const handleRemoveEquipment = async (equipmentId: number, equipmentName: string) => {
    const confirmed = await confirm({
      title: "Xác nhận thu hồi thiết bị",
      message: `Bạn có chắc chắn muốn thu hồi thiết bị "${equipmentName}" khỏi phòng ${room.roomCode}?`,
      subMessage: "Toàn bộ số lượng thiết bị đang phân bổ trong phòng sẽ được hoàn trả về kho tổng.",
      itemDetails: [
        { label: "Phòng", value: `${room.name} (${room.roomCode})` },
        { label: "Thiết bị thu hồi", value: equipmentName },
      ],
      type: "warning",
      confirmText: "Xác nhận thu hồi",
      cancelText: "Hủy bỏ",
    });

    if (!confirmed) return;

    try {
      const res = await api.delete(`/api/Rooms/${room.id}/equipments/${equipmentId}`);
      const msg = res.data?.message || `Đã thu hồi thiết bị "${equipmentName}" và hoàn trả về kho thành công!`;
      onNotify(msg, "success");
      await Promise.all([fetchRoomEquipments(), fetchWarehouseData()]);
      onRoomStatusChanged?.();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || "Lỗi khi thu hồi thiết bị.",
        "warning"
      );
    }
  };

  // Handle create equipment in warehouse
  const handleCreateWarehouseEquip = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newEquipName.trim()) {
      await alert({
        title: "Thiếu thông tin",
        message: "Vui lòng nhập tên thiết bị.",
        type: "warning",
      });
      return;
    }
    if (!newEquipCatId) {
      await alert({
        title: "Thiếu thông tin",
        message: "Vui lòng chọn danh mục thiết bị.",
        type: "warning",
      });
      return;
    }
    const totalQty = Number(newEquipTotalQty);
    if (!totalQty || totalQty < 1) {
      await alert({
        title: "Số lượng không hợp lệ",
        message: "Số lượng tổng nhập kho phải lớn hơn hoặc bằng 1.",
        type: "warning",
      });
      return;
    }
    try {
      setSubmitting(true);
      await api.post("/api/Equipments", {
        code: newEquipCode.trim(),
        name: newEquipName.trim(),
        description: newEquipDesc.trim(),
        equipmentCategoryId: Number(newEquipCatId),
        totalQuantity: totalQty,
      });
      onNotify(`Đã thêm thiết bị "${newEquipName}" vào kho thành công với số lượng ${totalQty}!`, "success");
      setNewEquipCode("");
      setNewEquipName("");
      setNewEquipDesc("");
      setNewEquipTotalQty(10);
      await fetchWarehouseData();
    } catch (err: any) {
      onNotify(
        err.response?.data?.message || "Lỗi khi tạo thiết bị mới trong kho.",
        "warning"
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="admin-modal-overlay">
      <div className="admin-modal-content modal-large modal-equipments-wide">
        <div className="modal-header">
          <div>
            <h3 className="modal-title">
              <TvIcon size={22} className="icon-blue-glow" /> Quản lý thiết bị — Phòng{" "}
              <span className="text-highlight">{room.roomCode}</span> ({room.name})
            </h3>
            <p className="modal-subtitle">
              Kiểm tra, cấp phát thiết bị cố định và quản lý trạng thái máy móc trong phòng.
            </p>
          </div>
          <button type="button" className="modal-close-btn" onClick={onClose}>
            <XIcon size={16} />
          </button>
        </div>

        {/* Sub-tabs switch */}
        <div className="admin-modal-subtabs">
          <button
            type="button"
            className={`modal-subtab-btn ${
              activeSubTab === "room" ? "active-subtab" : ""
            }`}
            onClick={() => setActiveSubTab("room")}
          >
            Thiết bị trong phòng ({roomEquipments.length})
          </button>
          <button
            type="button"
            className={`modal-subtab-btn ${
              activeSubTab === "warehouse" ? "active-subtab" : ""
            }`}
            onClick={() => setActiveSubTab("warehouse")}
          >
            Kho thiết bị chung ({warehouseEquipments.length})
          </button>
        </div>

        <div className="modal-body">
          {activeSubTab === "room" ? (
            <div>
              <div className="admin-toolbar-between">
                <h4>Danh sách thiết bị trang bị tại phòng {room.roomCode}</h4>
                <button
                  type="button"
                  className="btn-toolbar-primary btn-sm"
                  onClick={() => setShowAddForm(!showAddForm)}
                >
                  <PlusIcon size={14} />
                  <span>{showAddForm ? "Đóng form" : "+ Gán thêm thiết bị vào phòng"}</span>
                </button>
              </div>

              {/* Add form */}
              {showAddForm && (
                <form
                  onSubmit={handleAssignEquipment}
                  className="admin-inline-add-card"
                >
                  <h5 className="inline-add-title">Phân bổ thiết bị từ kho vào phòng</h5>
                  <div className="inline-grid-4">
                    <div className="form-group-admin">
                      <label>Danh mục thiết bị:</label>
                      <select
                        className="admin-input"
                        value={assignCategoryFilter}
                        onChange={(e) => {
                          const val = e.target.value === "ALL" ? "ALL" : Number(e.target.value);
                          setAssignCategoryFilter(val);
                          if (val !== "ALL") {
                            const matches = warehouseEquipments.filter((w) => w.equipmentCategoryId === Number(val));
                            if (!matches.some((w) => w.id === Number(selectedEquipId))) {
                              setSelectedEquipId("");
                            }
                          }
                        }}
                      >
                        <option value="ALL">-- Tất cả danh mục ({warehouseEquipments.length}) --</option>
                        {categories.map((c) => (
                          <option key={c.id} value={c.id}>
                            {c.name} ({warehouseEquipments.filter((w) => w.equipmentCategoryId === c.id).length})
                          </option>
                        ))}
                      </select>
                      {assignCategoryFilter !== "ALL" && (
                        <span className="text-xs text-slate-500 block mt-1">
                          Có <strong>{assignableWarehouseEquips.length}</strong> thiết bị trong danh mục này
                        </span>
                      )}
                    </div>

                    <div className="form-group-admin">
                      <label>Chọn thiết bị kho (*):</label>
                      <select
                        className="admin-input"
                        value={selectedEquipId}
                        onChange={(e) => setSelectedEquipId(Number(e.target.value))}
                        required
                      >
                        <option value="">-- Chọn thiết bị trong kho --</option>
                        {assignCategoryFilter === "ALL" ? (
                          <>
                            {categories.map((c) => {
                              const inCat = warehouseEquipments.filter((w) => w.equipmentCategoryId === c.id);
                              if (inCat.length === 0) return null;
                              return (
                                <optgroup key={c.id} label={`📁 ${c.name} (${inCat.length})`}>
                                  {inCat.map((w) => {
                                    const isMaint = isUnderMaintenance(w.status);
                                    return (
                                      <option key={w.id} value={w.id} disabled={isMaint}>
                                        {w.code ? `[${w.code}] ` : ""}{w.name} — {isMaint ? "[ĐANG BẢO TRÌ]" : `Còn: ${w.availableQuantity ?? 0}/${w.totalQuantity ?? 0} chiếc`}
                                      </option>
                                    );
                                  })}
                                </optgroup>
                              );
                            })}
                            {(() => {
                              const uncategorized = warehouseEquipments.filter(
                                (w) => !categories.some((c) => c.id === w.equipmentCategoryId)
                              );
                              if (uncategorized.length === 0) return null;
                              return (
                                <optgroup label="Khác / Chưa phân loại">
                                  {uncategorized.map((w) => {
                                    const isMaint = isUnderMaintenance(w.status);
                                    return (
                                      <option key={w.id} value={w.id} disabled={isMaint}>
                                        {w.code ? `[${w.code}] ` : ""}{w.name} — {isMaint ? "[ĐANG BẢO TRÌ]" : `Còn: ${w.availableQuantity ?? 0}/${w.totalQuantity ?? 0} chiếc`}
                                      </option>
                                    );
                                  })}
                                </optgroup>
                              );
                            })()}
                          </>
                        ) : (
                          assignableWarehouseEquips.map((w) => {
                            const isMaint = isUnderMaintenance(w.status);
                            const catName = categories.find((c) => c.id === w.equipmentCategoryId)?.name;
                            return (
                              <option key={w.id} value={w.id} disabled={isMaint}>
                                {w.code ? `[${w.code}] ` : ""}{w.name} {catName ? `(${catName}) ` : ""}— {isMaint ? "[ĐANG BẢO TRÌ - KHÔNG THỂ PHÂN BỔ]" : `Còn trong kho: ${w.availableQuantity ?? 0}/${w.totalQuantity ?? 0} chiếc`}
                              </option>
                            );
                          })
                        )}
                      </select>
                      {selectedEquipId && (() => {
                        const targetEq = warehouseEquipments.find((w) => w.id === Number(selectedEquipId));
                        if (!targetEq) return null;
                        if (isUnderMaintenance(targetEq.status)) {
                          return (
                            <div className="p-2 rounded bg-amber-50 border border-amber-200 text-amber-800 text-xs mt-2 font-medium flex items-center gap-1.5">
                              <BanIcon size={15} className="flex-shrink-0 text-rose-600" />
                              <span>Thiết bị này đang ở trạng thái <strong>Đang bảo trì</strong>, không được phép phân bổ vào phòng học hoặc đưa vào sử dụng.</span>
                            </div>
                          );
                        }
                        return (
                          <span className="text-xs text-muted block mt-1">
                            Tồn kho khả dụng: <strong className="text-highlight">{targetEq.availableQuantity ?? 0}</strong> chiếc (Tổng sở hữu: {targetEq.totalQuantity ?? 0} | Đang phân bổ: {targetEq.allocatedQuantity ?? 0})
                          </span>
                        );
                      })()}
                    </div>

                    <div className="form-group-admin">
                      <label>Số lượng (*):</label>
                      <input
                        type="number"
                        min={1}
                        max={(() => {
                          const targetEq = warehouseEquipments.find((w) => w.id === Number(selectedEquipId));
                          const curInRoom = roomEquipments.find((r) => r.equipmentId === Number(selectedEquipId))?.quantity || 0;
                          return targetEq ? targetEq.availableQuantity + curInRoom : undefined;
                        })()}
                        className="admin-input"
                        value={quantity}
                        onChange={(e) => setQuantity(Number(e.target.value))}
                        required
                      />
                      {selectedEquipId && (() => {
                        const targetEq = warehouseEquipments.find((w) => w.id === Number(selectedEquipId));
                        const curInRoom = roomEquipments.find((r) => r.equipmentId === Number(selectedEquipId))?.quantity || 0;
                        const maxAllowed = targetEq ? targetEq.availableQuantity + curInRoom : 0;
                        return (
                          <span className="text-xs text-slate-500 block mt-1">
                            Tối đa có thể gán: <strong>{maxAllowed}</strong> chiếc
                          </span>
                        );
                      })()}
                    </div>

                    <div className="form-group-admin">
                      <label>Tình trạng / Ghi chú:</label>
                      <select
                        className="admin-input"
                        value={equipStatus}
                        onChange={(e) => setEquipStatus(e.target.value)}
                      >
                        <option value="Hoạt động tốt">Hoạt động tốt</option>
                        <option value="Đang sử dụng ổn định">Đang sử dụng ổn định</option>
                        <option value="Cần bảo trì nhẹ">Cần bảo trì nhẹ</option>
                        <option value="Đang bảo trì">Đang bảo trì</option>
                        <option value="Hỏng chờ thay thế">Hỏng chờ thay thế</option>
                      </select>
                    </div>
                  </div>

                  <div className="inline-add-actions">
                    <button
                      type="button"
                      className="btn-cancel btn-sm"
                      onClick={() => setShowAddForm(false)}
                    >
                      Hủy bỏ
                    </button>
                    <button
                      type="submit"
                      className="btn-confirm-save btn-sm flex items-center gap-1.5"
                      disabled={submitting}
                    >
                      {submitting ? (
                        "Đang lưu..."
                      ) : (
                        <>
                          <CheckIcon size={14} />
                          <span>Xác nhận gán thiết bị</span>
                        </>
                      )}
                    </button>
                  </div>
                </form>
              )}

              {/* Room equipments table */}
              {loading ? (
                <div className="admin-loading-state">
                  <div className="spinner-dots" />
                  <p>Đang tải dữ liệu thiết bị...</p>
                </div>
              ) : roomEquipments.length === 0 ? (
                <div className="admin-empty-state">
                  <AlertTriangleIcon size={32} className="text-muted" />
                  <p className="empty-title">Chưa có thiết bị nào trong phòng này</p>
                  <p className="empty-desc">
                    Bấm nút <strong>"+ Gán thêm thiết bị vào phòng"</strong> ở trên để phân bổ máy chiếu, máy tính, micro...
                  </p>
                </div>
              ) : (
                <div className="admin-table-responsive">
                  <table className="admin-data-table">
                    <thead>
                      <tr>
                        <th>Tên thiết bị</th>
                        <th>Số lượng</th>
                        <th>Tình trạng</th>
                        <th>Thao tác</th>
                      </tr>
                    </thead>
                    <tbody>
                      {roomEquipments.map((eq) => (
                        <tr key={eq.equipmentId}>
                          <td className="font-semibold text-highlight">
                            {eq.equipmentName}
                          </td>
                          <td>
                            <span className="badge-count-pill">
                              {eq.quantity} chiếc/bộ
                            </span>
                          </td>
                          <td>
                            <select
                              className="admin-input text-xs"
                              style={{
                                padding: "4px 8px",
                                borderRadius: "6px",
                                fontSize: "12px",
                                fontWeight: 600,
                                width: "auto",
                                backgroundColor: isUnderMaintenance(eq.status) ? "#fff7ed" : "#f0fdf4",
                                borderColor: isUnderMaintenance(eq.status) ? "#fdba74" : "#bbf7d0",
                                color: isUnderMaintenance(eq.status) ? "#c2410c" : "#15803d",
                              }}
                              value={eq.status}
                              onChange={(e) => handleUpdateEquipmentStatus(eq, e.target.value)}
                              title="Thay đổi tình trạng thiết bị (Khi chuyển sang bảo trì, phòng cũng sẽ tự động chuyển sang bảo trì)"
                            >
                              <option value="Hoạt động tốt">Hoạt động tốt</option>
                              <option value="Đang sử dụng ổn định">Đang sử dụng ổn định</option>
                              <option value="Cần bảo trì nhẹ">Cần bảo trì nhẹ (Bảo trì phòng)</option>
                              <option value="Đang bảo trì">Đang bảo trì (Bảo trì phòng)</option>
                              <option value="Hỏng chờ thay thế">Hỏng chờ thay thế (Bảo trì phòng)</option>
                            </select>
                          </td>
                          <td>
                            <button
                              type="button"
                              className="btn-danger-outline btn-xs flex items-center gap-1"
                              onClick={() =>
                                handleRemoveEquipment(eq.equipmentId, eq.equipmentName)
                              }
                              title="Thu hồi thiết bị khỏi phòng"
                            >
                              <XIcon size={12} />
                              <span>Thu hồi</span>
                            </button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          ) : (
            <div>
              {/* Warehouse tab */}
              <div className="warehouse-grid-layout">
                {/* Add new to warehouse */}
                <div className="warehouse-left-card">
                  <h4 className="warehouse-card-title">+ Thêm thiết bị mới vào kho chung</h4>
                  <form onSubmit={handleCreateWarehouseEquip}>
                    <div className="form-group-admin">
                      <label>Danh mục thiết bị (*):</label>
                      <select
                        className="admin-input"
                        value={newEquipCatId}
                        onChange={(e) => setNewEquipCatId(Number(e.target.value))}
                        required
                      >
                        {categories.map((c) => (
                          <option key={c.id} value={c.id}>
                            {c.name}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div className="form-group-admin">
                      <label>Mã thiết bị (tùy chọn):</label>
                      <input
                        type="text"
                        className="admin-input"
                        placeholder="VD: MC-HUIT-01, PC-P01..."
                        value={newEquipCode}
                        onChange={(e) => setNewEquipCode(e.target.value)}
                      />
                    </div>

                    <div className="form-group-admin">
                      <label>Tên thiết bị (*):</label>
                      <input
                        type="text"
                        className="admin-input"
                        placeholder="VD: Máy chiếu Panasonic PT-LB385..."
                        value={newEquipName}
                        onChange={(e) => setNewEquipName(e.target.value)}
                        required
                      />
                    </div>

                    <div className="form-group-admin">
                      <label>Tổng số lượng nhập kho (*):</label>
                      <input
                        type="number"
                        min={1}
                        className="admin-input"
                        placeholder="VD: 10, 20..."
                        value={newEquipTotalQty}
                        onChange={(e) => setNewEquipTotalQty(Number(e.target.value))}
                        required
                      />
                    </div>

                    <div className="form-group-admin">
                      <label>Mô tả chi tiết:</label>
                      <textarea
                        rows={2}
                        className="admin-textarea"
                        placeholder="Độ phân giải, cáp HDMI, pin dự phòng..."
                        value={newEquipDesc}
                        onChange={(e) => setNewEquipDesc(e.target.value)}
                      />
                    </div>

                    <button
                      type="submit"
                      className="btn-confirm-save w-full flex items-center justify-center gap-1.5"
                      disabled={submitting}
                    >
                      {submitting ? (
                        "Đang lưu..."
                      ) : (
                        <>
                          <CheckIcon size={15} />
                          <span>Lưu vào kho thiết bị</span>
                        </>
                      )}
                    </button>
                  </form>
                </div>

                {/* Warehouse list */}
                <div className="warehouse-right-card">
                  <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2 mb-3">
                    <h4 className="warehouse-card-title m-0">
                      Danh mục thiết bị hiện có trong kho ({filteredWarehouseEquipments.length}/{warehouseEquipments.length})
                    </h4>
                  </div>

                  {/* Filter and search bar */}
                  <div className="warehouse-filter-bar">
                    <div className="flex-1 min-w-[170px]">
                      <select
                        className="admin-input text-xs"
                        value={warehouseCatFilter}
                        onChange={(e) => setWarehouseCatFilter(e.target.value === "ALL" ? "ALL" : Number(e.target.value))}
                        title="Lọc thiết bị theo danh mục"
                      >
                        <option value="ALL">-- Tất cả danh mục ({warehouseEquipments.length}) --</option>
                        {categories.map((c) => {
                          const count = warehouseEquipments.filter((w) => w.equipmentCategoryId === c.id).length;
                          return (
                            <option key={c.id} value={c.id}>
                              {c.name} ({count})
                            </option>
                          );
                        })}
                      </select>
                    </div>
                    <div className="flex-1 min-w-[180px] relative">
                      <input
                        type="text"
                        className="admin-input text-xs"
                        style={{ paddingLeft: "28px" }}
                        placeholder="Tìm theo mã hoặc tên thiết bị..."
                        value={warehouseSearchTerm}
                        onChange={(e) => setWarehouseSearchTerm(e.target.value)}
                      />
                      <span
                        className="text-slate-400 pointer-events-none"
                        style={{ position: "absolute", left: "9px", top: "50%", transform: "translateY(-50%)" }}
                      >
                        <SearchIcon size={14} />
                      </span>
                    </div>
                    {(warehouseCatFilter !== "ALL" || warehouseSearchTerm.trim()) && (
                      <button
                        type="button"
                        className="btn-cancel btn-xs whitespace-nowrap"
                        style={{ padding: "6px 10px", fontSize: "12px" }}
                        onClick={() => {
                          setWarehouseCatFilter("ALL");
                          setWarehouseSearchTerm("");
                        }}
                      >
                        Đặt lại
                      </button>
                    )}
                  </div>

                  <div className="admin-table-responsive max-h-400">
                    <table className="admin-data-table">
                      <thead>
                        <tr>
                          <th style={{ width: "95px", whiteSpace: "nowrap" }}>Mã</th>
                          <th>Tên thiết bị</th>
                          <th style={{ width: "125px", whiteSpace: "nowrap" }}>Danh mục</th>
                          <th style={{ width: "75px", textAlign: "center", whiteSpace: "nowrap" }}>Tổng SL</th>
                          <th style={{ width: "75px", textAlign: "center", whiteSpace: "nowrap" }}>Đã cấp</th>
                          <th style={{ width: "120px", textAlign: "center", whiteSpace: "nowrap" }}>Còn kho</th>
                          <th style={{ width: "135px", textAlign: "center", whiteSpace: "nowrap" }}>Trạng thái</th>
                        </tr>
                      </thead>
                      <tbody>
                        {filteredWarehouseEquipments.length === 0 ? (
                          <tr>
                            <td colSpan={7} className="text-center py-6 text-slate-500">
                              <div className="flex flex-col items-center justify-center gap-2 py-4">
                                <AlertTriangleIcon size={24} className="text-amber-500" />
                                <span className="font-medium text-sm">Không tìm thấy thiết bị nào phù hợp bộ lọc.</span>
                                {(warehouseCatFilter !== "ALL" || warehouseSearchTerm.trim()) && (
                                  <button
                                    type="button"
                                    className="text-xs text-sky-600 hover:underline mt-1 cursor-pointer font-medium"
                                    onClick={() => {
                                      setWarehouseCatFilter("ALL");
                                      setWarehouseSearchTerm("");
                                    }}
                                  >
                                    Xóa bộ lọc để xem tất cả ({warehouseEquipments.length} thiết bị)
                                  </button>
                                )}
                              </div>
                            </td>
                          </tr>
                        ) : (
                          filteredWarehouseEquipments.map((w) => (
                            <tr key={w.id}>
                              <td>
                                <span className="code-tag">{w.code || `#${w.id}`}</span>
                              </td>
                              <td className="font-semibold">{w.name}</td>
                              <td>
                                <span className="badge-room-type text-xs">
                                  {categories.find((c) => c.id === w.equipmentCategoryId)?.name || "Chưa phân loại"}
                                </span>
                              </td>
                              <td style={{ textAlign: "center" }}>
                                <span className="font-bold">{w.totalQuantity ?? 0}</span>
                              </td>
                              <td style={{ textAlign: "center" }}>
                                <span className="badge-count-pill">{w.allocatedQuantity ?? 0}</span>
                              </td>
                              <td style={{ textAlign: "center" }}>
                                <span
                                  className={`admin-status-pill flex items-center justify-center gap-1 ${
                                    (w.availableQuantity ?? 0) > 0 ? "pill-approved" : "pill-rejected"
                                  }`}
                                >
                                  {(w.availableQuantity ?? 0) > 0 ? (
                                    <CheckIcon size={12} />
                                  ) : (
                                    <BanIcon size={12} />
                                  )}
                                  <span>{w.availableQuantity ?? 0} chiếc</span>
                                </span>
                              </td>
                              <td style={{ textAlign: "center" }}>
                                <span
                                  className={`admin-status-pill flex items-center justify-center gap-1 ${
                                    isUnderMaintenance(w.status) ? "pill-maintenance" : "pill-approved"
                                  }`}
                                >
                                  {isUnderMaintenance(w.status) ? (
                                    <WrenchIcon size={12} />
                                  ) : (
                                    <CheckIcon size={12} />
                                  )}
                                  <span>{formatEquipStatus(w.status)}</span>
                                </span>
                              </td>
                            </tr>
                          ))
                        )}
                      </tbody>
                    </table>
                  </div>
                </div>
              </div>
            </div>
          )}
        </div>

        <div className="modal-footer">
          <button type="button" className="btn-cancel" onClick={onClose}>
            Đóng
          </button>
        </div>
      </div>
    </div>
  );
}
