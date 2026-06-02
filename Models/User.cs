namespace WebMyPham.Models
{
    public class User
    {
        public int Id { get; set; }

        // Họ tên
        public string FullName { get; set; } = "";

        // Email đăng nhập
        public string Email { get; set; } = "";

        // Mật khẩu
        public string Password { get; set; } = "";

        // Vai trò
        public string Role { get; set; } = "User";

        // Số điện thoại
        public string? Phone { get; set; }
            
        // Địa chỉ
        public string? Address { get; set; }

        // Thành phố
        public string? City { get; set; }

        // Quận / huyện / xã
        public string? Ward { get; set; }

        // Ảnh đại diện
        public string? Avatar { get; set; }

        // Điểm thành viên
        public int Points { get; set; } = 0;

        public string? Gender { get; set; }
        public DateTime? BirthDate { get; set; }

        public string? District { get; set; }
  
        public string? Rank { get; set; }
        public string? Tags { get; set; }
        public string? Note { get; set; }

    }
}