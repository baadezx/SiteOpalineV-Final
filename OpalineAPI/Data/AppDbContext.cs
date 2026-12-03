using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OpalineAPI.Models;

namespace OpalineAPI.Data
{
    // IdentityDbContext adiciona as tabelas de usuários/roles do ASP.NET Identity ao banco da API.
    public class AppDbContext : IdentityDbContext<Usuario>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Produto> Produtos { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Compra> Compras { get; set; }   // LEGADO (sem endpoints)
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<ItemPedido> ItensPedido { get; set; }
        public DbSet<Endereco> Enderecos { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<FreteOpcao> FreteOpcoes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Produto>(e =>
            {
                e.Property(p => p.Preco).HasColumnType("decimal(18,2)");
                e.Property(p => p.PrecoPromocional).HasColumnType("decimal(18,2)");
                // Linhas antigas recebem a data da migration; novas recebem a data do cadastro (definida no service).
                e.Property(p => p.DataCriacao).HasDefaultValueSql("GETUTCDATE()");
                e.HasIndex(p => p.DataCriacao);
                e.Ignore(p => p.TemPromocao);
                e.Ignore(p => p.PrecoAtual);
            });

            modelBuilder.Entity<Pedido>(e =>
            {
                e.Property(p => p.Status).HasConversion<int>();
                e.Property(p => p.Subtotal).HasColumnType("decimal(18,2)");
                e.Property(p => p.Desconto).HasColumnType("decimal(18,2)");
                e.Property(p => p.Frete).HasColumnType("decimal(18,2)");
                e.Property(p => p.ValorTotal).HasColumnType("decimal(18,2)");
                e.HasOne(p => p.Usuario).WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(p => new { p.UsuarioId, p.DataCriacao });
                e.HasMany(p => p.Itens).WithOne(i => i.Pedido).HasForeignKey(i => i.PedidoId).OnDelete(DeleteBehavior.Cascade);
                e.OwnsOne(p => p.EnderecoEntrega, o =>
                {
                    o.Property(x => x.Cep).HasMaxLength(8).HasColumnName("EntregaCep");
                    o.Property(x => x.Logradouro).HasMaxLength(150).HasColumnName("EntregaLogradouro");
                    o.Property(x => x.Numero).HasMaxLength(20).HasColumnName("EntregaNumero");
                    o.Property(x => x.Complemento).HasMaxLength(80).HasColumnName("EntregaComplemento");
                    o.Property(x => x.Bairro).HasMaxLength(80).HasColumnName("EntregaBairro");
                    o.Property(x => x.Cidade).HasMaxLength(80).HasColumnName("EntregaCidade");
                    o.Property(x => x.Estado).HasMaxLength(2).HasColumnName("EntregaEstado");
                });
            });

            modelBuilder.Entity<ItemPedido>(e =>
            {
                e.Property(i => i.PrecoUnitario).HasColumnType("decimal(18,2)");
                e.Property(i => i.Subtotal).HasColumnType("decimal(18,2)");
                // Produto com pedidos não pode ser apagado (preserva histórico).
                e.HasOne(i => i.Produto).WithMany().HasForeignKey(i => i.ProdutoId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(i => i.ProdutoId);
            });

            modelBuilder.Entity<Endereco>(e =>
            {
                e.Property(x => x.Identificacao).HasMaxLength(40);
                e.Property(x => x.Cep).HasMaxLength(8);
                e.Property(x => x.Logradouro).HasMaxLength(150);
                e.Property(x => x.Numero).HasMaxLength(20);
                e.Property(x => x.Complemento).HasMaxLength(80);
                e.Property(x => x.Bairro).HasMaxLength(80);
                e.Property(x => x.Cidade).HasMaxLength(80);
                e.Property(x => x.Estado).HasMaxLength(2);
                e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => x.UsuarioId);
            });

            modelBuilder.Entity<FreteOpcao>(e =>
            {
                e.Property(x => x.Codigo).HasMaxLength(30);
                e.Property(x => x.Nome).HasMaxLength(80);
                e.Property(x => x.Valor).HasColumnType("decimal(18,2)");
                e.HasIndex(x => x.Codigo).IsUnique();
            });

            modelBuilder.Entity<RefreshToken>(e =>
            {
                e.Property(x => x.TokenHash).HasMaxLength(64);
                e.HasIndex(x => x.TokenHash).IsUnique();
                e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
