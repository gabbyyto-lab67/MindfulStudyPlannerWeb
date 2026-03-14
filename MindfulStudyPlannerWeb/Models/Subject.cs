using System.Collections.Generic;

namespace MindfulStudyPlannerWeb.Models
{
    // Предмет на ученика
    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; }

        // 1=Лесен, 2=Среден, 3=Труден - използва се от алгоритъма за генериране
        public int DifficultyLevel { get; set; }

        // Кой ученик притежава предмета
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public ICollection<Exam> Exams { get; set; } = new List<Exam>();
        public ICollection<StudySession> StudySessions { get; set; } = new List<StudySession>();
    }
}
