namespace QuizTime.Models
{
    public class Api
    {
        private readonly string _baseAddress = "http://quiztime/";
        public string QuizAddress;
        public string QuestionAddress;
        public string AnswerAddress;

        public Api() {
            QuizAddress = $"{_baseAddress}/quiz/";
            QuestionAddress = $"{_baseAddress}/question/";
            AnswerAddress = $"{_baseAddress}/answer/";
        }
    }
}