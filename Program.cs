using BusBooking.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found. Set the ConnectionStrings__DefaultConnection environment variable.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Create the schema and seed Somali intercity routes on first run.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.BusTrips.Any())
    {
        var firstDay = DateTime.Today.AddDays(1);
        var secondDay = DateTime.Today.AddDays(2);

        db.BusTrips.AddRange(
            new BusTrip
            {
                FromCity = "Galkayo",
                ToCity = "Bosaso",
                DepartureTime = firstDay.AddHours(6).AddMinutes(30),
                Price = 25.00m,
                AvailableSeats = 32
            },
            new BusTrip
            {
                FromCity = "Galkayo",
                ToCity = "Mogadishu",
                DepartureTime = firstDay.AddHours(8),
                Price = 30.00m,
                AvailableSeats = 40
            },
            new BusTrip
            {
                FromCity = "Garowe",
                ToCity = "Galkayo",
                DepartureTime = secondDay.AddHours(7),
                Price = 15.00m,
                AvailableSeats = 28
            },
            new BusTrip
            {
                FromCity = "Bosaso",
                ToCity = "Garowe",
                DepartureTime = secondDay.AddHours(9).AddMinutes(15),
                Price = 20.00m,
                AvailableSeats = 36
            });

        db.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Render terminates TLS at its proxy, so the container serves plain HTTP on port 8080.
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Exposed for integration testing.
public partial class Program;
