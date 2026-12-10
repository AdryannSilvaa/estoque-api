using EstoqueApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EstoqueApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Movimentacao> Movimentacoes => Set<Movimentacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Produto>(e =>
        {
            e.ToTable("produtos");
            e.HasIndex(p => p.Sku).IsUnique();
            e.Property(p => p.Sku).HasMaxLength(40).IsRequired();
            e.Property(p => p.Nome).HasMaxLength(150).IsRequired();
            e.Property(p => p.Descricao).HasMaxLength(1000);
            e.Property(p => p.Categoria).HasMaxLength(60).IsRequired();
            e.Property(p => p.PrecoCusto).HasPrecision(18, 4);
            e.Property(p => p.PrecoVenda).HasPrecision(18, 2);
            e.Ignore(p => p.AbaixoDoMinimo);
            e.Ignore(p => p.MargemPercentual);
        });

        modelBuilder.Entity<Movimentacao>(e =>
        {
            e.ToTable("movimentacoes");
            e.HasIndex(m => new { m.ProdutoId, m.Data });
            e.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
            e.Property(m => m.CustoUnitario).HasPrecision(18, 4);
            e.Property(m => m.Observacao).HasMaxLength(500);
            e.HasOne(m => m.Produto)
                .WithMany(p => p.Movimentacoes)
                .HasForeignKey(m => m.ProdutoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
