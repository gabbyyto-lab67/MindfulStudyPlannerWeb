using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Exam> Exams { get; set; }
        public DbSet<StudySession> StudySessions { get; set; }
        public DbSet<Classroom> Classrooms { get; set; }
        public DbSet<ClassroomStudent> ClassroomStudents { get; set; }
        public DbSet<ExamGrade> ExamGrades { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ClassroomStudent>()
                .HasKey(cs => new { cs.StudentId, cs.ClassroomId });

            builder.Entity<ClassroomStudent>()
                .HasOne(cs => cs.Student)
                .WithMany(u => u.ClassroomStudents)
                .HasForeignKey(cs => cs.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ClassroomStudent>()
                .HasOne(cs => cs.Classroom)
                .WithMany(c => c.ClassroomStudents)
                .HasForeignKey(cs => cs.ClassroomId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Classroom>()
                .HasOne(c => c.Teacher)
                .WithMany(u => u.TaughtClassrooms)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Exam>()
                .HasOne(e => e.Subject)
                .WithMany(s => s.Exams)
                .HasForeignKey(e => e.SubjectId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Exam>()
                .HasOne(e => e.Classroom)
                .WithMany(c => c.Exams)
                .HasForeignKey(e => e.ClassroomId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<StudySession>()
                .HasOne(ss => ss.Subject)
                .WithMany(s => s.StudySessions)
                .HasForeignKey(ss => ss.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StudySession>()
                .HasOne(ss => ss.User)
                .WithMany(u => u.StudySessions)
                .HasForeignKey(ss => ss.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Subject>()
                .HasOne(s => s.User)
                .WithMany(u => u.Subjects)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ExamGrade → Exam
            builder.Entity<ExamGrade>()
                .HasOne(eg => eg.Exam)
                .WithMany()
                .HasForeignKey(eg => eg.ExamId)
                .OnDelete(DeleteBehavior.Cascade);

            // ExamGrade → Student
            builder.Entity<ExamGrade>()
                .HasOne(eg => eg.Student)
                .WithMany()
                .HasForeignKey(eg => eg.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Уникална оценка: 1 ученик = 1 изпит = 1 оценка
            builder.Entity<ExamGrade>()
                .HasIndex(eg => new { eg.ExamId, eg.StudentId })
                .IsUnique();
        }
    }
}
