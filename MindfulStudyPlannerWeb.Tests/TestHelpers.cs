using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;
using Moq;

namespace MindfulStudyPlannerWeb.Tests
{
    //  методи изплвн в мн тестове
    public static class TestHelpers
    {
        // Създава нова бд в паметта за вс тест
        public static ApplicationDbContext GetInMemoryDbContext(string dbName = "")
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(dbName == "" ? Guid.NewGuid().ToString() : dbName)
                .Options;
            return new ApplicationDbContext(options);
        }

        //UserManager - не можем да го инст директно
        public static Mock<UserManager<ApplicationUser>> GetMockUserManager()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            var mock = new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);
            return mock;
        }

        //създ тест учн
        public static ApplicationUser CreateStudent(string id = "student-1", string email = "test@test.com")
        {
            return new ApplicationUser
            {
                Id = id,
                UserName = email,
                Email = email,
                FullName = "Test Student"
            };
        }

        //създ тест учт
        public static ApplicationUser CreateTeacher(string id = "teacher-1", string email = "teacher@test.com")
        {
            return new ApplicationUser
            {
                Id = id,
                UserName = email,
                Email = email,
                FullName = "Test Teacher"
            };
        }

        //създ тест прдмт
        public static Subject CreateSubject(string userId, int difficulty = 2, string name = "Math")
        {
            return new Subject
            {
                Name = name,
                DifficultyLevel = difficulty,
                UserId = userId
            };
        }

        //създ тест изпт за няква дата
        public static Exam CreateExam(int subjectId, DateTime date, string title = "Test Exam")
        {
            return new Exam
            {
                Title = title,
                OriginalDate = date,
                ScheduledDate = date,
                SubjectId = subjectId,
                IsDeleted = false
            };
        }
    }
}
