using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BackendApi.Models;
using System.Collections.Generic;


namespace BackendApi.Data
{
    public class ApplicationDbContext : IdentityDbContext<AppUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        //Database table 
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Parent> Parents { get; set; }
        public DbSet<PendingRegistration> PendingRegistrations { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            //Teacher-AppUser relationship
            builder.Entity<Teacher>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);


            //Admin-AppUser relationship
            builder.Entity<Admin>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            //Student-AppUser relationship
            builder.Entity<Student>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);


            //Course-Teacher relationship
            builder.Entity<Course>()
                .HasOne(c => c.Teacher)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.SetNull);


            //Parent-AppUser relationship
            builder.Entity<Parent>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            //Parent-Student many-to-many relationship
            builder.Entity<Parent>()
                .HasMany(p => p.Students)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "ParentStudent",
                   right => right
                       .HasOne<Student>()
                       .WithMany()
                       .HasForeignKey("StudentsStudentId")
                       .OnDelete(DeleteBehavior.NoAction),
                  left => left
                       .HasOne<Parent>()
                       .WithMany()
                       .HasForeignKey("ParentId")
                       .OnDelete(DeleteBehavior.Cascade),
                 join =>
                 {
                     join.HasKey("ParentId", "StudentsStudentId");
                     join.ToTable("ParentStudents");
                 });

            //PendingRegistration configuration 
            builder.Entity<PendingRegistration>(entity =>
            {
                //A school identifier must be unique within its role
                entity.HasIndex(p => new { p.Role, p.Identifier })
                    .IsUnique();

                //One email address can belong to only one rgistration record
                entity.HasIndex(p => p.Email)
                    .IsUnique();

                entity.Property(p => p.FirstName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(p => p.LastName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(p => p.Email)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(p => p.Identifier)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(p => p.Role)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(p => p.Department)
                    .HasMaxLength(100);

                entity.Property(p => p.Program)
                    .HasMaxLength(150);

                entity.Property(p => p.VerificationCodeHash)
                    .HasMaxLength(256);
            });

        }
    }
}










