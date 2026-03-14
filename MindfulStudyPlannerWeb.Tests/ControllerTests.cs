using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Controllers;
using MindfulStudyPlannerWeb.Models;
using Moq;
using System.Security.Claims;
using Xunit;

namespace MindfulStudyPlannerWeb.Tests
{
    //tестове за subjectsController и studySessionController
    public class ControllerTests
    {
        //метод за задаване на фалш. потр.
        private static void SetupUserContext(Controller controller, string userId)
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, userId) };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };
        }

        //subjects controller

        //index връща само предметите на текущия ученик
        [Fact]
        public async Task SubjectsController_Index_ReturnsOnlyCurrentUserSubjects()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();

            //Добавяме предмети за двама ученика
            context.Subjects.AddRange(
                new Subject { Name = "Math", DifficultyLevel = 1, UserId = "user-A" },
                new Subject { Name = "History", DifficultyLevel = 2, UserId = "user-B" },
                new Subject { Name = "Physics", DifficultyLevel = 3, UserId = "user-A" }
            );
            await context.SaveChangesAsync();

            mockUserManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("user-A");

            var controller = new SubjectsController(context, mockUserManager.Object);
            SetupUserContext(controller, "user-A");

            var result = await controller.Index() as ViewResult;
            var model = result?.Model as List<Subject>;

            //Само 2 предмета на user-A
            Assert.NotNull(model);
            Assert.Equal(2, model.Count);
            Assert.All(model, s => Assert.Equal("user-A", s.UserId));
        }

        //Index с нямащи предмети - връща празен списък, не грешка
        [Fact]
        public async Task SubjectsController_Index_EmptyList_ReturnsViewNotError()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            mockUserManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("user-empty");

            var controller = new SubjectsController(context, mockUserManager.Object);
            SetupUserContext(controller, "user-empty");

            var result = await controller.Index() as ViewResult;
            var model = result?.Model as List<Subject>;

            Assert.NotNull(model);
            Assert.Empty(model); // Празен списък - не грешка
        }

        //Create GET - връща изглед
        [Fact]
        public void SubjectsController_Create_Get_ReturnsView()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            var controller = new SubjectsController(context, mockUserManager.Object);

            var result = controller.Create();
            Assert.IsType<ViewResult>(result);
        }

        //Create POST с валидни данни - запазва предмета и пренасочва
        [Fact]
        public async Task SubjectsController_Create_Post_ValidData_SavesAndRedirects()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            mockUserManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("u1");

            var controller = new SubjectsController(context, mockUserManager.Object);
            SetupUserContext(controller, "u1");

            var subject = new Subject { Name = "Biology", DifficultyLevel = 2 };
            var result = await controller.Create(subject) as RedirectToActionResult;

            Assert.NotNull(result);
            Assert.Equal("Index", result.ActionName);

            //Проверяваме дали е записан
            var saved = await context.Subjects.FirstOrDefaultAsync();
            Assert.NotNull(saved);
            Assert.Equal("Biology", saved.Name);
            Assert.Equal("u1", saved.UserId); //UserId е сложен автоматично
        }

        //Delete - само собственикът може да изтрие предмет
        [Fact]
        public async Task SubjectsController_Delete_OtherUsersSubject_ReturnsNotFound()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();

            //Предметът е на друг потребител
            var subject = new Subject { Name = "Art", DifficultyLevel = 1, UserId = "other-user" };
            context.Subjects.Add(subject);
            await context.SaveChangesAsync();

            mockUserManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("current-user");

            var controller = new SubjectsController(context, mockUserManager.Object);
            SetupUserContext(controller, "current-user");

            var result = await controller.Delete(subject.Id);
            Assert.IsType<NotFoundResult>(result); // Не намерен
        }

        //Details с несъществуващо ID - NotFound
        [Fact]
        public async Task SubjectsController_Details_NonExistentId_ReturnsNotFound()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            mockUserManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("u1");

            var controller = new SubjectsController(context, mockUserManager.Object);
            SetupUserContext(controller, "u1");

            var result = await controller.Details(999); // ID не съществува
            Assert.IsType<NotFoundResult>(result);
        }

        //Details с null ID - NotFound
        [Fact]
        public async Task SubjectsController_Details_NullId_ReturnsNotFound()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            var controller = new SubjectsController(context, mockUserManager.Object);

            var result = await controller.Details(null);
            Assert.IsType<NotFoundResult>(result);
        }

        //studysession controller

        //index показва само сесиите на текущия потребител
        [Fact]
        public async Task StudySessionController_Index_ReturnsOnlyCurrentUserSessions()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            var mockGenerator = new Mock<MindfulStudyPlannerWeb.Services.ScheduleGeneratorService>(context);

            var subject = new Subject { Name = "Math", DifficultyLevel = 1, UserId = "u1" };
            context.Subjects.Add(subject);
            await context.SaveChangesAsync();

            //Сесии за двама различни потребители
            context.StudySessions.AddRange(
                new StudySession { UserId = "u1", SubjectId = subject.Id, StartTime = DateTime.Today.AddHours(9), EndTime = DateTime.Today.AddHours(10), Notes = "" },
                new StudySession { UserId = "u2", SubjectId = subject.Id, StartTime = DateTime.Today.AddHours(11), EndTime = DateTime.Today.AddHours(12), Notes = "" }
            );
            await context.SaveChangesAsync();

            mockUserManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns("u1");

            var controller = new StudySessionController(context, mockUserManager.Object, mockGenerator.Object);
            SetupUserContext(controller, "u1");

            var result = await controller.Index() as ViewResult;
            var model = result?.Model as List<StudySession>;

            Assert.NotNull(model);
            Assert.Single(model); //Само 1 сесия
            Assert.Equal("u1", model[0].UserId);
        }

        //Generate GET - връща изглед
        [Fact]
        public void StudySessionController_Generate_Get_ReturnsView()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            var mockGenerator = new Mock<MindfulStudyPlannerWeb.Services.ScheduleGeneratorService>(context);

            var controller = new StudySessionController(context, mockUserManager.Object, mockGenerator.Object);
            var result = controller.Generate();

            Assert.IsType<ViewResult>(result);
        }

        //Generate POST с по-малко от 15 минути - остава на страницата
        [Fact]
        public async Task StudySessionController_Generate_Post_TooFewMinutes_StaysOnPage()
        {
            var context = TestHelpers.GetInMemoryDbContext();
            var mockUserManager = TestHelpers.GetMockUserManager();
            var mockGenerator = new Mock<MindfulStudyPlannerWeb.Services.ScheduleGeneratorService>(context);

            var controller = new StudySessionController(context, mockUserManager.Object, mockGenerator.Object);
            SetupUserContext(controller, "u1");

            var result = await controller.Generate(10); //Само 10 минути - невалидно
            Assert.IsType<ViewResult>(result); //Остава на Generate страницата
        }
    }
}
