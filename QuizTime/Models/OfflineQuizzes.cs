using Newtonsoft.Json;
using System.IO;

namespace QuizTime.Models
{
    public class OfflineQuizzes
    {
        private readonly string _filePathOfJson = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "offline_quizzes.json");
        public List<Quiz>? data;

        public OfflineQuizzes()
        {
            StreamReader r = new(_filePathOfJson);
            string json = r.ReadToEnd();

            if (json != null)
            {
                try
                {
                    data = JsonConvert.DeserializeObject<List<Quiz>>(json);
                } catch(JsonSerializationException)
                {
                    data = [];
                }
            }
        }

        public List<Quiz> GetAllQuizzes() => data;

        public void SaveAllQuizzes(List<Quiz> quizList)
        {
            data = quizList;
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);

            try
            {
                File.WriteAllText(_filePathOfJson, json);
            } 
            catch(IOException)
            {
                return;
            }
        }

        public void DeleteQuiz(Quiz quiz)
        {
            foreach(Quiz offlineQuiz in data)
            {
                if (offlineQuiz.quiz_id == quiz.quiz_id)
                {
                    data.Remove(offlineQuiz);

                    break;
                }
            }

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);

            try
            {
                File.WriteAllText(_filePathOfJson, json);
            }
            catch (IOException)
            {
                return;
            }
        }

        public void MakeQuiz(Quiz quiz)
        {
            data.Add(quiz);
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);

            try
            {
                File.WriteAllText(_filePathOfJson, json);
            }
            catch (IOException)
            {
                return;
            }
        }

        public void EditQuiz(Quiz quiz)
        {
            foreach (Quiz offlineQuiz in data)
            {
                if (offlineQuiz.quiz_id == quiz.quiz_id)
                {
                    offlineQuiz.quiz_name = quiz.quiz_name;
                    offlineQuiz.description = quiz.description;
                    offlineQuiz.questions = quiz.questions;

                    break;
                }
            }

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);

            try
            {
                File.WriteAllText(_filePathOfJson, json);
            }
            catch (IOException)
            {
                return;
            }
        }
    }
}
