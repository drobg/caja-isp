using System.Linq.Expressions;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CajaIsp.Infrastructure.Persistence;

public class CajaIspDbContext(DbContextOptions<CajaIspDbContext> options, IFieldEncryptor encryptor)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserStatus> UserStatuses => Set<UserStatus>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Cash> Cashes => Set<Cash>();
    public DbSet<UserCash> UserCashes => Set<UserCash>();
    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<ContractStatus> ContractStatuses => Set<ContractStatus>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AttentionType> AttentionTypes => Set<AttentionType>();
    public DbSet<AttentionStatus> AttentionStatuses => Set<AttentionStatus>();
    public DbSet<Turn> Turns => Set<Turn>();
    public DbSet<Attention> Attentions => Set<Attention>();
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<RoleMenu> RoleMenus => Set<RoleMenu>();
    public DbSet<TurnSequence> TurnSequences => Set<TurnSequence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CajaIspDbContext).Assembly);

        // Correo e identificación del usuario: cifrados AES-256-GCM en BD, en claro en el dominio.
        // Las búsquedas/unicidad usan email_hash e identification_hash (HMAC), nunca estas columnas.
        var encrypted = new ValueConverter<string, string>(v => encryptor.Encrypt(v), v => encryptor.Decrypt(v));
        modelBuilder.Entity<User>().Property(u => u.Email).HasConversion(encrypted);
        modelBuilder.Entity<User>().Property(u => u.Identification).HasConversion(encrypted);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Eliminación lógica: filtro global para toda entidad ISoftDeletable.
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var body = Expression.Not(Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted)));
                entityType.SetQueryFilter(Expression.Lambda(body, parameter));
            }

            // Nunca borrado en cascada: los registros se eliminan lógicamente.
            foreach (var fk in entityType.GetForeignKeys())
                fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
