using System.IO;

namespace QuizTime.Models
{
    public class Question(int id, string text, string image_path, int quiz_id, List<Answer> answers)
    {
        public int question_id { get; set; } = id;
        public string question_text { get; set; } = text;
        public string image_path { get; set; } = image_path;
        public int quiz_id { get; set; } = quiz_id;
        public List<Answer> answers { get; set; } = answers;
    }
}
