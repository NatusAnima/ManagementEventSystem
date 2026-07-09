using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace DATA.Models;

public partial class EventSystemContext : DbContext
{
    public EventSystemContext()
    {
    }

    public EventSystemContext(DbContextOptions<EventSystemContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Event> Events { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

    public virtual DbSet<SessionRegistration> SessionRegistrations { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Event__3214EC0751A01F0B");

            entity.ToTable("Event");

            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.EventType).HasMaxLength(50);
            entity.Property(e => e.Location).HasMaxLength(200);
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(200);
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Session__3214EC073900D2B6");

            entity.ToTable("Session");

            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.RoomName).HasMaxLength(50);
            entity.Property(e => e.SpeakerName).HasMaxLength(100);
            entity.Property(e => e.StartTime).HasColumnType("datetime");
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.Event).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK__Session__EventId__3C69FB99");
        });

        modelBuilder.Entity<SessionRegistration>(entity =>
        {
            entity.HasKey(e => new { e.SessionId, e.UserId }).HasName("PK__SessionR__188C1E541BD0E416");

            entity.ToTable("SessionRegistration");

            entity.Property(e => e.RegistrationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Session).WithMany(p => p.SessionRegistrations)
                .HasForeignKey(d => d.SessionId)
                .HasConstraintName("FK__SessionRe__Sessi__3F466844");

            entity.HasOne(d => d.User).WithMany(p => p.SessionRegistrations)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__SessionRe__UserI__403A8C7D");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__User__3214EC07F79F3B14");

            entity.ToTable("User");

            entity.HasIndex(e => e.Email, "UQ__User__A9D10534AE11BE02").IsUnique();

            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.FullName).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
