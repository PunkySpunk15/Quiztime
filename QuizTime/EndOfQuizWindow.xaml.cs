using QuizTime.Models;
using System.Windows;

namespace QuizTime
{
    /// <summary>
    /// Interaction logic for EndOfQuizWindow.xaml
    /// </summary>
    public partial class EndOfQuizWindow : Window
    {
        private readonly Quiz _quiz;
        private readonly bool _checkQuiz;
        private readonly bool _isOffline;

        public EndOfQuizWindow(Quiz quiz, bool checkQuiz, bool isOffline)
        {
            InitializeComponent();
            _quiz = quiz;
            _checkQuiz = checkQuiz;
            _isOffline = isOffline;
        }

        public void PlayAgain(object sender, RoutedEventArgs e)
        {
            ActiveQuizWindow tempActive = new(_quiz, _checkQuiz, _isOffline);
            tempActive.Show();

            ActiveQuizOperatorWindow tempOpActive = new(_quiz, _checkQuiz, _isOffline);
            tempOpActive.Show();

            tempOpActive.ActiveWindow = tempActive;

            this.Close();
        }

        public void BackToQuizList(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            this.Close();
        }
    }
}
