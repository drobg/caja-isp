using CajaIsp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CajaIsp.Infrastructure.Persistence.Configurations;

internal class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("user");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("userid");
        b.Property(e => e.Username).HasColumnName("username").HasMaxLength(50).IsRequired();
        b.Property(e => e.UsernameNormalized).HasColumnName("username_normalized").HasMaxLength(50).IsRequired();
        b.Property(e => e.Names).HasColumnName("names").HasMaxLength(50).IsRequired();
        b.Property(e => e.Lastnames).HasColumnName("lastnames").HasMaxLength(50).IsRequired();
        // email e identification guardan el texto cifrado (AES-GCM, base64) → longitud mayor al dato plano.
        b.Property(e => e.Email).HasColumnName("email").HasMaxLength(300).IsUnicode(false).IsRequired();
        b.Property(e => e.EmailHash).HasColumnName("email_hash").HasMaxLength(64).IsUnicode(false).IsRequired();
        b.Property(e => e.Identification).HasColumnName("identification").HasMaxLength(100).IsUnicode(false).IsRequired();
        b.Property(e => e.IdentificationHash).HasColumnName("identification_hash").HasMaxLength(64).IsUnicode(false).IsRequired();
        b.Property(e => e.PasswordHash).HasColumnName("password").HasMaxLength(100).IsUnicode(false).IsRequired();
        b.Property(e => e.RoleId).HasColumnName("rol_rolid");
        b.Property(e => e.StatusId).HasColumnName("userstatus_statusid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.ApprovedBy).HasColumnName("userapproval");
        b.Property(e => e.ApprovedAt).HasColumnName("dateapproval");
        b.Property(e => e.FailedAttempts).HasColumnName("failed_attempts").HasDefaultValue(0);
        b.Property(e => e.LastLogin).HasColumnName("last_login");
        b.Property(e => e.IsSessionActive).HasColumnName("is_session_active").HasDefaultValue(false);
        b.Property(e => e.ResetTokenHash).HasColumnName("reset_token_hash").HasMaxLength(64).IsUnicode(false);
        b.Property(e => e.ResetTokenExpires).HasColumnName("reset_token_expires");
        b.MapAudit(createdAt: "creationdate", createdBy: "usercreate");

        b.HasOne(e => e.Role).WithMany().HasForeignKey(e => e.RoleId);
        b.HasOne(e => e.Status).WithMany().HasForeignKey(e => e.StatusId);

        b.HasIndex(e => e.UsernameNormalized).IsUnique().HasFilter(AuditMapping.NotDeleted);
        b.HasIndex(e => e.EmailHash).IsUnique().HasFilter(AuditMapping.NotDeleted);
        b.HasIndex(e => e.IdentificationHash).IsUnique().HasFilter(AuditMapping.NotDeleted);
    }
}

internal class CashConfiguration : IEntityTypeConfiguration<Cash>
{
    public void Configure(EntityTypeBuilder<Cash> b)
    {
        b.ToTable("cash");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("cashid");
        b.Property(e => e.Description).HasColumnName("cashdescription").HasMaxLength(50).IsRequired();
        b.Property(e => e.Active).HasColumnName("active");
        b.MapAudit();
        b.HasMany(e => e.Assignments).WithOne(e => e.Cash).HasForeignKey(e => e.CashId);
        b.Navigation(e => e.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasData(SeedData.Cashes);
    }
}

internal class UserCashConfiguration : IEntityTypeConfiguration<UserCash>
{
    public void Configure(EntityTypeBuilder<UserCash> b)
    {
        b.ToTable("usercash");
        b.HasKey(e => new { e.UserId, e.CashId });
        b.Ignore(e => e.Id);
        b.Property(e => e.UserId).HasColumnName("user_userid");
        b.Property(e => e.CashId).HasColumnName("cash_cashid");
        b.MapAudit();
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId);
    }
}

internal class CashSessionConfiguration : IEntityTypeConfiguration<CashSession>
{
    public void Configure(EntityTypeBuilder<CashSession> b)
    {
        b.ToTable("cash_session");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("cash_session_id");
        b.Property(e => e.CashId).HasColumnName("cash_cashid");
        b.Property(e => e.UserId).HasColumnName("user_userid");
        b.Property(e => e.OpenedAt).HasColumnName("opened_at");
        b.Property(e => e.ClosedAt).HasColumnName("closed_at");
        b.Ignore(e => e.IsOpen);
        b.HasOne(e => e.Cash).WithMany().HasForeignKey(e => e.CashId);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId);

        // Bloqueo a nivel de BD: una sola sesión abierta por caja y por usuario.
        b.HasIndex(e => e.CashId).IsUnique().HasFilter("[closed_at] IS NULL").HasDatabaseName("UX_cash_session_open_cash");
        b.HasIndex(e => e.UserId).IsUnique().HasFilter("[closed_at] IS NULL").HasDatabaseName("UX_cash_session_open_user");
    }
}
