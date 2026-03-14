namespace MindfulStudyPlannerWeb.Models
{
    // Класна стая - на учителя
    public class Classroom
    {
        public int Id { get; set; }
        public string Name { get; set; }

        // Учител - създател
        public string TeacherId { get; set; }
        public ApplicationUser Teacher { get; set; }

        // Връзката ученик-стая - много-към-много
        public ICollection<ClassroomStudent> ClassroomStudents { get; set; } = new List<ClassroomStudent>();

        // Изпитите в стаята
        public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    }
}
