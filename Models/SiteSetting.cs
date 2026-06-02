namespace WebMyPham.Models
{
    public class SiteSetting
    {
        public int Id { get; set; }

        public string StoreName { get; set; } = "";

        public string Email { get; set; } = "";

        public string Description { get; set; } = "";

        public string LogoUrl { get; set; } = "";
    }
}