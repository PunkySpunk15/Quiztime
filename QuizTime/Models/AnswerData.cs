namespace QuizTime.Models
{
    public class AnswerData(string text, bool is_correct)
    {
        public string answer_text { get; set; } = text;
        public bool is_correct { get; set; } = is_correct;
    }
}
