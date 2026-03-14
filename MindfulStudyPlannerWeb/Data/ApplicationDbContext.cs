using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Data
{
    // Връзката с базата данни
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        // Таблиците
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Exam> Exams { get; set; }
        public DbSet<StudySession> StudySessions { get; set; }
        public DbSet<Classroom> Classrooms { get; set; }
        public DbSet<ClassroomStudent> ClassroomStudents { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Съставен ключ за свързващата таблица - комбинацията ученик+стая е уникална
            builder.Entity<ClassroomStudent>()
                .HasKey(cs => new { cs.StudentId, cs.ClassroomId });

            // Ученик -> много стаи
            builder.Entity<ClassroomStudent>()
                .HasOne(cs => cs.Student)
                .WithMany(u => u.ClassroomStudents)
                .HasForeignKey(cs => cs.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Стая -> много ученици
            builder.Entity<ClassroomStudent>()
                .HasOne(cs => cs.Classroom)
                .WithMany(c => c.ClassroomStudents)
                .HasForeignKey(cs => cs.ClassroomId)
                .OnDelete(DeleteBehavior.Cascade);

            // Учителят не може да се изтрие докато има стаи
            builder.Entity<Classroom>()
                .HasOne(c => c.Teacher)
                .WithMany(u => u.TaughtClassrooms)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            // Предметът на изпит е незадължителен - учителите не го попълват
            builder.Entity<Exam>()
                .HasOne(e => e.Subject)
                .WithMany(s => s.Exams)
                .HasForeignKey(e => e.SubjectId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // Изтриването на стая слага null на изпитите й
            builder.Entity<Exam>()
                .HasOne(e => e.Classroom)
                .WithMany(c => c.Exams)
                .HasForeignKey(e => e.ClassroomId)
                .OnDelete(DeleteBehavior.SetNull);

            // Предметът не може да се изтрие докато има сесии
            builder.Entity<StudySession>()
                .HasOne(ss => ss.Subject)
                .WithMany(s => s.StudySessions)
                .HasForeignKey(ss => ss.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // Потребителят не може да се изтрие докато има сесии
            builder.Entity<StudySession>()
                .HasOne(ss => ss.User)
                .WithMany(u => u.StudySessions)
                .HasForeignKey(ss => ss.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Потребителят не може да се изтрие докато има предмети
            builder.Entity<Subject>()
                .HasOne(s => s.User)
                .WithMany(u => u.Subjects)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
