// Data/DatabaseSeeder.cs
using GYM_ABD.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace GYM_ABD.Data
{
    public class DatabaseSeeder
    {
        private readonly GymDbContext _context;

        public DatabaseSeeder(GymDbContext context)
        {
            _context = context;
        }

        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public async Task SeedAsync()
        {
            // Check if admin already exists
            if (!_context.Users.Any(u => u.Email == "admin@gym.com"))
            {
                // Create Admin User
                var adminUser = new User
                {
                    Id = Guid.NewGuid(),
                    Email = "admin@gym.com",
                    PasswordHash = HashPassword("Admin@123"),
                    Role = "admin",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(adminUser);

                // Create Trainer User
                var trainerUser = new User
                {
                    Id = Guid.NewGuid(),
                    Email = "trainer@gym.com",
                    PasswordHash = HashPassword("Trainer@123"),
                    Role = "trainer",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(trainerUser);

                // Create Trainer Profile
                var trainer = new Trainer
                {
                    Id = Guid.NewGuid(),
                    UserId = trainerUser.Id,
                    FullName = "John Trainer",
                    Phone = "1234567890",
                    Specialization = "CrossFit & Strength Training",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Trainers.Add(trainer);

                // Create Member User
                var memberUser = new User
                {
                    Id = Guid.NewGuid(),
                    Email = "member@gym.com",
                    PasswordHash = HashPassword("Member@123"),
                    Role = "member",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(memberUser);

                // Create Member Profile
                var member = new Member
                {
                    Id = Guid.NewGuid(),
                    UserId = memberUser.Id,
                    FullName = "Jane Member",
                    Phone = "0987654321",
                    Address = "123 Main St, City",
                    MembershipType = "Premium",
                    MembershipStart = DateTime.UtcNow,
                    MembershipEnd = DateTime.UtcNow.AddMonths(12),
                    IsActive = true,
                    TrainerId = trainer.Id,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Members.Add(member);

                await _context.SaveChangesAsync();
            }
        }
        public static async Task SeedMembershipPlansAsync(GymDbContext context)
        {
            // Check if memberships already exist
            if (await context.Memberships.AnyAsync())
            {
                return; // Already seeded
            }

            var memberships = new List<Membership>
            {
                new Membership
                {
                    Id = Guid.NewGuid(),
                    Type = "Basic",
                    MonthlyPrice = 29.99m,
                    QuarterlyPrice = 79.99m,
                    YearlyPrice = 299.99m,
                    Description = "Access to gym equipment and basic facilities",
                    Benefits = System.Text.Json.JsonSerializer.Serialize(new[]
                    {
                        "Access to gym equipment",
                        "Locker facilities",
                        "Basic workout plan"
                    }),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Membership
                {
                    Id = Guid.NewGuid(),
                    Type = "Standard",
                    MonthlyPrice = 49.99m,
                    QuarterlyPrice = 139.99m,
                    YearlyPrice = 499.99m,
                    Description = "Everything in Basic plus group classes",
                    Benefits = System.Text.Json.JsonSerializer.Serialize(new[]
                    {
                        "All Basic benefits",
                        "Unlimited group classes",
                        "Nutritional guidance",
                        "Free gym merchandise"
                    }),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Membership
                {
                    Id = Guid.NewGuid(),
                    Type = "Premium",
                    MonthlyPrice = 79.99m,
                    QuarterlyPrice = 219.99m,
                    YearlyPrice = 799.99m,
                    Description = "Everything in Standard plus personal training",
                    Benefits = System.Text.Json.JsonSerializer.Serialize(new[]
                    {
                        "All Standard benefits",
                        "4 personal training sessions/month",
                        "Priority class booking",
                        "Guest pass (2/month)",
                        "Wellness assessment"
                    }),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Membership
                {
                    Id = Guid.NewGuid(),
                    Type = "VIP",
                    MonthlyPrice = 129.99m,
                    QuarterlyPrice = 359.99m,
                    YearlyPrice = 1299.99m,
                    Description = "Ultimate fitness experience with all premium benefits",
                    Benefits = System.Text.Json.JsonSerializer.Serialize(new[]
                    {
                        "All Premium benefits",
                        "Unlimited personal training",
                        "24/7 gym access",
                        "Free supplements",
                        "Spa & massage services",
                        "Unlimited guest passes",
                        "Priority equipment access"
                    }),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            };

            context.Memberships.AddRange(memberships);
            await context.SaveChangesAsync();

            Console.WriteLine("✅ Membership plans seeded successfully!");
        }

        public static async Task SeedAllAsync(GymDbContext context)
        {
            await context.Database.EnsureCreatedAsync();
            await SeedMembershipPlansAsync(context);

            // Add more seed methods here as needed
            // await SeedAdminUserAsync(context);
            // await SeedSampleDataAsync(context);
        }
    }
}