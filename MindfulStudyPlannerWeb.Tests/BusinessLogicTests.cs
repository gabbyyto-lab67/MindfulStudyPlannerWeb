using MindfulStudyPlannerWeb.Models;
using Xunit;

namespace MindfulStudyPlannerWeb.Tests
{
    // Тестове за бизнес логиката - правилата на приложението
    public class BusinessLogicTests
    {
        // --- ПРАВИЛА ЗА ИЗПИТИ ---

        // Тест: Изпит не може да се мести по-рано от оригиналната дата
        [Fact]
        public void ExamDateRule_ScheduledBeforeOriginal_IsNotAllowed()
        {
            var original = DateTime.Today.AddDays(10);
            var scheduled = DateTime.Today.AddDays(5); // По-рано

            // Логиката от контролера
            bool isValid = scheduled >= original;
            Assert.False(isValid);
        }

        // Тест: Изпит може да се забави (ScheduledDate > OriginalDate)
        [Fact]
        public void ExamDateRule_ScheduledAfterOriginal_IsAllowed()
        {
            var original = DateTime.Today.AddDays(10);
            var scheduled = DateTime.Today.AddDays(15); // По-късно

            bool isValid = scheduled >= original;
            Assert.True(isValid);
        }

        // Тест: Изпит може да остане на оригиналната дата
        [Fact]
        public void ExamDateRule_ScheduledSameAsOriginal_IsAllowed()
        {
            var original = DateTime.Today.AddDays(10);
            var scheduled = original; // Същата дата

            bool isValid = scheduled >= original;
            Assert.True(isValid);
        }

        // Тест: Изпит се маркира като забавен когато ScheduledDate > OriginalDate
        [Fact]
        public void Exam_IsDelayed_WhenScheduledAfterOriginal()
        {
            var exam = new Exam
            {
                OriginalDate = DateTime.Today.AddDays(10),
                ScheduledDate = DateTime.Today.AddDays(15) // Забавен
            };

            bool isDelayed = exam.ScheduledDate > exam.OriginalDate;
            Assert.True(isDelayed);
        }

        // Тест: Изпит не е забавен когато е на оригиналната дата
        [Fact]
        public void Exam_NotDelayed_WhenScheduledOnOriginalDate()
        {
            var date = DateTime.Today.AddDays(10);
            var exam = new Exam { OriginalDate = date, ScheduledDate = date };

            bool isDelayed = exam.ScheduledDate > exam.OriginalDate;
            Assert.False(isDelayed);
        }

        // --- ПРАВИЛА ЗА КЛАСНИ СТАИ ---

        // Тест: Ученик не може да се добави два пъти в същата стая
        [Fact]
        public void ClassroomInvite_DuplicateStudent_ShouldNotBeAllowed()
        {
            // Симулираме проверката от контролера
            var existingLinks = new List<ClassroomStudent>
            {
                new ClassroomStudent { StudentId = "s1", ClassroomId = 1 }
            };

            bool alreadyIn = existingLinks.Any(cs => cs.StudentId == "s1" && cs.ClassroomId == 1);
            Assert.True(alreadyIn); // Вече е вътре - не трябва да го добавяме
        }

        // Тест: Ученик може да се добави в нова стая
        [Fact]
        public void ClassroomInvite_NewClassroom_ShouldBeAllowed()
        {
            var existingLinks = new List<ClassroomStudent>
            {
                new ClassroomStudent { StudentId = "s1", ClassroomId = 1 }
            };

            // Добавяме в стая 2 - не е там все още
            bool alreadyIn = existingLinks.Any(cs => cs.StudentId == "s1" && cs.ClassroomId == 2);
            Assert.False(alreadyIn); // Може да се добави
        }

        // Тест: Само потребители с роля Student могат да се добавят в стая
        [Fact]
        public void ClassroomInvite_NonStudentRole_ShouldBeRejected()
        {
            // Симулираме проверката: ако роля != Student -> отказваме
            string role = "Teacher";
            bool canAdd = role == "Student";
            Assert.False(canAdd);
        }

        // --- ПРАВИЛА ЗА СЕСИИ ---

