using Microsoft.Win32;
using Newtonsoft.Json;
using QuizTime.Models;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
namespace QuizTime
{
    /// <summary>
    /// Interaction logic for MakeQuizWindow.xaml
    /// </summary>
    public partial class MakeQuizWindow : Window
    {
        private readonly Api api = new();
        private readonly ObservableCollection<QuestionData> _questions = [];
        private QuestionData? _questionToEdit = null;
        private string _questionImagePath = string.Empty;
        private RadioButton? _selectedCorrectOption = null;
        private readonly OpenFileDialog _fileDialog = new()
        {
            DefaultExt = ".png",
            Filter = "JPEG Files (*.jpeg)|*.jpeg|PNG Files (*.png)|*.png|JPG Files (*.jpg)|*.jpg",
            CheckFileExists = true,
            CheckPathExists = true
        };

        public MakeQuizWindow()
        {
            InitializeComponent();
        }

        public void GoToPreviousWindow(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            this.Close();
        }

        public void AddImage(object sender, RoutedEventArgs e)
        {
            if (_questionImagePath != string.Empty)
            {
                ReplaceImage();

                return;
            }

            if (_fileDialog.ShowDialog() is false)
                return;

            ImageResponse checkImage = CheckImage(new FileInfo(_fileDialog.FileName));
            if (!checkImage.Success)
            {
                MessageBox.Show(checkImage.Message);

                return;
            }

            DirectoryInfo dir = new(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuizImages"));
            string newPath = Path.Combine(dir.FullName, _fileDialog.SafeFileName);

            if (File.Exists(newPath)) { 

            } else { 
                File.Copy(_fileDialog.FileName, newPath);
            }

            _questionImagePath = _fileDialog.SafeFileName;
            DeleteImageButton.Visibility = Visibility.Visible;
            ImagePathText.Text += _questionImagePath;
        }

        private void ReplaceImage()
        {
            if (_questionImagePath == string.Empty)
                return;

            if (_fileDialog.ShowDialog() is false)
                return;

            ImageResponse checkImage = CheckImage(new FileInfo(_fileDialog.FileName));
            if (!checkImage.Success)
            {
                MessageBox.Show(checkImage.Message);

                return;
            }

            //Delete old image
            string oldImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuizImages", _questionImagePath);
            File.Delete(oldImagePath);

            //Copy new image into folder
            string newImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuizImages", _fileDialog.SafeFileName);

            try
            {
                File.Copy(_fileDialog.FileName, newImagePath);
            }
            catch (IOException exception)
            {
                MessageBox.Show(exception.Message);

                return;
            }

            _questionImagePath = _fileDialog.SafeFileName;
            ImagePathText.Text = $"Image: {_questionImagePath}";
        }

        public void DeleteImage(object sender, RoutedEventArgs e)
        {
            if (_questionImagePath == string.Empty)
                return;

            string oldImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuizImages", _questionImagePath);
            File.Delete(oldImagePath);

            ResetImageElements();
        }
        
        private void ResetImageElements()
        {
            ImagePathText.Text = "Image: ";
            _questionImagePath = string.Empty;
            DeleteImageButton.Visibility = Visibility.Hidden;
        }

        private static ImageResponse CheckImage(FileInfo file)
        {
            //40mb file size limit
            if (file.Length > (40 * 1024 * 1024))
                return new(false, "File size is too large, your max size is 40mb.");

            Regex regex = new("^[A-Za-z_\\-0-9 .]+$", RegexOptions.IgnoreCase);
            if (!regex.IsMatch(file.Name))
                return new(false, "File name is not compatible, please only use whitespace, -, _, letters and numbers to name your image.");

            //Check the file type
            return file.Extension switch
            {
                ".jpg" => new(true, $"File type {file.Extension} is correct type."),
                ".jpeg" => new(true, $"File type {file.Extension} is correct type."),
                ".png" => new(true, $"File type {file.Extension} is correct type."),
                _ => new(false, $"File type {file.Extension} is incorrect type. Types allowed are: .jpg, .jpeg and .png.")
            };
        }

        public void AddQuestion(object sender, EventArgs e)
        {
            if (Equals(string.Empty, questionText.Text)) {
                MessageBox.Show("Please fill in the question.");
            
                return;
            }
            
            if (Equals(string.Empty, AnswerOptionOne.Text)
                || Equals(string.Empty, AnswerOptionTwo.Text)
                || Equals(string.Empty, AnswerOptionThree.Text)
                || Equals(string.Empty, AnswerOptionFour.Text))
            {
                MessageBox.Show("Questions need 4 answer options, please fill every answer.");

                return;
            }

            if (_selectedCorrectOption == null)
            {
                MessageBox.Show("There has to be 1 correct answer, please select one of them to be correct by clicking on the radio button next to the answer option.");

                return;
            }

            if (Equals("Edit question", AddQuestionButton.Content))
            {
                SaveNewDataQuestion();

                return;
            }

            List<AnswerData> answers = GetAnswerOptions();
            QuestionData question = new(questionText.Text, _questionImagePath, answers);

            _questions.Add(question);
            QuestionsDataGrid.ItemsSource = _questions;

            ResetImageElements();
            ResetQuestionInputFields();
        }

        public void DeleteQuestion(object sender, RoutedEventArgs e)
        {
            Button deleteButton = (Button) sender;
            QuestionData questionData = deleteButton.DataContext as QuestionData;
            _questions.Remove(questionData);
        }

        public void EditQuestion(object sender, RoutedEventArgs e)
        {
            Button editButton = (Button) sender;
            if (editButton.DataContext is not QuestionData questionData)
                return;

            questionText.Text = questionData.question_text;
            AnswerOptionOne.Text = questionData.answers[0].answer_text;
            AnswerOptionTwo.Text = questionData.answers[1].answer_text;
            AnswerOptionThree.Text = questionData.answers[2].answer_text;
            AnswerOptionFour.Text = questionData.answers[3].answer_text;

            CorrectOptionOne.IsChecked = questionData.answers[0].is_correct;
            CorrectOptionTwo.IsChecked = questionData.answers[1].is_correct;
            CorrectOptionThree.IsChecked = questionData.answers[2].is_correct;
            CorrectOptionFour.IsChecked = questionData.answers[3].is_correct;

            AddQuestionButton.Content = "Edit question";

            if (!Equals(string.Empty, questionData.image_path))
            {
                DeleteImageButton.Visibility = Visibility.Visible;
            }

            ImagePathText.Text += questionData.image_path;

            _questionImagePath = questionData.image_path;
            _questionToEdit = questionData;
        }

        private void SaveNewDataQuestion()
        {
            _questionToEdit.answers = GetAnswerOptions();
            _questionToEdit.question_text = questionText.Text;
            _questionToEdit.image_path = _questionImagePath;

            _questionToEdit = null;
            ResetQuestionInputFields();
            ResetImageElements();
            AddQuestionButton.Content = "Add question";

            //Update datagrid
            QuestionsDataGrid.ItemsSource = null;
            QuestionsDataGrid.ItemsSource = _questions;
        }

        public void SelectCorrectOption(object sender, RoutedEventArgs e)
        {
            if (_selectedCorrectOption != null)
            {
                _selectedCorrectOption.IsChecked = false;
            }

            if (sender is RadioButton selectedCorrectOption)
            {
                _selectedCorrectOption = selectedCorrectOption;
            }
        }

        private void ResetQuestionInputFields()
        {
            questionText.Text = string.Empty;
            AnswerOptionOne.Text = string.Empty;
            AnswerOptionTwo.Text = string.Empty;
            AnswerOptionThree.Text = string.Empty;
            AnswerOptionFour.Text = string.Empty;

            if (_selectedCorrectOption != null)
            {
                _selectedCorrectOption.IsChecked = false;
                _selectedCorrectOption = null;
            }
        }

        private List<AnswerData> GetAnswerOptions()
        {
            List<AnswerData> answerOptions = [];

            for(int i = 1; i < 5; i++)
            {
                switch (i)
                {
                    case 1:
                        answerOptions.Add(new(AnswerOptionOne.Text, CorrectOptionOne.IsChecked ?? false));
                        break;
                    case 2:
                        answerOptions.Add(new(AnswerOptionTwo.Text, CorrectOptionTwo.IsChecked ?? false));
                        break;
                    case 3:
                        answerOptions.Add(new(AnswerOptionThree.Text, CorrectOptionThree.IsChecked ?? false));
                        break;
                    case 4:
                        answerOptions.Add(new(AnswerOptionFour.Text, CorrectOptionFour.IsChecked ?? false));
                        break;
                }
            }

            return answerOptions;
        }

        public async void SaveQuiz(object sender, RoutedEventArgs e)
        {
            if (_questions.Count <= 0)
            {
                MessageBox.Show("Quiz must contain atleast 1 question.");

                return;
            }

            if (Equals(string.Empty, quizName.Text))
            {
                MessageBox.Show("Quiz must have a name.");

                return;
            }

            if (Equals(string.Empty, quizDescription.Text))
            {
                MessageBox.Show("Quiz must have a description.");

                return;
            }

            bool success = await MakeQuiz();

            if (success)
            {
                new MainWindow().Show();
                this.Close();
            } else
            {
                MessageBox.Show("Something went wrong with saving your quiz.");
            }
        }

        private async Task<bool> MakeQuiz()
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(api.QuizAddress)
            };

            string jsonQuizData = JsonConvert.SerializeObject(new QuizData(quizName.Text, quizDescription.Text, [.. _questions]));
            HttpContent newQuizData = new StringContent(jsonQuizData, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await client.PostAsync("make_quiz.php", newQuizData);
            await response.Content.ReadAsStringAsync();

            return response.IsSuccessStatusCode;
        }
    }
}