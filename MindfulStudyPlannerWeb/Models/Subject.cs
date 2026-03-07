using System.Collections.Generic;
namespace MindfulStudyPlannerWeb.Models
{
    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; }           
        public int DifficultyLevel { get; set; }

        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public ICollection<Exam> Exams { get; set; } = new List<Exam>();
        public ICollection<StudySession> StudySessions { get; set; } = new List<StudySession>();
    }
}
