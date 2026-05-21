using Newtonsoft.Json;
using QuizTime.Models;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace QuizTime
{
    /// <summary>
    /// Interaction logic for ActiveQuizWindow.xaml
    /// </summary>
    public partial class ActiveQuizWindow : Window
    {
        //General
        private readonly Api _api = new();
        private readonly bool _isOffline;
        private readonly bool _checkQuiz;

        //Quiz
        private readonly Quiz _quiz;
        private List<Question> _questions;
        private int _currentQuestionIndex = 0;

        //Timer
        private DispatcherTimer _timer = new();
        private TimeSpan _time = TimeSpan.FromSeconds(31);

        public ActiveQuizWindow(Quiz quiz, bool checkQuiz, bool isOffline)
        {
            InitializeComponent();
            _quiz = quiz;
            _checkQuiz = checkQuiz;
            _isOffline = isOffline;
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += TimerFunction;
        }

        public async void WindowLoaded(object sender, RoutedEventArgs e)
        {
            _questions = _isOffline 
                ? _quiz.questions  
                : await GetQuestions();
            SetQuestionData();
        }

        private async Task<List<Question>> GetQuestions()
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(_api.QuestionAddress)
            };

            HttpResponseMessage response = await client.GetAsync($"get_questions.php?quiz_id={_quiz.quiz_id}");
            List<Question> questions;
            if (response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync();
                questions = JsonConvert.DeserializeObject<List<Question>>(json) ?? [];

                JsonConvert.SerializeObject(questions);
            }
            else
            {
                questions = [];
            }

            foreach (Question question in questions)
            {
                HttpClient answerClient = new()
                {
                    BaseAddress = new Uri(_api.AnswerAddress)
                };

                response = await answerClient.GetAsync($"get_answers.php?question_id={question.question_id}");

                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    List<Answer> answers = JsonConvert.DeserializeObject<List<Answer>>(json) ?? [];

                    JsonConvert.SerializeObject(answers);

                    question.answers = answers;
                }
                else
                {
                    question.answers = [];
                }
            }

            return questions;
        }

        private List<TextBlock> GetAnswerOptions()
        {
            List<TextBlock> answerOptions = [];

            for (int i = 0; i < 4; i++)
            {
                switch (i)
                {
                    case 0:
                        answerOptions.Add(AnswerOne);
                        break;
                    case 1:
                        answerOptions.Add(AnswerTwo);
                        break;
                    case 2:
                        answerOptions.Add(AnswerThree);
                        break;
                    case 3:
                        answerOptions.Add(AnswerFour);
                        break;
                }
            }

            return answerOptions;
        }
        private List<Button> GetAnswerOptionButtons()
        {
            List<Button> answerOptions = [];

            for (int i = 0; i < 4; i++)
            {
                switch (i)
                {
                    case 0:
                        answerOptions.Add(AnswerOneBtn);
                        break;
                    case 1:
                        answerOptions.Add(AnswerTwoBtn);
                        break;
                    case 2:
                        answerOptions.Add(AnswerThreeBtn);
                        break;
                    case 3:
                        answerOptions.Add(AnswerFourBtn);
                        break;
                }
            }

            return answerOptions;
        }

        private void SetQuestionImage(string imagePath)
        {
            BitmapImage imageSource = new();

            imageSource.BeginInit();
            imageSource.UriSource = new(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"QuizImages/{imagePath}"));
            imageSource.EndInit();

            QuestionImage.Source = imageSource;
        }

        public void SetNextQuestion()
        {
            SetBackgroundOfCorrectAnswer(true);
            _currentQuestionIndex++;
            SetQuestionData();
            
            if (_checkQuiz)
            {
                SetBackgroundOfCorrectAnswer(false);
            }
        }

        public void SetPreviousQuestion()
        {
            SetBackgroundOfCorrectAnswer(true);
            _currentQuestionIndex--;
            SetQuestionData();

            if (_checkQuiz)
            {
                SetBackgroundOfCorrectAnswer(false);
            }
        }

        public void RevealAnswer() => SetBackgroundOfCorrectAnswer(false);

        private void SetBackgroundOfCorrectAnswer(bool isAlreadySet)
        {
            Color lightColor = isAlreadySet
                ? Color.FromArgb(255, 86, 86, 86) //Default black
                : Color.FromArgb(255, 167, 255, 146); //Green

            Color color = isAlreadySet 
                ? Color.FromArgb(255, 48, 48, 48)
                : Color.FromArgb(255, 31, 218, 47);

            Color darkColor = isAlreadySet
                ? Color.FromArgb(255, 35, 35, 35)
                : Color.FromArgb(255, 41, 209, 32);

            Color darkerColor = isAlreadySet 
                ? Color.FromArgb(255, 29, 29, 29) 
                : Color.FromArgb(255, 32, 167, 18);

            Color darkestColor = isAlreadySet 
                ? Color.FromArgb(255, 0, 0, 0) 
                : Color.FromArgb(255, 6, 38, 16);

            SolidColorBrush stroke = new
            (
                isAlreadySet
                ? Color.FromArgb(255, 45, 210, 255) //Default blue
                : color //Green
            );

            LinearGradientBrush background = new()
            {
                StartPoint = new(0.5, 0),
                EndPoint = new(0.5, 1),
                GradientStops =
                {
                    new(lightColor, 0),
                    new(color, 0.191),
                    new(darkColor, 0.371),
                    new(darkerColor, 0.565),
                    new(darkestColor, 0.934)
                }
            };

            List<Answer> answers = _questions[_currentQuestionIndex].answers;
            for (int i = 0; i < answers.Count; i++)
            {
                if (!answers[i].is_correct)
                    continue;

                GetAnswerOptionButtons()[i].BorderBrush = stroke;
                GetAnswerOptionButtons()[i].Background = background;
                break;
            }
        }

        private void SetQuestionData()
        {
            QuestionText.Text = _questions[_currentQuestionIndex].question_text;

            if (!Equals(string.Empty, _questions[_currentQuestionIndex].image_path))
            {
                SetQuestionImage(_questions[_currentQuestionIndex].image_path);
            }

            List<TextBlock> answerOptions = GetAnswerOptions();
            for (int i = 0; i < answerOptions.Count; i++)
            {
                answerOptions[i].Text = _questions[_currentQuestionIndex].answers[i].answer_text;
            }

            if (_checkQuiz && _currentQuestionIndex == 0)
                SetBackgroundOfCorrectAnswer(false);
        }
        private void TimerFunction(object sender, EventArgs e)
        {
            if (_time == TimeSpan.Zero)
            {
                _timer.Stop();
                RevealAnswer();
            }
            else
            {
                _time = _time.Add(TimeSpan.FromSeconds(-1));
                Timer.Text = _time.ToString(@"ss");
            }
        }
        public void PlayTimer() => _timer.Start();
        public void PauseTimer() => _timer.Stop();
        public void ResetTimer()
        {
            _timer.Stop();

            _timer = new() { Interval = TimeSpan.FromSeconds(1) };
            _time = TimeSpan.FromSeconds(30);

            _timer.Tick += TimerFunction;
            Timer.Text = _time.ToString(@"ss");
        }
        public void HideTimer() => Timer.Visibility = Visibility.Hidden;
    }
}