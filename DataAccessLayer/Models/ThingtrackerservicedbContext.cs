using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Models;

public partial class ThingtrackerservicedbContext : DbContext
{
    public ThingtrackerservicedbContext()
    {
    }

    public ThingtrackerservicedbContext(DbContextOptions<ThingtrackerservicedbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

     

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Transactionid).HasName("PK__ACCOUNTS__356DA90E377003EB");

            entity.ToTable("ACCOUNTS");

            entity.Property(e => e.Transactionid)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasColumnName("TRANSACTIONID");
            entity.Property(e => e.AvatarPublicId)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("avatar_public_id");
            entity.Property(e => e.AvatarVersion)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("avatar_version");
            entity.Property(e => e.Borrowerid)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasColumnName("BORROWERID");
            entity.Property(e => e.Borrowername)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasColumnName("BORROWERNAME");
            entity.Property(e => e.Dateoflending)
                .HasDefaultValueSql("(current_date)")
                .HasColumnName("DATEOFLENDING");
            entity.Property(e => e.Lenderid)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasColumnName("LENDERID");
            entity.Property(e => e.Lendername)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasColumnName("LENDERNAME");
            entity.Property(e => e.Objectname)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasColumnName("OBJECTNAME");
            entity.Property(e => e.Returndate).HasColumnName("RETURNDATE");
            entity.Property(e => e.Status)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasDefaultValue("Pending")
                .HasColumnName("STATUS");
            entity.Property(e => e.Timeofagreement)
                .HasColumnType("datetime")
                .HasColumnName("TIMEOFAGREEMENT");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
