namespace QuizTime.Models
{
    public class QuizData(string name, string description, List<QuestionData> questions)
    {
        public string quiz_name { get; set; } = name;
        public string description { get; set; } = description;
        public List<QuestionData> questions { get; set; } = questions;
    }
}
