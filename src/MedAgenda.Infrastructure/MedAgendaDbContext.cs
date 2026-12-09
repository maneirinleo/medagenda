using MedAgenda.Domain;
using Microsoft.EntityFrameworkCore;

namespace MedAgenda.Infrastructure;

public class MedAgendaDbContext(DbContextOptions<MedAgendaDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(120).IsRequired();
            e.Property(p => p.Email).HasMaxLength(160).IsRequired();
            e.HasIndex(p => p.Email).IsUnique();
        });

        modelBuilder.Entity<Doctor>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.Name).HasMaxLength(120).IsRequired();
            e.Property(d => d.Specialty).HasMaxLength(80).IsRequired();
            e.Property(d => d.Crm).HasMaxLength(20).IsRequired();
            e.HasIndex(d => d.Crm).IsUnique();
        });

        modelBuilder.Entity<Appointment>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.CancellationReason).HasMaxLength(300);
            e.HasOne<Patient>().WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Doctor>().WithMany().HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(a => new { a.DoctorId, a.StartsAt });
        });
    }
}