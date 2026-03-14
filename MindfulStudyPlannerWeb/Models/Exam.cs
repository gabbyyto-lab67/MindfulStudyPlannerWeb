namespace MindfulStudyPlannerWeb.Models
{
    // Изпит - може да е на ученик (с предмет) или на учител (без предмет)
    public class Exam
    {
        public int Id { get; set; }
        public string Title { get; set; }

        // Оригиналната дата - заключена, не може да се мести по-рано
        public DateTime OriginalDate { get; set; }

        // Планираната дата - може да се забави
        public DateTime ScheduledDate { get; set; }

        // Nullable защото учителите нямат предмет при създаване
        public int? SubjectId { get; set; }
        public Subject? Subject { get; set; }

        // Незадължително - не всеки изпит е в стая
        public int? ClassroomId { get; set; }
        public Classroom? Classroom { get; set; }

        // Меко изтриване - записът остава в базата, само се маркира
        public bool IsDeleted { get; set; } = false;

        // Оценка - може да се добавя само след като изпитът е минал
        public decimal? Grade { get; set; }
    }
}
