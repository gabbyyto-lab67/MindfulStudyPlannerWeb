namespace MindfulStudyPlannerWeb.Models
{
    // Свързваща таблица - ученик към класна стая
    public class ClassroomStudent
    {
        public string StudentId { get; set; }
        public ApplicationUser Student { get; set; }

        public int ClassroomId { get; set; }
        public Classroom Classroom { get; set; }
    }
}
