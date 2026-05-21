namespace QuizTime.Models
{
    public class Answer(int id, string text, bool is_correct, int question_id)
    {
        public int answer_id { get; set; } = id;
        public string answer_text { get; set; } = text;
        public bool is_correct { get; set; } = is_correct;
        public int question_id { get; } = question_id;
    }
}