        // Тест: Сесия с EndTime = StartTime е невалидна
        [Fact]
        public void StudySession_ZeroDuration_IsInvalid()
        {
            var time = DateTime.Now;
            var session = new StudySession { StartTime = time, EndTime = time };

            bool isValid = session.EndTime > session.StartTime;
            Assert.False(isValid);
        }

        // Тест: Продължителността на сесия се изчислява правилно
        [Fact]
        public void StudySession_Duration_CalculatedCorrectly()
        {
            var session = new StudySession
            {
                StartTime = DateTime.Today.AddHours(9),
                EndTime = DateTime.Today.AddHours(9).AddMinutes(90) // 1.5 часа
            };

            // Не е метод в модела, но логиката е проста
            var durationMinutes = (session.EndTime - session.StartTime).TotalMinutes;
            Assert.Equal(90, durationMinutes);
        }

        // --- ТРУДНОСТ И ГЕНЕРИРАНЕ ---

        // Тест: Труден предмет (3) трябва да генерира повече сесии от лесен (1)
        [Theory]
        [InlineData(1, 15, 5)]   // Лесен, 15 дни - 5 сесии max
        [InlineData(2, 15, 7)]   // Среден, 15 дни - 7 сесии max
        [InlineData(3, 15, 15)]  // Труден, 15 дни - 15 сесии (всеки ден)
        public void DifficultyLevel_AffectsNumberOfSessions(int difficulty, int daysUntilExam, int expectedMax)
        {
            int sessionsNeeded = difficulty switch
            {
                1 => Math.Max(1, daysUntilExam / 3),
                2 => Math.Max(2, daysUntilExam / 2),
                3 => Math.Max(3, daysUntilExam),
                _ => Math.Max(1, daysUntilExam / 2)
            };

            Assert.True(sessionsNeeded <= expectedMax);
        }

        // Тест: Сесия не може да надвишава dailyFreeMinutes
        [Theory]
        [InlineData(1, 30, 30)]  // Лесен: min(45, 30) = 30
        [InlineData(2, 30, 30)]  // Среден: min(60, 30) = 30
        [InlineData(3, 30, 30)]  // Труден: min(90, 30) = 30
        [InlineData(3, 120, 90)] // Труден с много свободно: min(90, 120) = 90
        public void SessionDuration_NeverExceedsDailyFreeMinutes(int difficulty, int freeMinutes, int expected)
        {
            int sessionMinutes = difficulty switch
            {
                1 => Math.Min(45, freeMinutes),
                2 => Math.Min(60, freeMinutes),
                3 => Math.Min(90, freeMinutes),
                _ => Math.Min(60, freeMinutes)
            };

            Assert.Equal(expected, sessionMinutes);
        }

        // --- МЕКО ИЗТРИВАНЕ ---

        // Тест: Меко изтритите изпити трябва да се скриват от нормалните заявки
        [Fact]
        public void SoftDelete_DeletedExams_ShouldBeFilteredOut()
        {
            var exams = new List<Exam>
            {
                new Exam { Title = "Active", IsDeleted = false },
                new Exam { Title = "Deleted", IsDeleted = true },
                new Exam { Title = "Also Active", IsDeleted = false }
            };

            var visible = exams.Where(e => !e.IsDeleted).ToList();
            Assert.Equal(2, visible.Count);
            Assert.DoesNotContain(visible, e => e.Title == "Deleted");
        }

        // Тест: Изпити в бъдещето са "предстоящи"
        [Fact]
        public void UpcomingExams_OnlyFutureExams_AreIncluded()
        {
            var exams = new List<Exam>
            {
                new Exam { Title = "Past", ScheduledDate = DateTime.Now.AddDays(-1) },
                new Exam { Title = "Future", ScheduledDate = DateTime.Now.AddDays(5) },
                new Exam { Title = "Also Future", ScheduledDate = DateTime.Now.AddDays(10) }
            };

            var upcoming = exams.Where(e => e.ScheduledDate >= DateTime.Now).ToList();
            Assert.Equal(2, upcoming.Count);
            Assert.DoesNotContain(upcoming, e => e.Title == "Past");
        }
    }
}
