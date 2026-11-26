using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetWeb.Models;

namespace VetWeb.Data;

/// <summary>
/// Entity Framework Core database context integrating ASP.NET Core Identity and VetWeb domain entities.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianSpecialty> VeterinarianSpecialties => Set<VeterinarianSpecialty>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();
    public DbSet<UserApiToken> UserApiTokens => Set<UserApiToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Clinic>(entity =>
        {
            entity.HasIndex(c => c.Name);
        });

        builder.Entity<ServiceItem>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(10, 2);
            entity.HasOne(s => s.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Specialty>(entity =>
        {
            entity.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();
            entity.HasIndex(v => v.LicenseNumber).IsUnique();

            entity.HasOne(v => v.User)
                .WithOne(u => u.VeterinarianProfile)
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinarianSpecialty>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.SpecialtyId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.Specialties)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.Specialty)
                .WithMany(s => s.VeterinarianSpecialties)
                .HasForeignKey(vs => vs.SpecialtyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ServiceItemId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.Services)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.ServiceItem)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ServiceItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VetAvailability>(entity =>
        {
            entity.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });

            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasPrecision(6, 2);
            entity.HasIndex(p => new { p.OwnerId, p.Name });

            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VaccinationRecord>(entity =>
        {
            entity.HasIndex(vr => new { vr.PetId, vr.NextDueDate });

            entity.HasOne(vr => vr.Pet)
                .WithMany(p => p.VaccinationRecords)
                .HasForeignKey(vr => vr.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vr => vr.Veterinarian)
                .WithMany(v => v.VaccinationRecords)
                .HasForeignKey(vr => vr.VeterinarianId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.PriceSnapshot).HasPrecision(10, 2);
            entity.HasIndex(a => new { a.VeterinarianId, a.StartTime, a.EndTime });
            entity.HasIndex(a => new { a.PetId, a.StartTime });

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.ServiceItem)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Clinic)
                .WithMany(c => c.Appointments)
                .HasForeignKey(a => a.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ExaminationNote>(entity =>
        {
            entity.HasIndex(e => e.AppointmentId).IsUnique();

            entity.HasOne(e => e.Appointment)
                .WithOne(a => a.ExaminationNote)
                .HasForeignKey<ExaminationNote>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Veterinarian)
                .WithMany(v => v.ExaminationNotes)
                .HasForeignKey(e => e.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<UserApiToken>(entity =>
        {
            entity.HasIndex(t => t.TokenHash).IsUnique();

            entity.HasOne(t => t.User)
                .WithMany(u => u.ApiTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
