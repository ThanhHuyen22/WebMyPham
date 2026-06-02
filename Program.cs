using Microsoft.EntityFrameworkCore;
using WebMyPham.Models;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// DATABASE
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// SESSION
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
});

// EMAIL SERVICE
builder.Services.AddScoped<WebMyPham.Services.EmailService>();

var app = builder.Build();

// HTTPS
app.UseHttpsRedirection();

// FILE TĨNH
app.UseStaticFiles();

app.UseRouting();

// SESSION
app.UseSession();

// AUTHORIZATION
app.UseAuthorization();

// ROUTE
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// TỰ SỬA DATABASE CŨ: thêm các cột còn thiếu để tránh lỗi Invalid column name
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID('Products', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('Products', 'Volume') IS NULL
        ALTER TABLE Products ADD Volume nvarchar(max) NOT NULL CONSTRAINT DF_Products_Volume DEFAULT N'30ML';

    IF COL_LENGTH('Products', 'Tags') IS NULL
        ALTER TABLE Products ADD Tags nvarchar(max) NULL;

    IF COL_LENGTH('Products', 'BrandId') IS NULL
        ALTER TABLE Products ADD BrandId int NULL;
END

IF OBJECT_ID('CartItems', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('CartItems', 'Volume') IS NULL
        ALTER TABLE CartItems ADD Volume nvarchar(max) NOT NULL CONSTRAINT DF_CartItems_Volume DEFAULT N'';

    IF COL_LENGTH('CartItems', 'Brand') IS NULL
        ALTER TABLE CartItems ADD Brand nvarchar(max) NULL;

    IF COL_LENGTH('CartItems', 'ImageUrl') IS NULL
        ALTER TABLE CartItems ADD ImageUrl nvarchar(max) NOT NULL CONSTRAINT DF_CartItems_ImageUrl DEFAULT N'';

    IF COL_LENGTH('CartItems', 'IsSelected') IS NULL
        ALTER TABLE CartItems ADD IsSelected bit NOT NULL CONSTRAINT DF_CartItems_IsSelected DEFAULT 1;
END

IF OBJECT_ID('Orders', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('Orders', 'PaymentMethod') IS NULL
        ALTER TABLE Orders ADD PaymentMethod nvarchar(max) NOT NULL CONSTRAINT DF_Orders_PaymentMethod DEFAULT N'Thanh toán khi nhận hàng';

    IF COL_LENGTH('Orders', 'City') IS NULL
        ALTER TABLE Orders ADD City nvarchar(max) NOT NULL CONSTRAINT DF_Orders_City DEFAULT N'';

    IF COL_LENGTH('Orders', 'Ward') IS NULL
        ALTER TABLE Orders ADD Ward nvarchar(max) NOT NULL CONSTRAINT DF_Orders_Ward DEFAULT N'';
END
");
}

// SEED DATA
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!db.Users.Any())
    {
        db.Users.Add(new User
        {
            FullName = "Admin",
            Email = "admin@gmail.com",
            Password = "123456",
            Role = "Admin"
        });

        db.Users.Add(new User
        {
            FullName = "Khách hàng",
            Email = "user@gmail.com",
            Password = "123456",
            Role = "User"
        });
    }



    if (!db.Categories.Any())
    {
        db.Categories.AddRange(
            new Category { Name = "Serum", Slug = "serum", IsActive = true, ShowOnMenu = true },
            new Category { Name = "Kem dưỡng", Slug = "kem-duong", IsActive = true, ShowOnMenu = true },
            new Category { Name = "Làm sạch", Slug = "lam-sach", IsActive = true, ShowOnMenu = true },
            new Category { Name = "Chống nắng", Slug = "chong-nang", IsActive = true, ShowOnMenu = true }
        );
    }

    if (!db.Brands.Any())
    {
        db.Brands.AddRange(
            new Brand { Name = "La Roche-Posay", Description = "Dược mỹ phẩm chăm sóc da." },
            new Brand { Name = "CeraVe", Description = "Sản phẩm phục hồi hàng rào bảo vệ da." },
            new Brand { Name = "Vichy", Description = "Thương hiệu chăm sóc da từ Pháp." },
            new Brand { Name = "The Ordinary", Description = "Hoạt chất skincare tối giản." }
        );
    }
    var defaultCategories = new[] { "Serum", "Kem dưỡng", "Làm sạch", "Chống nắng", "Toner" };
    foreach (var c in defaultCategories)
    {
        if (!db.Categories.Any(x => x.Name == c))
            db.Categories.Add(new Category { Name = c, Slug = c.ToLower().Replace(" ", "-"), IsActive = true, ShowOnMenu = true });
    }

    var defaultBrands = new[] { "La Roche-Posay", "CeraVe", "Vichy", "The Ordinary", "Bioderma", "Neutrogena", "Hada Labo", "Klairs", "Cosrx", "Beauty of Joseon", "Skin1004", "Anessa", "Simple", "Senka", "Eucerin", "Paula's Choice", "Kiehl's", "Laneige", "Innisfree" };
    foreach (var b in defaultBrands)
    {
        if (!db.Brands.Any(x => x.Name == b))
            db.Brands.Add(new Brand { Name = b, Description = "Thương hiệu chăm sóc da." });
    }

    if (!db.Products.Any())
    {
        db.Products.AddRange(
            new Product
            {
                Name = "Sữa rửa mặt dịu nhẹ",
                Brand = "Daisy Beauty",
                Price = 159000,
                Stock = 50,
                ImageUrl = "/images/products/serum1.webp",
                Description = "Làm sạch da nhẹ nhàng, phù hợp da nhạy cảm.",
                SkinType = "Mọi loại da",
                Category = "Skincare",
                IsActive = true
            },
            new Product
            {
                Name = "Serum cấp ẩm HA",
                Brand = "Daisy Beauty",
                Price = 249000,
                Stock = 40,
                ImageUrl = "/images/products/serum2.jpg",
                Description = "Cấp ẩm sâu, giúp da căng bóng và mềm mịn.",
                SkinType = "Da khô",
                Category = "Skincare",
                IsActive = true
            },
            new Product
            {
                Name = "Kem chống nắng SPF50+",
                Brand = "Daisy Beauty",
                Price = 299000,
                Stock = 35,
                ImageUrl = "/images/products/serum3.jpg",
                Description = "Bảo vệ da trước tia UV, kết cấu mỏng nhẹ.",
                SkinType = "Mọi loại da",
                Category = "Skincare",
                IsActive = true
            }
        );
    }



    // Bổ sung nhiều sản phẩm skincare thật để trang Admin/Shop có dữ liệu đẹp.
    // Dùng ảnh online ổn định; nếu link ảnh cũ bị lỗi thì trình duyệt sẽ fallback về ảnh local.
    var moreProducts = new List<Product>
    {
        new Product { Name="La Roche-Posay Effaclar Purifying Foaming Gel", Brand="La Roche-Posay", Category="Làm sạch", SkinType="Da dầu mụn", Volume="200ML", Tags="Dược mỹ phẩm, Da dầu, Bán chạy", Price=425000, Stock=36, ImageUrl="https://images.unsplash.com/photo-1556228720-195a672e8a03?auto=format&fit=crop&w=900&q=80", Description="Gel rửa mặt dịu nhẹ hỗ trợ làm sạch dầu thừa cho da dầu mụn.", IsActive=true },
        new Product { Name="La Roche-Posay Anthelios UVMune 400", Brand="La Roche-Posay", Category="Chống nắng", SkinType="Mọi loại da", Volume="50ML", Tags="Chống nắng, Dược mỹ phẩm", Price=525000, Stock=42, ImageUrl="https://images.unsplash.com/photo-1620916566398-39f1143ab7be?auto=format&fit=crop&w=900&q=80", Description="Kem chống nắng phổ rộng, kết cấu mỏng nhẹ, phù hợp dùng hằng ngày.", IsActive=true },
        new Product { Name="CeraVe Hydrating Cleanser", Brand="CeraVe", Category="Làm sạch", SkinType="Da thường đến khô", Volume="236ML", Tags="Ceramide, Phục hồi", Price=385000, Stock=31, ImageUrl="https://images.unsplash.com/photo-1612817288484-6f916006741a?auto=format&fit=crop&w=900&q=80", Description="Sữa rửa mặt cấp ẩm hỗ trợ hàng rào bảo vệ da.", IsActive=true },
        new Product { Name="CeraVe Moisturising Cream", Brand="CeraVe", Category="Kem dưỡng", SkinType="Da khô", Volume="177ML", Tags="Dưỡng ẩm, Ceramide", Price=460000, Stock=28, ImageUrl="https://images.unsplash.com/photo-1591375372226-3531cf2eb6d1?auto=format&fit=crop&w=900&q=80", Description="Kem dưỡng ẩm phục hồi dành cho da khô và da thiếu ẩm.", IsActive=true },
        new Product { Name="The Ordinary Niacinamide 10% + Zinc 1%", Brand="The Ordinary", Category="Serum", SkinType="Da dầu", Volume="30ML", Tags="Niacinamide, Dầu mụn", Price=320000, Stock=45, ImageUrl="https://images.unsplash.com/photo-1620917669788-be691b2db72a?auto=format&fit=crop&w=900&q=80", Description="Serum hỗ trợ kiểm soát dầu và cải thiện bề mặt da.", IsActive=true },
        new Product { Name="The Ordinary Hyaluronic Acid 2% + B5", Brand="The Ordinary", Category="Serum", SkinType="Mọi loại da", Volume="30ML", Tags="Cấp ẩm, HA", Price=335000, Stock=39, ImageUrl="https://images.unsplash.com/photo-1608248543803-ba4f8c70ae0b?auto=format&fit=crop&w=900&q=80", Description="Serum cấp nước giúp da căng mịn và mềm mại hơn.", IsActive=true },
        new Product { Name="Vichy Mineral 89", Brand="Vichy", Category="Serum", SkinType="Mọi loại da", Volume="50ML", Tags="Phục hồi, Cấp ẩm", Price=890000, Stock=18, ImageUrl="https://images.unsplash.com/photo-1601049676869-702ea24cfd58?auto=format&fit=crop&w=900&q=80", Description="Tinh chất khoáng giúp củng cố hàng rào bảo vệ da.", IsActive=true },
        new Product { Name="Vichy Liftactiv Collagen Specialist", Brand="Vichy", Category="Kem dưỡng", SkinType="Da lão hóa", Volume="50ML", Tags="Chống lão hóa, Dược mỹ phẩm", Price=980000, Stock=16, ImageUrl="https://images.unsplash.com/photo-1620756236308-65c3ef5d25f3?auto=format&fit=crop&w=900&q=80", Description="Kem dưỡng hỗ trợ cải thiện độ đàn hồi và dấu hiệu lão hóa.", IsActive=true },
        new Product { Name="Bioderma Sensibio H2O", Brand="Bioderma", Category="Làm sạch", SkinType="Da nhạy cảm", Volume="500ML", Tags="Tẩy trang, Da nhạy cảm", Price=455000, Stock=52, ImageUrl="https://images.unsplash.com/photo-1629732047847-50219e9c5aef?auto=format&fit=crop&w=900&q=80", Description="Nước tẩy trang dịu nhẹ dành cho da nhạy cảm.", IsActive=true },
        new Product { Name="Bioderma Sébium Gel Moussant", Brand="Bioderma", Category="Làm sạch", SkinType="Da dầu", Volume="200ML", Tags="Làm sạch, Da dầu", Price=390000, Stock=34, ImageUrl="https://images.unsplash.com/photo-1611930022073-b7a4ba5fcccd?auto=format&fit=crop&w=900&q=80", Description="Gel rửa mặt hỗ trợ làm sạch dầu thừa nhưng không gây khô căng.", IsActive=true },
        new Product { Name="Neutrogena Hydro Boost Water Gel", Brand="Neutrogena", Category="Kem dưỡng", SkinType="Da thiếu nước", Volume="50ML", Tags="Cấp nước, Gel cream", Price=420000, Stock=37, ImageUrl="https://images.unsplash.com/photo-1571781926291-c477ebfd024b?auto=format&fit=crop&w=900&q=80", Description="Gel dưỡng ẩm mỏng nhẹ, cấp nước cho làn da thiếu ẩm.", IsActive=true },
        new Product { Name="Hada Labo Gokujyun Lotion", Brand="Hada Labo", Category="Toner", SkinType="Mọi loại da", Volume="170ML", Tags="HA, Cấp ẩm", Price=210000, Stock=55, ImageUrl="https://images.unsplash.com/photo-1601612628452-9e99ced43524?auto=format&fit=crop&w=900&q=80", Description="Lotion cấp ẩm giúp da mềm và mịn hơn sau bước làm sạch.", IsActive=true },
        new Product { Name="Klairs Supple Preparation Unscented Toner", Brand="Klairs", Category="Toner", SkinType="Da nhạy cảm", Volume="180ML", Tags="Không mùi, Da nhạy cảm", Price=355000, Stock=30, ImageUrl="https://images.unsplash.com/photo-1596462502278-27bfdc403348?auto=format&fit=crop&w=900&q=80", Description="Toner dịu nhẹ hỗ trợ cân bằng và làm dịu làn da.", IsActive=true },
        new Product { Name="Cosrx Low pH Good Morning Gel Cleanser", Brand="Cosrx", Category="Làm sạch", SkinType="Da dầu mụn", Volume="150ML", Tags="pH thấp, Làm sạch", Price=245000, Stock=48, ImageUrl="https://images.unsplash.com/photo-1631730359585-38a4935cbec4?auto=format&fit=crop&w=900&q=80", Description="Sữa rửa mặt pH thấp phù hợp dùng mỗi sáng.", IsActive=true },
        new Product { Name="Beauty of Joseon Relief Sun SPF50+", Brand="Beauty of Joseon", Category="Chống nắng", SkinType="Mọi loại da", Volume="50ML", Tags="Chống nắng, Dịu nhẹ", Price=365000, Stock=44, ImageUrl="https://images.unsplash.com/photo-1629198688000-71f23e745b6e?auto=format&fit=crop&w=900&q=80", Description="Kem chống nắng mỏng nhẹ, có chiết xuất gạo và men vi sinh.", IsActive=true },
        new Product { Name="Skin1004 Madagascar Centella Ampoule", Brand="Skin1004", Category="Serum", SkinType="Da nhạy cảm", Volume="55ML", Tags="Rau má, Làm dịu", Price=410000, Stock=33, ImageUrl="https://images.unsplash.com/photo-1608571423902-eed4a5ad8108?auto=format&fit=crop&w=900&q=80", Description="Ampoule rau má giúp làm dịu và hỗ trợ phục hồi da.", IsActive=true },
        new Product { Name="Anessa Perfect UV Sunscreen Skincare Milk", Brand="Anessa", Category="Chống nắng", SkinType="Mọi loại da", Volume="60ML", Tags="Chống nắng, Nhật Bản", Price=620000, Stock=29, ImageUrl="https://images.unsplash.com/photo-1598440947619-2c35fc9aa908?auto=format&fit=crop&w=900&q=80", Description="Sữa chống nắng bền vững, phù hợp hoạt động ngoài trời.", IsActive=true },
        new Product { Name="Simple Refreshing Facial Wash", Brand="Simple", Category="Làm sạch", SkinType="Da nhạy cảm", Volume="150ML", Tags="Dịu nhẹ, Không hương liệu", Price=145000, Stock=40, ImageUrl="https://images.unsplash.com/photo-1580870069867-74c57ee1bb07?auto=format&fit=crop&w=900&q=80", Description="Gel rửa mặt dịu nhẹ dùng hằng ngày cho da nhạy cảm.", IsActive=true },
        new Product { Name="Senka Perfect Whip 120g", Brand="Senka", Category="Làm sạch", SkinType="Mọi loại da", Volume="120G", Tags="Tạo bọt, Làm sạch", Price=95000, Stock=70, ImageUrl="https://images.unsplash.com/photo-1596755389378-c31d21fd1273?auto=format&fit=crop&w=900&q=80", Description="Sữa rửa mặt tạo bọt làm sạch bụi bẩn và bã nhờn.", IsActive=true },
        new Product { Name="Eucerin Pro Acne Solution A.I. Clearing Treatment", Brand="Eucerin", Category="Serum", SkinType="Da mụn", Volume="40ML", Tags="Mụn, Treatment", Price=520000, Stock=22, ImageUrl="https://images.unsplash.com/photo-1625772452859-1c03d5bf1137?auto=format&fit=crop&w=900&q=80", Description="Treatment hỗ trợ chăm sóc da mụn và bề mặt da không đều màu.", IsActive=true },
        new Product { Name="Paula's Choice 2% BHA Liquid Exfoliant", Brand="Paula's Choice", Category="Toner", SkinType="Da dầu mụn", Volume="118ML", Tags="BHA, Tẩy da chết", Price=820000, Stock=21, ImageUrl="https://images.unsplash.com/photo-1616394584738-fc6e612e71b9?auto=format&fit=crop&w=900&q=80", Description="Dung dịch BHA hỗ trợ làm sạch lỗ chân lông và cải thiện mụn ẩn.", IsActive=true },
        new Product { Name="Kiehl's Ultra Facial Cream", Brand="Kiehl's", Category="Kem dưỡng", SkinType="Mọi loại da", Volume="50ML", Tags="Dưỡng ẩm, Cao cấp", Price=950000, Stock=19, ImageUrl="https://images.unsplash.com/photo-1522335789203-aabd1fc54bc9?auto=format&fit=crop&w=900&q=80", Description="Kem dưỡng ẩm kinh điển giúp da mềm mại suốt ngày dài.", IsActive=true },
        new Product { Name="Laneige Water Sleeping Mask", Brand="Laneige", Category="Kem dưỡng", SkinType="Da thiếu nước", Volume="70ML", Tags="Mặt nạ ngủ, Cấp nước", Price=610000, Stock=27, ImageUrl="https://images.unsplash.com/photo-1556228453-efd6c1ff04f6?auto=format&fit=crop&w=900&q=80", Description="Mặt nạ ngủ cấp ẩm giúp da tươi tắn vào sáng hôm sau.", IsActive=true },
        new Product { Name="Innisfree Green Tea Seed Serum", Brand="Innisfree", Category="Serum", SkinType="Mọi loại da", Volume="80ML", Tags="Trà xanh, Cấp ẩm", Price=580000, Stock=32, ImageUrl="https://images.unsplash.com/photo-1585652757141-8837d676fac8?auto=format&fit=crop&w=900&q=80", Description="Serum trà xanh hỗ trợ cấp ẩm và làm mềm da.", IsActive=true }
    };

    foreach (var item in moreProducts)
    {
        if (!db.Products.Any(x => x.Name == item.Name))
        {
            db.Products.Add(item);
        }
    }

    foreach (var p in db.Products.Where(x => string.IsNullOrEmpty(x.ImageUrl) || x.ImageUrl.Contains("ordinary.jpg") || x.ImageUrl.Contains("product.jpg")))
    {
        p.ImageUrl = "https://images.unsplash.com/photo-1620916566398-39f1143ab7be?auto=format&fit=crop&w=900&q=80";
    }

    db.SaveChanges();
}

app.Run();