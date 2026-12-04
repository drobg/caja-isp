using CajaIsp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CajaIsp.Infrastructure.Persistence.Configurations;

internal class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("rol");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("rolid").ValueGeneratedNever();
        b.Property(e => e.Name).HasColumnName("rolname").HasMaxLength(50).IsUnicode(false).IsRequired();
        b.HasIndex(e => e.Name).IsUnique();
        b.HasData(SeedData.Roles);
    }
}

internal class UserStatusConfiguration : IEntityTypeConfiguration<UserStatus>
{
    public void Configure(EntityTypeBuilder<UserStatus> b)
    {
        b.ToTable("userstatus");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("statusid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.Description).HasColumnName("description").HasMaxLength(50).IsRequired();
        b.HasData(SeedData.UserStatuses);
    }
}

internal class ContractStatusConfiguration : IEntityTypeConfiguration<ContractStatus>
{
    public void Configure(EntityTypeBuilder<ContractStatus> b)
    {
        b.ToTable("statuscontract");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("statusid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.Description).HasColumnName("description").HasMaxLength(50).IsRequired();
        b.HasData(SeedData.ContractStatuses);
    }
}

internal class AttentionTypeConfiguration : IEntityTypeConfiguration<AttentionType>
{
    public void Configure(EntityTypeBuilder<AttentionType> b)
    {
        b.ToTable("attentiontype");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("attentiontypeid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.Description).HasColumnName("description").HasMaxLength(100).IsRequired();
        b.HasData(SeedData.AttentionTypes);
    }
}

internal class AttentionStatusConfiguration : IEntityTypeConfiguration<AttentionStatus>
{
    public void Configure(EntityTypeBuilder<AttentionStatus> b)
    {
        b.ToTable("attentionstatus");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("statusid").ValueGeneratedNever();
        b.Property(e => e.Description).HasColumnName("description").HasMaxLength(30).IsRequired();
        b.HasData(SeedData.AttentionStatuses);
    }
}

internal class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> b)
    {
        b.ToTable("methodpayment");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("methodpaymentid").ValueGeneratedNever();
        b.Property(e => e.Description).HasColumnName("description").HasMaxLength(50).IsRequired();
        b.HasData(SeedData.PaymentMethods);
    }
}

internal class MenuConfiguration : IEntityTypeConfiguration<Menu>
{
    public void Configure(EntityTypeBuilder<Menu> b)
    {
        b.ToTable("menu");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("menuid").ValueGeneratedNever();
        b.Property(e => e.Label).HasColumnName("label").HasMaxLength(50).IsRequired();
        b.Property(e => e.Icon).HasColumnName("icon").HasMaxLength(50).IsUnicode(false);
        b.Property(e => e.Route).HasColumnName("route").HasMaxLength(100).IsUnicode(false);
        b.Property(e => e.ParentId).HasColumnName("parent_id");
        b.Property(e => e.Order).HasColumnName("order");
        b.HasOne<Menu>().WithMany().HasForeignKey(e => e.ParentId);
        b.HasData(SeedData.Menus);
    }
}

internal class RoleMenuConfiguration : IEntityTypeConfiguration<RoleMenu>
{
    public void Configure(EntityTypeBuilder<RoleMenu> b)
    {
        b.ToTable("rol_menu");
        b.HasKey(e => new { e.RoleId, e.MenuId });
        b.Property(e => e.RoleId).HasColumnName("rol_rolid");
        b.Property(e => e.MenuId).HasColumnName("menu_menuid");
        b.HasOne<Role>().WithMany().HasForeignKey(e => e.RoleId);
        b.HasOne(e => e.Menu).WithMany().HasForeignKey(e => e.MenuId);
        b.HasData(SeedData.RoleMenus);
    }
}

internal class TurnSequenceConfiguration : IEntityTypeConfiguration<TurnSequence>
{
    public void Configure(EntityTypeBuilder<TurnSequence> b)
    {
        b.ToTable("turn_sequence");
        b.HasKey(e => new { e.AttentionTypeId, e.SequenceDate });
        b.Property(e => e.AttentionTypeId).HasColumnName("attentiontypeid").HasMaxLength(3).IsUnicode(false);
        b.Property(e => e.SequenceDate).HasColumnName("seq_date");
        b.Property(e => e.LastValue).HasColumnName("last_value");
        b.HasOne<AttentionType>().WithMany().HasForeignKey(e => e.AttentionTypeId);
    }
}
