using Newtonsoft.Json;
using QuizTime.Models;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace QuizTime
{
    /// <summary>
    /// Interaction logic for ActiveQuizOperatorWindow.xaml
    /// </summary>
    public partial class ActiveQuizOperatorWindow : Window
    {
        //General
        private readonly Api _api = new();
        private readonly bool _isOffline;
        private readonly bool _checkQuiz;
        private bool _isLastQuestion = false;

        //Quiz
        private readonly Quiz _quiz;
        private List<Question> _questions;
        private int _currentQuestionIndex = 0;

        //Timer
        private DispatcherTimer _timer = new();
        private TimeSpan _time = TimeSpan.FromSeconds(31);

        public ActiveQuizWindow ActiveWindow;

        public ActiveQuizOperatorWindow(Quiz quiz, bool checkQuiz, bool isOffline)
        {
            InitializeComponent();
            _quiz = quiz;
            _checkQuiz = checkQuiz;
            _isOffline = isOffline;
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += TimerFunction;

            PreviousButton.IsEnabled = false;
        }

        public async void WindowLoaded(object sender, RoutedEventArgs e)
        {
            _questions = _isOffline 
                ? _quiz.questions  
                : await GetQuestions();
            SetQuestionData();

            if (_checkQuiz)
            {
                HideButtons();
            }
        }

        private void HideButtons()
        {
            RevealAnswerButton.Visibility = Visibility.Hidden;
            RevealAnswerButton.IsEnabled = false;

            Timer.Visibility = Visibility.Hidden;

            PlayTimerButton.Visibility = Visibility.Hidden;
            PlayTimerButton.IsEnabled = false;

            PauseTimerButton.Visibility = Visibility.Hidden;
            PauseTimerButton.IsEnabled = false;

            ResetTimerButton.Visibility = Visibility.Hidden;
            ResetTimerButton.IsEnabled = false;

            ActiveWindow.HideTimer();
        }

        private void SetQuestionData()
        {
            QuestionText.Text = _questions[_currentQuestionIndex].question_text;

            List<TextBlock> answerOptions = GetAnswerOptions();
            for (int i = 0; i < answerOptions.Count; i++)
            {
                answerOptions[i].Text = _questions[_currentQuestionIndex].answers[i].answer_text;
            }

            QuestionIndex.Text = $"{_currentQuestionIndex + 1}/{_questions.Count}";

            if (_checkQuiz && _currentQuestionIndex == 0)
                SetBackgroundOfCorrectAnswer(false);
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
                questions = JsonConvert.DeserializeObject<List<Question>>(json);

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
                    List<Answer> answers = JsonConvert.DeserializeObject<List<Answer>>(json);

                    JsonConvert.SerializeObject(answers);

                    question.answers = answers ?? [];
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

        public void QuitQuiz(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            ActiveWindow.Close();
            this.Close();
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

        public void PlayTimer(object sender, RoutedEventArgs e)
        {
            _timer.Start();

            ActiveWindow.PlayTimer();
        }
        public void PauseTimer(object sender, RoutedEventArgs e)
        {
            _timer.Stop();

            ActiveWindow.PauseTimer();
        }

        public void ResetTimer(object sender, RoutedEventArgs e) => ResetTimer();
        private void ResetTimer()
        {
            _timer.Stop();

            _timer = new() { Interval = TimeSpan.FromSeconds(1) };
            _time = TimeSpan.FromSeconds(30);

            _timer.Tick += TimerFunction;
            Timer.Text = _time.ToString(@"ss");

            ActiveWindow.ResetTimer();
        }

        public void NextQuestion(object sender, RoutedEventArgs e)
        {
            if (_isLastQuestion)
            {
                new EndOfQuizWindow(_quiz, _checkQuiz, _isOffline).Show();
                ActiveWindow.Close();
                this.Close();

                return;
            }

            SetBackgroundOfCorrectAnswer(true);
            _currentQuestionIndex++;
            SetQuestionData();
            ResetTimer();

            if (_checkQuiz)
            {
                SetBackgroundOfCorrectAnswer(false);
            }
            else
            {
                RevealAnswerButton.Visibility = Visibility.Visible;
            }

            _isLastQuestion = _currentQuestionIndex == (_questions.Count - 1);

            ActiveWindow.SetNextQuestion();
            PreviousButton.IsEnabled = !(_currentQuestionIndex == 0);
        }
        public void PreviousQuestion(object sender, RoutedEventArgs e)
        {
            SetBackgroundOfCorrectAnswer(true);
            _currentQuestionIndex--;
            SetQuestionData();
            ResetTimer();

            if (_checkQuiz)
            {
                SetBackgroundOfCorrectAnswer(false);
            }
            else
            {
                RevealAnswerButton.Visibility = Visibility.Visible;
            }

            ActiveWindow.SetPreviousQuestion();
            PreviousButton.IsEnabled = !(_currentQuestionIndex == 0);
            _isLastQuestion = false;
        }
        public void RevealAnswer(object sender, RoutedEventArgs e) => RevealAnswer();
        private void RevealAnswer()
        {
            SetBackgroundOfCorrectAnswer(false);
            RevealAnswerButton.Visibility = Visibility.Hidden;
            ActiveWindow.RevealAnswer();
            ActiveWindow.PauseTimer(); // Pause timer in active window
            _timer.Stop();
        }

        private void SetBackgroundOfCorrectAnswer(bool isAlreadySet)
        {
            Color color = isAlreadySet
                ? Color.FromArgb(0, 0, 0, 0) //Transparent
                : Color.FromArgb(255, 13, 149, 0); //Green

            SolidColorBrush backgroundColor = new(color);

            List<Answer> answers = _questions[_currentQuestionIndex].answers;
            for (int i = 0; i < answers.Count; i++)
            {
                if (!answers[i].is_correct)
                    continue;

                GetAnswerOptions()[i].Background = backgroundColor;
                break;
            }
        }
    }
}
