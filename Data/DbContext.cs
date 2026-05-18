using Microsoft.EntityFrameworkCore;
using Niezken.Models;

namespace Niezken.Data
{
    // ============================
    // APPLICATION DATABASE CONTEXT
    // Defines the EF Core context for the application
    // Handles database access for Users, Bookings, Ships, Routes, Ports, etc.
    // ============================
    public class AppDbContext : DbContext
    {
        // Constructor: accepts DbContextOptions injected via dependency injection
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // ============================
        // DATABASE TABLES / ENTITIES
        // Each DbSet corresponds to a table in the database
        // ============================

        // Users table: stores application users (passengers, staff, admin)
        public DbSet<User> Users { get; set; }

        // Bookings table: stores booking records linked to users and ships
        public DbSet<Booking> Bookings { get; set; }

        // ActivityLogs table: tracks user or system actions for auditing
        public DbSet<ActivityLog> ActivityLogs { get; set; }

        // Ships table: stores ship information used for bookings
        public DbSet<Ship> Ships { get; set; }

        // Routes table: stores route information between ports
        public DbSet<Routes> Route { get; set; }

        // Ports table: stores ports information (origin and destination)
        public DbSet<Port> Ports { get; set; }

        // Accommodations table: stores types of accommodations available on ships
        public DbSet<Accommodation> Accommodations { get; set; }
    }
}
