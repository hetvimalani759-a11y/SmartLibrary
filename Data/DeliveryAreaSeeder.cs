using Microsoft.EntityFrameworkCore;
using SmartLibrary.Models;

namespace SmartLibrary.Data
{
    public static class DeliveryAreaSeeder
    {
        public static async Task SeedAsync(LibraryDbContext context)
        {
            var areas = new Dictionary<string, decimal>
            {
                { "Navrangpura", 30m },
                { "Satellite", 40m },
                { "Maninagar", 30m },
                { "Bopal", 50m },
                { "South Bopal", 50m },
                { "Vastrapur", 30m },
                { "Bodakdev", 40m },
                { "Thaltej", 40m },
                { "Prahlad Nagar", 40m },
                { "Gota", 40m },
                { "Chandkheda", 40m },
                { "Motera", 40m },
                { "Naranpura", 30m },
                { "Paldi", 30m },
                { "Vasna", 30m },
                { "Shahibaug", 30m },
                { "Sabarmati", 40m },
                { "Nikol", 50m },
                { "Naroda", 50m },
                { "Vastral", 50m },
                { "Amraiwadi", 40m },
                { "Isanpur", 40m },
                { "Ghatlodia", 40m },
                { "Ranip", 40m },
                { "Ellisbridge", 30m },
                { "Ambawadi", 30m },
                { "Jodhpur", 40m },
                { "Science City", 50m },
                { "Odhav", 50m },
                { "Asarwa", 40m }
            };

            foreach (var item in areas)
            {
                bool exists = await context.DeliveryAreas
                    .AnyAsync(a => a.AreaName == item.Key);

                if (!exists)
                {
                    context.DeliveryAreas.Add(new DeliveryArea
                    {
                        AreaName = item.Key,
                        DeliveryCharge = item.Value,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    });
                }
            }

            await context.SaveChangesAsync();
        }
    }
}