using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HUIT_RoMan.Domain.Entities
{
    // Cuộc hội thoại hỗ trợ trực tuyến.
    [Table("ChatConversations")]
    public class ChatConversation : Common.BaseEntity
    {
        [Key]
        public int Id { get; set; }

        public DateTime StartTime { get; set; } = DateTime.UtcNow;
        public DateTime? EndTime { get; set; }
        public string Status { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        [InverseProperty("ChatConversations")]
        public virtual User User { get; set; }
        public int UserId { get; set; } // Người yêu cầu hỗ trợ

        [ForeignKey("AssignedStaffUserId")]
        public virtual User? AssignedStaffUser { get; set; }
        public int? AssignedStaffUserId { get; set; } // Nhân viên trực ban đang phụ trách độc quyền

        // Navigation properties
        public virtual ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();
    }
}
