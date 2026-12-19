using Healthcare.Devices.Domain.Devices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Healthcare.Devices.Infrastructure.Persistence;

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(d => d.SerialNumber).HasColumnName("serial_number").HasMaxLength(64).IsRequired();
        builder.HasIndex(d => d.SerialNumber).IsUnique();
        builder.Property(d => d.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(32);
        builder.Property(d => d.Model).HasColumnName("model").HasMaxLength(Device.MaxModelLength).IsRequired();
        builder.Property(d => d.FirmwareVersion).HasColumnName("firmware_version").HasMaxLength(Device.MaxFirmwareLength).IsRequired();
        builder.Property(d => d.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16);
        builder.Property(d => d.RegisteredAt).HasColumnName("registered_at");
        builder.Property(d => d.RetiredAt).HasColumnName("retired_at");
        builder.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
        builder.Ignore(d => d.SupportedSignals);
        builder.Ignore(d => d.CurrentAssignment);

        builder.HasMany(d => d.Assignments).WithOne().HasForeignKey(a => a.DeviceId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(d => d.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class DeviceAssignmentConfiguration : IEntityTypeConfiguration<DeviceAssignment>
{
    public void Configure(EntityTypeBuilder<DeviceAssignment> builder)
    {
        builder.ToTable("device_assignments");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.DeviceId).HasColumnName("device_id");
        builder.Property(a => a.PatientId).HasColumnName("patient_id");
        builder.Property(a => a.AssignedAt).HasColumnName("assigned_at");
        builder.Property(a => a.UnassignedAt).HasColumnName("unassigned_at");
        builder.Ignore(a => a.IsOpen);
        builder.HasIndex(a => a.PatientId);
        builder.ToTable(t => t.HasCheckConstraint("ck_device_assignments_interval", "unassigned_at IS NULL OR unassigned_at > assigned_at"));
        // The exclusion constraint (no overlapping intervals per device) is added with raw SQL in the
        // InitialCreate migration because EF Core cannot model exclusion constraints.
    }
}
