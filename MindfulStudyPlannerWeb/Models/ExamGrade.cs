namespace MindfulStudyPlannerWeb.Models
{
    // Оценка за конкретен ученик на конкретен изпит
    public class ExamGrade
    {
        public int Id { get; set; }

        // изпитът
        public int ExamId { get; set; }
        public Exam Exam { get; set; }

        // ученикът му
        public string StudentId { get; set; }
        public ApplicationUser Student { get; set; }

        // Оценката - 2 до 6
        public int Grade { get; set; }
    }
}
