using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Veri;

// Sınıflarımız ile SQL Server tabloları arasındaki bağlantı.
public class PortfoyContext : DbContext
{
    // Programın kullandığı bağlantı, adresi .env dosyasından okunur.
    public PortfoyContext() { }

    // Bağlantı ayarları dışarıdan verilir, testler kendi veritabanını böyle kullanır.
    public PortfoyContext(DbContextOptions<PortfoyContext> ayarlar) : base(ayarlar) { }

    // Portföyler tablosu.
    public DbSet<Portfoy> Portfoyler => Set<Portfoy>();

    // Varlıklar tablosu. Hisse, altın, döviz ve kripto aynı tabloda durur.
    public DbSet<Varlik> Varliklar => Set<Varlik>();

    // İşlemler tablosu.
    public DbSet<Islem> Islemler => Set<Islem>();

    // Hedef dağılımlar tablosu.
    public DbSet<HedefDagilim> HedefDagilimlar => Set<HedefDagilim>();

    // Hangi veritabanına bağlanılacağını belirler.
    protected override void OnConfiguring(DbContextOptionsBuilder ayarlar)
    {
        // Ayarlar dışarıdan verildiyse değiştirilmez.
        if (ayarlar.IsConfigured)
            return;

        var baglanti = new SqlConnectionStringBuilder
        {
            // Docker'da çalışan SQL Server'ın adresi. Port doluysa .env dosyasında başka port yazılabilir.
            DataSource = $"127.0.0.1,{EnvDosyasi.Oku("VERITABANI_PORTU", "1433")}",
            InitialCatalog = "PortfoyTakip",
            UserID = "sa",
            Password = EnvDosyasi.Oku("SA_PAROLA"),

            // Docker'daki SQL Server kendi ürettiği sertifikayı kullanır, bu bilgisayarda ona güvenilir.
            TrustServerCertificate = true
        };

        ayarlar.UseSqlServer(baglanti.ConnectionString);
    }

    // Bütün ondalıklı sayılar virgülden sonra 8 basamakla saklanır, kripto için gereklidir.
    protected override void ConfigureConventions(ModelConfigurationBuilder kurallar)
    {
        kurallar.Properties<decimal>().HavePrecision(28, 8);
    }

    // Tabloların ayrıntılarını ve ilişkilerini belirler.
    protected override void OnModelCreating(ModelBuilder model)
    {
        // Sıralama ve arama Türkçe harflere göre yapılır.
        model.UseCollation("Turkish_100_CI_AS");

        model.Entity<Portfoy>(portfoy =>
        {
            // Aynı adla iki portföy olamaz.
            portfoy.Property(p => p.Ad).HasMaxLength(Portfoy.EnFazlaAdUzunlugu);
            portfoy.HasIndex(p => p.Ad).IsUnique();
        });

        model.Entity<Varlik>(varlik =>
        {
            // Satırın hangi sınıfa ait olduğu VarlikTuru sütununda tutulur.
            varlik.HasDiscriminator<string>("VarlikTuru")
                .HasValue<Hisse>("Hisse")
                .HasValue<Altin>("Altin")
                .HasValue<Doviz>("Doviz")
                .HasValue<Kripto>("Kripto");
            varlik.Property("VarlikTuru").HasMaxLength(20);
            varlik.Property(v => v.Sembol).HasMaxLength(20);
            varlik.Property(v => v.Ad).HasMaxLength(100);

            // Aynı türde aynı sembol iki kez kaydedilemez.
            varlik.HasIndex("VarlikTuru", nameof(Varlik.Sembol)).IsUnique();
        });

        // Altının birimi sayı yerine yazı olarak saklanır.
        model.Entity<Altin>().Property(a => a.AltinBirimi).HasConversion<string>().HasMaxLength(20);

        model.Entity<HedefDagilim>(hedef =>
        {
            hedef.Property(h => h.VarlikTuru).HasMaxLength(20);
            hedef.Property(h => h.Yuzde).HasPrecision(5, 2);

            // Hatalı yüzde programı atlayıp gelse bile veritabanı kabul etmez.
            hedef.ToTable(tablo => tablo.HasCheckConstraint("CK_HedefDagilimlar_Yuzde", "[Yuzde] > 0 AND [Yuzde] <= 100"));

            // Bir portföyde her türün tek hedefi olur.
            hedef.HasIndex(h => new { h.PortfoyId, h.VarlikTuru }).IsUnique();

            // Portföy silinirse hedefleri de silinir.
            hedef.HasOne(h => h.Portfoy).WithMany(p => p.Hedefler)
                .HasForeignKey(h => h.PortfoyId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Islem>(islem =>
        {
            // Alış ve satış sayı yerine yazı olarak saklanır.
            islem.Property(i => i.Tur).HasConversion<string>().HasMaxLength(10);

            // Portföy silinirse içindeki işlemler de silinir.
            islem.HasOne(i => i.Portfoy).WithMany(p => p.Islemler)
                .HasForeignKey(i => i.PortfoyId).OnDelete(DeleteBehavior.Cascade);

            // İşlemi olan varlık silinemez.
            islem.HasOne(i => i.Varlik).WithMany()
                .HasForeignKey(i => i.VarlikId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
