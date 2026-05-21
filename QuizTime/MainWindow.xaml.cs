using Newtonsoft.Json;
using QuizTime.Models;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
namespace QuizTime;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private enum Direction
    {
        Previous,
        Next
    }

    private readonly Api api = new();
    private bool _isOffline = false;
    private readonly List<Button> _quizBoxes = [];
    private List<Quiz> _quizList = [];
    private int _currentPageIndex = 0;

    public MainWindow()
    {
        InitializeComponent();
        _quizBoxes = GetAllQuizBoxes();
    }

    private List<Button> GetAllQuizBoxes() {
        List<Button> quizBoxes = [];

        for (int i = 1; i < 7; i++)
        {
            switch (i)
            {
                case 1:
                    quizBoxes.Add(QuizOne);
                    break;
                case 2:
                    quizBoxes.Add(QuizTwo);
                    break;
                case 3:
                    quizBoxes.Add(QuizThree);
                    break;
                case 4:
                    quizBoxes.Add(QuizFour);
                    break;
                case 5:
                    quizBoxes.Add(QuizFive);
                    break;
                case 6:
                    quizBoxes.Add(QuizSix);
                    break;
                default:
                    throw new IndexOutOfRangeException();
                }
        }

        return quizBoxes;
    }

    public async void WindowLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _quizList = await GetQuizzesData();
            SaveAllQuizzes(_quizList);
        } catch (HttpRequestException)
        {
            _isOffline = true;
            _quizList = GetAllQuizzes();
        }

        SetQuizzesByOffset(0);
        SetQuizboxes();

        SetQuizOptionButtons(false);

        if (_isOffline)
        {
            MakeQuizButton.Visibility = Visibility.Hidden;
        }
    }
    private static List<Quiz> GetAllQuizzes()
    {
        OfflineQuizzes offlineQuizzes = new();

        return offlineQuizzes.GetAllQuizzes();
    }

    private async void SaveAllQuizzes(List<Quiz> quizList)
    {
        OfflineQuizzes offlineQuizzes = new();

        foreach(Quiz quiz in quizList) {
            quiz.questions = await GetQuestions(quiz.quiz_id);
        }

        offlineQuizzes.SaveAllQuizzes(quizList);
    }

    private async Task<List<Quiz>> GetQuizzesData()
    {
        HttpClient client = new()
        {
            BaseAddress = new Uri(api.QuizAddress)
        };

        HttpResponseMessage response = await client.GetAsync("get_quiz.php");

        if (response.IsSuccessStatusCode)
        {
            string json = await response.Content.ReadAsStringAsync();
            List<Quiz> convertedJson = JsonConvert.DeserializeObject<List<Quiz>>(json) ?? [];

            JsonConvert.SerializeObject(convertedJson);

            return convertedJson;
        }
        else
        {
            return [];
        }
    }

    private async Task<int> GetQuestionAmountFromId(int quizId)
    {
        HttpClient client = new()
        {
            BaseAddress = new Uri(api.QuestionAddress)
        };

        HttpResponseMessage response = await client.GetAsync($"get_question_amount.php?quiz_id={quizId}");
        if (response.IsSuccessStatusCode)
        {
            string json = await response.Content.ReadAsStringAsync();
            int convertedJson = JsonConvert.DeserializeObject<int>(json);
            JsonConvert.SerializeObject(convertedJson);

            return convertedJson;
        }
        else
        {
            return 0;
        }
    }

    private async Task<List<Question>> GetQuestions(int quizId)
    {
        HttpClient client = new()
        {
            BaseAddress = new Uri(api.QuestionAddress)
        };

        HttpResponseMessage response = await client.GetAsync($"get_questions.php?quiz_id={quizId}");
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
                BaseAddress = new Uri(api.AnswerAddress)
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

    private void SetQuizOptionButtons(bool isVisible)
    {
        List<Button> quizOptionButtons = [
            PlayQuizButton,
            CheckQuizButton,
            EditQuizButton
        ];

        foreach (Button quizOptionButton in quizOptionButtons)
        {
            if (quizOptionButton == EditQuizButton
                && _isOffline)
            {
                quizOptionButton.Visibility = Visibility.Hidden;
                quizOptionButton.IsEnabled = false;
                quizOptionButton.Opacity = 0.5;
            }
            else
            {
                quizOptionButton.Visibility = isVisible ? Visibility.Visible : Visibility.Hidden;
                quizOptionButton.IsEnabled = isVisible;
                quizOptionButton.Opacity = isVisible ? 1 : 0.5;
            }
        }
    }

    public async void QuizBoxClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button quizBox) {
            Quiz? quizInfo = GetQuizByName(quizBox.Content.ToString() ?? "(No name found)");

            if (quizInfo == null)
                return;

            int quizQuestionInfo = _isOffline
                ? quizInfo.questions.Count
                : await GetQuestionAmountFromId(quizInfo.quiz_id);
            QuizName.Text = quizInfo.quiz_name;
            QuizDescription.Text = quizInfo.description;
            QuizQuestionAmount.Text = quizQuestionInfo.ToString();

            SetQuizOptionButtons(true);
        }
    }

    public void PreviousPage(object sender, RoutedEventArgs e) => ShowQuizBoxesBasedOnDirection(Direction.Previous);
    public void NextPage(object sender, RoutedEventArgs e) => ShowQuizBoxesBasedOnDirection(Direction.Next);
    
    private void ShowQuizBoxesBasedOnDirection(Direction direction)
    {
        double lastPage = Math.Floor((double)_quizList.Count / 6);

        switch (direction)
        {
            case Direction.Previous:
                if (_currentPageIndex > 0)
                {
                    _currentPageIndex--;
                }

                break;
            case Direction.Next:
                if (_currentPageIndex < lastPage) 
                {
                    _currentPageIndex++;
                }

                break;
        }

        int offset = _currentPageIndex * 6;
        SetQuizzesByOffset(offset);
    }

    private void SetQuizzesByOffset(int offset)
    {
        int quizBoxIndex = 0;
        for (int i = offset; i < offset + 6; i++)
        {
            _quizBoxes[quizBoxIndex].Content = i > _quizList.Count - 1 
                ? "No quiz was found"
                : _quizList[i].quiz_name;

            _quizBoxes[quizBoxIndex].Visibility = Equals("No quiz was found", _quizBoxes[quizBoxIndex].Content)
                ? Visibility.Hidden
                : Visibility.Visible;

            quizBoxIndex++;
        }

        ShowOrHidePagination(offset);
    }

    private void SetQuizboxes()
    {
        for (int i = 0; i < _quizBoxes.Count; i++)
        {
            if (Equals("No quiz was found", _quizBoxes[i].Content))
            {
                _quizBoxes[i].Visibility = Visibility.Hidden;

                if (_quizList.Count <= 6)
                {
                    CurrentPage.Visibility = Visibility.Hidden;
                    NextButton.Visibility = Visibility.Hidden;
                    PreviousButton.Visibility = Visibility.Hidden;
                }
            }
        }
    }

    private void ShowOrHidePagination(int offset)
    {
        double cur = Math.Floor((double)offset / 6);
        double lastPage = Math.Floor((double)_quizList.Count / 6);

        PreviousButton.Visibility = cur == 0
            ? Visibility.Hidden
            : Visibility.Visible;

        NextButton.Visibility = cur == lastPage
            ? Visibility.Hidden 
            : Visibility.Visible;
    }

    public void PlayQuiz(object sender, RoutedEventArgs e) => OpenQuiz(false);
    public void CheckQuiz(object sender, RoutedEventArgs e) => OpenQuiz(true);

    private void OpenQuiz(bool checkQuiz)
    {
        if (checkQuiz ? !CheckQuizButton.IsEnabled : !PlayQuizButton.IsEnabled)
            return;

        Quiz? quiz = GetQuizByName(QuizName.Text);
        if (quiz == null)
            return;

        ActiveQuizWindow tempActive = new(quiz, checkQuiz, _isOffline);
        tempActive.Show();
        
        ActiveQuizOperatorWindow tempOpActive =  new(quiz, checkQuiz, _isOffline);
        tempOpActive.Show();  
        
        tempOpActive.ActiveWindow = tempActive;

        this.Close();
    }

    public void EditQuiz(object sender, RoutedEventArgs e)
    {
        Quiz quiz = GetQuizByName(QuizName.Text);
        new EditQuizWindow(quiz).Show();
        this.Close();
    }

    public void MakeQuiz(object sender, RoutedEventArgs e)
    { 
        new MakeQuizWindow().Show();
        this.Close();
    }

    private Quiz? GetQuizByName(string name) => _quizList.Find(q => Equals(q.quiz_name, name));
}