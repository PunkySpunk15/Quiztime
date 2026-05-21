using System.IO;

namespace QuizTime.Models
{
    public class QuestionData(string text, string image_path, List<AnswerData> answers)
    {
        public string question_text { get; set; } = text;
        public string image_path { get; set; } = image_path;
        public List<AnswerData> answers { get; set; } = answers;
    }
}
