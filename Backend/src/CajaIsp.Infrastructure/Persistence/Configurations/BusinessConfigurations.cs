using CajaIsp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CajaIsp.Infrastructure.Persistence.Configurations;

internal class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.ToTable("service");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("serviceid");
        b.Property(e => e.Name).HasColumnName("servicename").HasMaxLength(100).IsRequired();
        b.Property(e => e.Description).HasColumnName("servicedescription").HasMaxLength(150).IsRequired();
        b.Property(e => e.SpeedMbps).HasColumnName("speed_mbps");
        b.Property(e => e.Price).HasColumnName("price").HasPrecision(10, 2);
        b.MapAudit();
        b.HasMany(e => e.Devices).WithOne().HasForeignKey(e => e.ServiceId);
        b.Navigation(e => e.Devices).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasData(SeedData.Services);
    }
}

internal class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> b)
    {
        b.ToTable("device");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("deviceid");
        b.Property(e => e.Name).HasColumnName("devicename").HasMaxLength(50).IsRequired();
        b.Property(e => e.ServiceId).HasColumnName("service_serviceid");
        b.MapAudit();
        b.HasData(SeedData.Devices);
    }
}

internal class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> b)
    {
        b.ToTable("client");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("clientid");
        b.Property(e => e.Names).HasColumnName("name").HasMaxLength(50).IsRequired();
        b.Property(e => e.Lastnames).HasColumnName("lastname").HasMaxLength(50).IsRequired();
        b.Property(e => e.Identification).HasColumnName("identification").HasMaxLength(13).IsUnicode(false).IsRequired();
        b.Property(e => e.Email).HasColumnName("email").HasMaxLength(120).IsRequired();
        b.Property(e => e.PhoneNumber).HasColumnName("phonenumber").HasMaxLength(13).IsUnicode(false).IsRequired();
        b.Property(e => e.Address).HasColumnName("address").HasMaxLength(100).IsRequired();
        b.Property(e => e.ReferenceAddress).HasColumnName("referenceaddress").HasMaxLength(100).IsRequired();
        b.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.MapAudit();
        b.HasIndex(e => e.Identification).IsUnique().HasFilter(AuditMapping.NotDeleted);
    }
}

internal class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> b)
    {
        b.ToTable("contract");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("contractid");
        b.Property(e => e.StartDate).HasColumnName("startdate");
        b.Property(e => e.EndDate).HasColumnName("enddate");
        b.Property(e => e.ServiceId).HasColumnName("service_serviceid");
        b.Property(e => e.StatusId).HasColumnName("statuscontract_statusid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.ClientId).HasColumnName("client_clientid");
        b.Property(e => e.PaymentMethodId).HasColumnName("methodpayment_methodpaymentid");
        b.Ignore(e => e.IsCurrent);
        b.MapAudit();
        b.HasOne(e => e.Service).WithMany().HasForeignKey(e => e.ServiceId);
        b.HasOne(e => e.Status).WithMany().HasForeignKey(e => e.StatusId);
        b.HasOne(e => e.Client).WithMany().HasForeignKey(e => e.ClientId);
        b.HasOne(e => e.PaymentMethod).WithMany().HasForeignKey(e => e.PaymentMethodId);
        b.HasIndex(e => new { e.ClientId, e.StatusId });
    }
}

internal class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("payments");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("paymentid");
        b.Property(e => e.PaymentDate).HasColumnName("paymentdate");
        b.Property(e => e.ClientId).HasColumnName("client_clientid");
        b.Property(e => e.ContractId).HasColumnName("contract_contractid");
        b.Property(e => e.Amount).HasColumnName("amount").HasPrecision(10, 2);
        b.MapAudit();
        b.HasOne(e => e.Client).WithMany().HasForeignKey(e => e.ClientId);
        b.HasOne(e => e.Contract).WithMany().HasForeignKey(e => e.ContractId);
    }
}

internal class TurnConfiguration : IEntityTypeConfiguration<Turn>
{
    public void Configure(EntityTypeBuilder<Turn> b)
    {
        b.ToTable("turn");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("turnid");
        b.Property(e => e.Description).HasColumnName("description").HasMaxLength(6).IsUnicode(false).IsFixedLength().IsRequired();
        b.Property(e => e.Date).HasColumnName("date");
        b.Property(e => e.CashId).HasColumnName("cash_cashid");
        b.Property(e => e.GestorUserId).HasColumnName("usergestorid");
        b.Property(e => e.AttentionTypeId).HasColumnName("attentiontype_attentiontypeid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.Status).HasColumnName("status").HasMaxLength(3).IsUnicode(false).IsRequired();
        b.Property(e => e.AttendedBy).HasColumnName("attended_by");
        b.Property(e => e.AttendedAt).HasColumnName("attended_at");
        b.MapAudit();
        b.HasOne(e => e.Cash).WithMany().HasForeignKey(e => e.CashId);
        b.HasOne(e => e.AttentionType).WithMany().HasForeignKey(e => e.AttentionTypeId);
        b.HasOne<User>().WithMany().HasForeignKey(e => e.GestorUserId);
        b.HasOne<User>().WithMany().HasForeignKey(e => e.AttendedBy);
        b.HasIndex(e => new { e.CashId, e.Status });
        b.HasIndex(e => e.Date);
    }
}

internal class AttentionConfiguration : IEntityTypeConfiguration<Attention>
{
    public void Configure(EntityTypeBuilder<Attention> b)
    {
        b.ToTable("attention");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("attentionid");
        b.Property(e => e.TurnId).HasColumnName("turn_turnid");
        b.Property(e => e.ClientId).HasColumnName("client_clientid");
        b.Property(e => e.AttentionTypeId).HasColumnName("attentiontype_attentiontypeid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.StatusId).HasColumnName("attentionstatus_statusid");
        b.MapAudit();
        b.HasOne(e => e.Turn).WithMany().HasForeignKey(e => e.TurnId);
        b.HasOne(e => e.Client).WithMany().HasForeignKey(e => e.ClientId);
        b.HasOne(e => e.AttentionType).WithMany().HasForeignKey(e => e.AttentionTypeId);
        b.HasOne(e => e.Status).WithMany().HasForeignKey(e => e.StatusId);
    }
}
