using Microsoft.EntityFrameworkCore;
using SitePecasEletricas.Data.Entities;

namespace SitePecasEletricas.Data;

/// <summary>
/// Contexto do EF Core para acesso ao banco SQLite.
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Tabela principal de ofertas.
    public DbSet<PartOfferEntity> PartOffers => Set<PartOfferEntity>();

    // Tabela de histórico de preços para analytics.
    public DbSet<PriceHistoryEntity> PriceHistories => Set<PriceHistoryEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuracao minima para garantir constraints uteis e indices de busca.
        var entity = modelBuilder.Entity<PartOfferEntity>();

        entity.ToTable("part_offers");

        entity.HasKey(x => x.Id);

        entity.Property(x => x.Name).IsRequired().HasMaxLength(180);
        entity.Property(x => x.PieceName).IsRequired().HasMaxLength(60);
        entity.Property(x => x.Voltage).IsRequired().HasMaxLength(30);
        entity.Property(x => x.Power).IsRequired().HasMaxLength(30);
        entity.Property(x => x.ConnectorType).IsRequired().HasMaxLength(50);
        entity.Property(x => x.VehicleType).IsRequired().HasMaxLength(30);
        entity.Property(x => x.SourceUrl).IsRequired().HasMaxLength(400);
        entity.Property(x => x.SourceName).IsRequired().HasMaxLength(80);

        entity.HasIndex(x => x.PieceName);
        entity.HasIndex(x => x.Voltage);
        entity.HasIndex(x => x.Power);
        entity.HasIndex(x => x.VehicleType);

        // Configuracao de historico de precos
        var history = modelBuilder.Entity<PriceHistoryEntity>();
        history.ToTable("price_history");
        history.HasKey(x => x.Id);
        history.Property(x => x.PartOfferId).IsRequired();
        history.Property(x => x.Price).HasPrecision(10, 2);
        history.Property(x => x.RecordedAtUtc).IsRequired();
        history.Property(x => x.SourceName).IsRequired().HasMaxLength(80);
        history.HasOne(x => x.PartOffer).WithMany().HasForeignKey(x => x.PartOfferId);
        history.HasIndex(x => x.PartOfferId);
        history.HasIndex(x => x.RecordedAtUtc);
    }
}
