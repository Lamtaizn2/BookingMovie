using Microsoft.EntityFrameworkCore;

namespace nafCine.Models;

public partial class NafCinemaContext : DbContext
{
    public NafCinemaContext()
    {
    }

    public NafCinemaContext(DbContextOptions<NafCinemaContext> options)
        : base(options)
    {
    }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Movie> Movies { get; set; }

    public virtual DbSet<Cinema> Cinemas { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<Seat> Seats { get; set; }

    public virtual DbSet<Showtime> Showtimes { get; set; }

    public virtual DbSet<Booking> Bookings { get; set; }

    public virtual DbSet<BookingSeat> BookingSeats { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId);

            entity.HasIndex(e => e.Email)
                .IsUnique();

            entity.Property(e => e.FullName)
                .HasMaxLength(100);

            entity.Property(e => e.Email)
                .HasMaxLength(100);

            entity.Property(e => e.Phone)
                .HasMaxLength(20);

            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255);

            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .HasDefaultValue("Customer");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<Movie>(entity =>
        {
            entity.HasKey(e => e.MovieId);

            entity.Property(e => e.Title)
                .HasMaxLength(200);

            entity.Property(e => e.Genre)
                .HasMaxLength(100);

            entity.Property(e => e.PosterUrl)
                .HasMaxLength(255);

            entity.Property(e => e.PosterImageUrl)
                .HasMaxLength(255);

            entity.Property(e => e.TrailerUrl)
                .HasMaxLength(255);

            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Đang chiếu");

            entity.Property(e => e.Director)
                .HasMaxLength(100);

            entity.Property(e => e.Actors)
                .HasMaxLength(500);

            entity.Property(e => e.AgeRating)
                .HasMaxLength(20);
        });

        modelBuilder.Entity<Cinema>(entity =>
        {
            entity.HasKey(e => e.CinemaId);

            entity.Property(e => e.CinemaName)
                .HasMaxLength(150);

            entity.Property(e => e.Address)
                .HasMaxLength(255);

            entity.Property(e => e.City)
                .HasMaxLength(100);

            entity.Property(e => e.ContactInfo)
                .HasMaxLength(100);

            entity.Property(e => e.MapLocation)
                .HasMaxLength(500);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.RoomId);

            entity.Property(e => e.RoomName)
                .HasMaxLength(50);

            entity.HasOne(d => d.Cinema)
                .WithMany(p => p.Rooms)
                .HasForeignKey(d => d.CinemaId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasKey(e => e.SeatId);

            entity.Property(e => e.SeatRow)
                .HasMaxLength(5);

            entity.Property(e => e.SeatType)
                .HasMaxLength(50)
                .HasDefaultValue("Thường");

            entity.HasOne(d => d.Room)
                .WithMany(p => p.Seats)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Showtime>(entity =>
        {
            entity.HasKey(e => e.ShowtimeId);

            entity.Property(e => e.BasePrice)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Movie)
                .WithMany(p => p.Showtimes)
                .HasForeignKey(d => d.MovieId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Room)
                .WithMany(p => p.Showtimes)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.BookingId);

            entity.Property(e => e.BookingDate)
                .HasDefaultValueSql("(getdate())");

            entity.Property(e => e.TotalAmount)
                .HasColumnType("decimal(18, 2)");

            entity.Property(e => e.BookingStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Đã đặt");

            entity.HasOne(d => d.User)
                .WithMany(p => p.Bookings)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Showtime)
                .WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ShowtimeId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<BookingSeat>(entity =>
        {
            entity.HasKey(e => e.BookingSeatId);

            entity.Property(e => e.Price)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Booking)
                .WithMany(p => p.BookingSeats)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Seat)
                .WithMany(p => p.BookingSeats)
                .HasForeignKey(d => d.SeatId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId);

            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(50);

            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Chưa thanh toán");

            entity.HasOne(d => d.Booking)
                .WithMany(p => p.Payments)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}