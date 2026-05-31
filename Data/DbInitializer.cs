using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SweetTreatsBakery.Models;
using SweetTreatsBakery.Helpers;

namespace SweetTreatsBakery.Data
{
    public static class DbInitializer
    {
        public static void Initialize(BakeryDbContext context)
        {
            // Ensure the database is created
            context.Database.EnsureCreated();

            // Add PaymentMethod column for databases created before this field existed
            context.Database.ExecuteSqlRaw(@"
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Orders]') AND name = 'PaymentMethod'
                )
                ALTER TABLE [Orders] ADD [PaymentMethod] nvarchar(30) NOT NULL DEFAULT 'COD';
            ");

            context.Database.ExecuteSqlRaw(@"
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Orders]') AND name = 'PaymentStatus'
                )
                ALTER TABLE [Orders] ADD [PaymentStatus] nvarchar(20) NOT NULL DEFAULT 'PayOnDelivery';
            ");

            context.Database.ExecuteSqlRaw(@"
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Orders]') AND name = 'PaymentReference'
                )
                ALTER TABLE [Orders] ADD [PaymentReference] nvarchar(100) NULL;
            ");

            // Seed User Accounts if empty
            if (!context.UserAccounts.Any())
            {
                var users = new UserAccount[]
                {
                    new UserAccount
                    {
                        Username = "admin",
                        PasswordHash = PasswordHasher.HashPassword("Admin123!"),
                        FullName = "Executive Baker Admin",
                        Email = "admin@sweettreats.com",
                        Phone = "555-0199",
                        Address = "123 Flour Way, Bakery District",
                        Role = "Admin",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new UserAccount
                    {
                        Username = "staff",
                        PasswordHash = PasswordHasher.HashPassword("Staff123!"),
                        FullName = "Pastry Chef Staff",
                        Email = "staff@sweettreats.com",
                        Phone = "555-0188",
                        Address = "456 Yeast Blvd, Bakery District",
                        Role = "Staff",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new UserAccount
                    {
                        Username = "customer",
                        PasswordHash = PasswordHasher.HashPassword("Customer123!"),
                        FullName = "Jane Doe Customer",
                        Email = "jane.doe@example.com",
                        Phone = "555-0177",
                        Address = "789 Sugar Lane, Sweet Town",
                        Role = "Customer",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    }
                };

                context.UserAccounts.AddRange(users);
                context.SaveChanges();
            }

            // Seed Products if empty
            if (!context.Products.Any())
            {
                var products = new Product[]
                {
                    // Cakes
                    new Product
                    {
                        Name = "Classic Chocolate Fudge Cake",
                        Description = "Rich, moist triple-layered chocolate sponge cake enrobed in decadent, dark chocolate fudge frosting. Perfect for celebrations.",
                        Category = "Cakes",
                        Price = 24.99m,
                        StockQuantity = 15,
                        ImageUrl = "https://images.unsplash.com/photo-1578985545062-69928b1d9587?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = true
                    },
                    new Product
                    {
                        Name = "Strawberry Vanilla Dream Cake",
                        Description = "Fluffy vanilla sponge cake layered with fresh organic strawberries and whipped double cream, finished with sweet glaze.",
                        Category = "Cakes",
                        Price = 22.99m,
                        StockQuantity = 10,
                        ImageUrl = "https://images.unsplash.com/photo-1464349118113-ad7e1cd74857?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = true
                    },
                    new Product
                    {
                        Name = "Red Velvet Elegance Cake",
                        Description = "Traditional red velvet sponge with a hint of premium cocoa, layered with signature sweet tang cream cheese frosting.",
                        Category = "Cakes",
                        Price = 26.99m,
                        StockQuantity = 8,
                        ImageUrl = "https://images.unsplash.com/photo-1616541823729-00fe0aacd32c?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = false
                    },

                    // Pastries
                    new Product
                    {
                        Name = "Golden Butter Croissant",
                        Description = "Classic French laminated pastry, hand-rolled with 100% grass-fed butter for a flaky, golden exterior and airy crumb.",
                        Category = "Pastries",
                        Price = 3.49m,
                        StockQuantity = 40,
                        ImageUrl = "https://images.unsplash.com/photo-1555507036-ab1f4038808a?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = true
                    },
                    new Product
                    {
                        Name = "Premium Pain au Chocolat",
                        Description = "Flaky puff pastry wrapped around two batons of rich semi-sweet Belgian dark chocolate. Best served warm.",
                        Category = "Pastries",
                        Price = 3.99m,
                        StockQuantity = 30,
                        ImageUrl = "https://images.unsplash.com/photo-1608198093002-ad4e005484ec?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = false
                    },
                    new Product
                    {
                        Name = "Glazed Cinnamon Roll",
                        Description = "Soft brioche dough filled with spicy Korintje cinnamon sugar, baked golden and topped with cream cheese icing.",
                        Category = "Pastries",
                        Price = 4.29m,
                        StockQuantity = 25,
                        ImageUrl = "https://images.unsplash.com/photo-1509365465985-25d11c17e812?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = true
                    },

                    // Breads
                    new Product
                    {
                        Name = "Artisan Sourdough Loaf",
                        Description = "Naturally leavened sourdough baked in a stone deck oven. Thick caramelized crust with a moist, open wild crumb.",
                        Category = "Breads",
                        Price = 5.99m,
                        StockQuantity = 20,
                        ImageUrl = "https://images.unsplash.com/photo-1549931319-a545dcf3bc73?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = true
                    },
                    new Product
                    {
                        Name = "Traditional French Baguette",
                        Description = "Crisp crust, tender interior, crafted using imported French flour and long fermentation methods.",
                        Category = "Breads",
                        Price = 3.29m,
                        StockQuantity = 35,
                        ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = false
                    },
                    new Product
                    {
                        Name = "Whole Wheat Multigrain Bread",
                        Description = "Nutritious stone-ground whole wheat loaf, loaded with sesame, sunflower, flax, and pumpkin seeds.",
                        Category = "Breads",
                        Price = 4.99m,
                        StockQuantity = 15,
                        ImageUrl = "https://images.unsplash.com/photo-1586444248902-2f64eddc13df?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = false
                    },

                    // Cookies
                    new Product
                    {
                        Name = "Gourmet Chocolate Chip Cookie",
                        Description = "Giant chewy cookie loaded with semi-sweet chocolate chunks and topped with a sprinkle of Maldon sea salt.",
                        Category = "Cookies",
                        Price = 1.99m,
                        StockQuantity = 60,
                        ImageUrl = "https://images.unsplash.com/photo-1499636136210-6f4ee915583e?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = true
                    },
                    new Product
                    {
                        Name = "Classic Cinnamon Oatmeal Raisin",
                        Description = "Old-fashioned rolled oats, plump organic raisins, and warm spices, baked to a perfect chewy soft texture.",
                        Category = "Cookies",
                        Price = 1.89m,
                        StockQuantity = 45,
                        ImageUrl = "https://images.unsplash.com/photo-1558961309-dbdf71791f54?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = false
                    },
                    new Product
                    {
                        Name = "Double Chocolate Macadamia",
                        Description = "Rich Dutch cocoa cookie packed with white chocolate chips and toasted Hawaiian macadamia nuts.",
                        Category = "Cookies",
                        Price = 2.29m,
                        StockQuantity = 40,
                        ImageUrl = "https://images.unsplash.com/photo-1607958996333-41aef7caefaa?w=600&auto=format&fit=crop&q=80",
                        IsFeatured = false
                    }
                };

                context.Products.AddRange(products);
                context.SaveChanges();
            }
        }
    }
}
