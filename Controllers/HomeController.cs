using System.Diagnostics;
using System.Text.RegularExpressions;
using BusBooking.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BusBooking.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Home/Index?from=Galkayo&to=Bosaso
    public async Task<IActionResult> Index(string? from, string? to)
    {
        var trips = _db.BusTrips.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(from))
        {
            trips = trips.Where(t => t.FromCity == from);
        }

        if (!string.IsNullOrWhiteSpace(to))
        {
            trips = trips.Where(t => t.ToCity == to);
        }

        ViewBag.From = from;
        ViewBag.To = to;
        ViewBag.Cities = await _db.BusTrips
            .Select(t => t.FromCity)
            .Union(_db.BusTrips.Select(t => t.ToCity))
            .OrderBy(city => city)
            .ToListAsync();

        var results = await trips
            .OrderBy(t => t.DepartureTime)
            .ToListAsync();

        return View(results);
    }

    // POST: /Home/Book
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int id, string? passengerName, string? phoneNumber)
    {
        passengerName = passengerName?.Trim();
        phoneNumber = phoneNumber?.Trim();

        if (string.IsNullOrWhiteSpace(passengerName) || passengerName.Length > 100)
        {
            TempData["Error"] = "Please enter the passenger's full name (up to 100 characters).";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(phoneNumber) ||
            !Regex.IsMatch(phoneNumber, @"^[0-9+\-\s()]{6,20}$"))
        {
            TempData["Error"] = "Please enter a valid phone number (6-20 digits, spaces, +, - or parentheses).";
            return RedirectToAction(nameof(Index));
        }

        var trip = await _db.BusTrips.FirstOrDefaultAsync(t => t.Id == id);

        if (trip is null)
        {
            TempData["Error"] = "That trip could not be found.";
            return RedirectToAction(nameof(Index));
        }

        if (trip.AvailableSeats <= 0)
        {
            TempData["Error"] = $"Sorry, the {trip.FromCity} → {trip.ToCity} trip is sold out.";
            return RedirectToAction(nameof(Index));
        }

        var booking = new Booking
        {
            PassengerName = passengerName,
            PhoneNumber = phoneNumber,
            BusTripId = trip.Id,
            BookingDate = DateTime.Now
        };

        trip.AvailableSeats -= 1;
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Booking confirmed for {booking.PassengerName}.";
        return RedirectToAction(nameof(Receipt), new { id = booking.Id });
    }

    // GET: /Home/Receipt/5
    public async Task<IActionResult> Receipt(int id)
    {
        var booking = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.BusTrip)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking?.BusTrip is null)
        {
            return NotFound();
        }

        return View(booking);
    }

    // GET: /Home/Bookings (admin)
    public async Task<IActionResult> Bookings()
    {
        var bookings = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.BusTrip)
            .OrderByDescending(b => b.BookingDate)
            .ThenByDescending(b => b.Id)
            .ToListAsync();

        return View(bookings);
    }

    // POST: /Home/DeleteBooking/5 (admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBooking(int id)
    {
        var booking = await _db.Bookings
            .Include(b => b.BusTrip)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking is null)
        {
            TempData["Error"] = "That booking no longer exists.";
            return RedirectToAction(nameof(Bookings));
        }

        // Deleting a booking releases the seat back to the trip.
        if (booking.BusTrip is not null)
        {
            booking.BusTrip.AvailableSeats += 1;
        }

        _db.Bookings.Remove(booking);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Booking #{id} for {booking.PassengerName} was deleted.";
        return RedirectToAction(nameof(Bookings));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
