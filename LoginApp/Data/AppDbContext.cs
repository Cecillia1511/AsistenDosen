using LoginApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LoginApp.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        public DbSet<User> User { get; set; } = default!;
        public DbSet<TahunAkademik> TahunAkademik { get; set; }
        public DbSet<RekrutmenAsdos> RekrutmenAsdos { get; set; }
        public DbSet<RekrutmenDetail> RekrutmenDetail { get; set; }
        public DbSet<MataKuliahPraktikum> MataKuliah { get; set; }
        public DbSet<Mahasiswa> Mahasiswa { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RekrutmenDetail>()
                .HasKey(rd => new { rd.Rekrutmen_ID, rd.Kode_MK, rd.TahunAkademik_ID, rd.NIM });
        }

        public DbSet<RekrutmenMatkul> RekrutmenMatkul { get; set; }
    }
}
