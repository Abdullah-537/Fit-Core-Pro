// Models/Membership.cs
using System.ComponentModel.DataAnnotations;

namespace GYM_ABD.Models
{
    public class Membership
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Type { get; set; } // Basic, Standard, Premium, VIP

        [Required]
        public decimal MonthlyPrice { get; set; }

        [Required]
        public decimal QuarterlyPrice { get; set; }

        [Required]
        public decimal YearlyPrice { get; set; }

        public string Description { get; set; }

        // Benefits as JSON or separate properties
        public string Benefits { get; set; } // Store as JSON string

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    // Add this helper class for membership pricing
    public static class MembershipPricing
    {
        public static Dictionary<string, MembershipPlan> Plans = new Dictionary<string, MembershipPlan>
        {
            {
                "Basic", new MembershipPlan
                {
                    Type = "Basic",
                    MonthlyPrice = 29.99m,
                    QuarterlyPrice = 79.99m,
                    YearlyPrice = 299.99m,
                    Description = "Access to gym equipment and basic facilities",
                    Benefits = new List<string>
                    {
                        "Access to gym equipment",
                        "Locker facilities",
                        "Basic workout plan"
                    }
                }
            },
            {
                "Standard", new MembershipPlan
                {
                    Type = "Standard",
                    MonthlyPrice = 49.99m,
                    QuarterlyPrice = 139.99m,
                    YearlyPrice = 499.99m,
                    Description = "Everything in Basic plus group classes",
                    Benefits = new List<string>
                    {
                        "All Basic benefits",
                        "Unlimited group classes",
                        "Nutritional guidance",
                        "Free gym merchandise"
                    }
                }
            },
            {
                "Premium", new MembershipPlan
                {
                    Type = "Premium",
                    MonthlyPrice = 79.99m,
                    QuarterlyPrice = 219.99m,
                    YearlyPrice = 799.99m,
                    Description = "Everything in Standard plus personal training",
                    Benefits = new List<string>
                    {
                        "All Standard benefits",
                        "4 personal training sessions/month",
                        "Priority class booking",
                        "Guest pass (2/month)",
                        "Wellness assessment"
                    }
                }
            },
            {
                "VIP", new MembershipPlan
                {
                    Type = "VIP",
                    MonthlyPrice = 129.99m,
                    QuarterlyPrice = 359.99m,
                    YearlyPrice = 1299.99m,
                    Description = "Ultimate fitness experience with all premium benefits",
                    Benefits = new List<string>
                    {
                        "All Premium benefits",
                        "Unlimited personal training",
                        "24/7 gym access",
                        "Free supplements",
                        "Spa & massage services",
                        "Unlimited guest passes",
                        "Priority equipment access"
                    }
                }
            }
        };

        public static decimal GetPrice(string membershipType, int months)
        {
            if (!Plans.ContainsKey(membershipType))
                return 0;

            var plan = Plans[membershipType];

            return months switch
            {
                1 => plan.MonthlyPrice,
                3 => plan.QuarterlyPrice,
                12 => plan.YearlyPrice,
                _ => plan.MonthlyPrice * months
            };
        }
    }

    public class MembershipPlan
    {
        public string Type { get; set; }
        public decimal MonthlyPrice { get; set; }
        public decimal QuarterlyPrice { get; set; }
        public decimal YearlyPrice { get; set; }
        public string Description { get; set; }
        public List<string> Benefits { get; set; }
    }
}