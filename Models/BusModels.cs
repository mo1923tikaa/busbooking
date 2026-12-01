using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BusBooking.Models;

public class BusTrip
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    [Display(Name = "From")]
    public string FromCity { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "To")]
    public string ToCity { get; set; } = string.Empty;

    [Display(Name = "Departure")]
    public DateTime DepartureTime { get; set; }

    [Range(0.01, 100000)]
    public decimal Price { get; set; }

    [Range(0, 500)]
    [Display(Name = "Seats available")]
    public int AvailableSeats { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    [NotMapped]
    public string Route => $"{FromCity} → {ToCity}";
}

public class Booking
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Passenger name")]
    public string PassengerName { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Display(Name = "Trip")]
    public int BusTripId { get; set; }

    public BusTrip? BusTrip { get; set; }

    [Display(Name = "Booked on")]
    public DateTime BookingDate { get; set; } = DateTime.Now;
}

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<BusTrip> BusTrips => Set<BusTrip>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<BusTrip>(entity =>
        {
            entity.Property(t => t.Price).HasPrecision(10, 2);
            entity.Property(t => t.DepartureTime).HasColumnType("timestamp without time zone");
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.BookingDate).HasColumnType("timestamp without time zone");

            entity.HasOne(b => b.BusTrip)
                .WithMany(t => t.Bookings)
                .HasForeignKey(b => b.BusTripId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
