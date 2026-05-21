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
    /// Interaction logic for EditQuizWindow.xaml
    /// </summary>
    public partial class EditQuizWindow : Window
    {
        private readonly Quiz _quiz;
        private readonly Api api = new();
        private ObservableCollection<Question> _questions = [];
        private Question? _questionToEdit = null;
        private string _questionImagePath = string.Empty;
        private RadioButton? _selectedCorrectOption = null;
        private readonly OpenFileDialog _fileDialog = new()
        {
            DefaultExt = ".png",
            Filter = "JPEG Files (*.jpeg)|*.jpeg|PNG Files (*.png)|*.png|JPG Files (*.jpg)|*.jpg",
            CheckFileExists = true,
            CheckPathExists = true
        };

        public EditQuizWindow(Quiz quiz)
        {
            _quiz = quiz;
            InitializeComponent();
        }

        public async void WindowLoaded(object sender, RoutedEventArgs e)
        {
            quizName.Text = _quiz.quiz_name;
            quizDescription.Text = _quiz.description;
            _questions = await GetQuestions();
            _quiz.questions = [.. _questions];

            QuestionsDataGrid.ItemsSource = _questions;
        }

        private async Task<ObservableCollection<Question>> GetQuestions()
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(api.QuestionAddress)
            };

            HttpResponseMessage response = await client.GetAsync($"get_questions.php?quiz_id={_quiz.quiz_id}");
            ObservableCollection<Question> questions;
            if (response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync();
                questions = JsonConvert.DeserializeObject<ObservableCollection<Question>>(json);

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

        public void GoToPreviousWindow(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            this.Close();
        }

        public async void DeleteQuiz(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to delete this quiz?",
                    "Delete quiz",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) == MessageBoxResult.No)
                return;

            bool success = await DeleteQuiz();

            if (success)
            {
                OfflineQuizzes offlineQuizzes = new();
                offlineQuizzes.DeleteQuiz(_quiz);

                new MainWindow().Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Something went wrong with deleting your quiz.");
            }
        }
        private async Task<bool> DeleteQuiz()
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(api.QuizAddress)
            };

            //Delete images of questions
            foreach(Question question in _quiz.questions)
            {
                if (Equals(string.Empty, question.image_path))
                    continue;

                string image = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuizImages", question.image_path);
                File.Delete(image);
            }

            string jsonQuizData = JsonConvert.SerializeObject(_quiz.quiz_id);
            HttpContent quizData = new StringContent(jsonQuizData, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await client.PostAsync("delete_quiz.php", quizData);
            await response.Content.ReadAsStringAsync();

            return response.IsSuccessStatusCode;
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

            if (File.Exists(newPath))
            {
                //No need to reupload the same image.
                MessageBox.Show("An image with the same name exists, if that is not right please rename your image and try uploading it again.");
                _questionImagePath = _fileDialog.SafeFileName;
                DeleteImageButton.Visibility = Visibility.Visible;
                ImagePathText.Text += _questionImagePath;

                return;
            }

            try
            {
                File.Copy(_fileDialog.FileName, newPath);
            }
            catch (IOException exception)
            {
                MessageBox.Show(exception.Message);

                return;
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
        public async void AddQuestion(object sender, EventArgs e)
        {
            if (Equals(string.Empty, questionText.Text))
            {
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
                bool editSuccess = await SaveNewDataQuestion();

                if (!editSuccess)
                    MessageBox.Show("Something went wrong with editing your question.");

                return;
            }

            QuestionData question = new(questionText.Text, _questionImagePath, GetAnswerOptions());

            bool success = await AddQuestion(question);
            if (!success)
            {
                MessageBox.Show("Something went wrong with adding your question.");
            }

            ResetQuestionsData();
            ResetImageElements();
            ResetQuestionInputFields();
        }

        private async Task<bool> AddQuestion(QuestionData question)
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(api.QuestionAddress)
            };

            string jsonQuestionData = JsonConvert.SerializeObject(question);
            HttpContent questionData = new StringContent(jsonQuestionData, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await client.PostAsync($"make_question.php?quiz_id={_quiz.quiz_id}", questionData);
            await response.Content.ReadAsStringAsync();

            return response.IsSuccessStatusCode;
        }

        public async void DeleteQuestion(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to delete this question?",
                    "Delete question",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) == MessageBoxResult.No)
                return;

            Button deleteButton = (Button)sender;
            Question question = deleteButton.DataContext as Question;

            bool success = await DeleteQuestion(question);

            if (!success)
            {
                MessageBox.Show("Something went wrong with deleting your question.");
            }

            ResetQuestionsData();
        }

        private async Task<bool> DeleteQuestion(Question question)
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(api.QuestionAddress)
            };

            if (!Equals(string.Empty, question.image_path))
            {
                File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "QuizImages", question.image_path));
            }

            string jsonQuestion = JsonConvert.SerializeObject(question.question_id);
            HttpContent questionContent = new StringContent(jsonQuestion, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await client.PostAsync("delete_question.php", questionContent);
            await response.Content.ReadAsStringAsync();

            return response.IsSuccessStatusCode;
        }

        public void EditQuestion(object sender, RoutedEventArgs e)
        {
            Button editButton = (Button)sender;
            if (editButton.DataContext is not Question question) return;

            questionText.Text = question.question_text;
            AnswerOptionOne.Text = question.answers[0].answer_text;
            AnswerOptionTwo.Text = question.answers[1].answer_text;
            AnswerOptionThree.Text = question.answers[2].answer_text;
            AnswerOptionFour.Text = question.answers[3].answer_text;

            CorrectOptionOne.IsChecked = question.answers[0].is_correct;
            CorrectOptionTwo.IsChecked = question.answers[1].is_correct;
            CorrectOptionThree.IsChecked = question.answers[2].is_correct;
            CorrectOptionFour.IsChecked = question.answers[3].is_correct;

            if (!Equals(string.Empty, question.image_path))
            {
                DeleteImageButton.Visibility = Visibility.Visible;
            }

            ImagePathText.Text += question.image_path;
            _questionImagePath = question.image_path;
            AddQuestionButton.Content = "Edit question";
            _questionToEdit = question;
        }

        private async Task<bool> SaveNewDataQuestion()
        {
            HttpClient client = new() {
                BaseAddress = new Uri(api.QuestionAddress)
            };

            _questionToEdit.question_text = questionText.Text;
            _questionToEdit.image_path = _questionImagePath;
            List<AnswerData> newAnswers = GetAnswerOptions();
            for (int i = 0; i < _questionToEdit.answers.Count; i++)
            {
                _questionToEdit.answers[i].answer_text = newAnswers[i].answer_text;
                _questionToEdit.answers[i].is_correct = newAnswers[i].is_correct;
            }

            string jsonQuizData = JsonConvert.SerializeObject(_questionToEdit);
            HttpContent newQuestionData = new StringContent(jsonQuizData, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await client.PostAsync($"edit_question.php", newQuestionData);
            await response.Content.ReadAsStringAsync();

            _questionToEdit = null;
            AddQuestionButton.Content = "Add question";
            ResetQuestionsData();
            ResetImageElements();

            return response.IsSuccessStatusCode;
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
        private async void ResetQuestionsData()
        {
            QuestionsDataGrid.ItemsSource = null;
            _questions = await GetQuestions();
            _quiz.questions = [.. _questions];
            ResetQuestionInputFields();

            QuestionsDataGrid.ItemsSource = _questions;
        }
        private List<AnswerData> GetAnswerOptions()
        {
            List<AnswerData> answerOptions = [];

            for (int i = 1; i < 5; i++)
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

            bool success = await EditQuiz();

            if (success)
            {
                OfflineQuizzes offlineQuizzes = new();
                offlineQuizzes.EditQuiz(_quiz);

                new MainWindow().Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Something went wrong with saving your quiz.");
            }
        }
        private async Task<bool> EditQuiz()
        {
            HttpClient client = new()
            {
                BaseAddress = new Uri(api.QuizAddress)
            };

            _quiz.quiz_name = quizName.Text;
            _quiz.description = quizDescription.Text;
            string jsonQuizData = JsonConvert.SerializeObject(_quiz);
            HttpContent newQuizData = new StringContent(jsonQuizData, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await client.PostAsync("edit_quiz.php", newQuizData);
            await response.Content.ReadAsStringAsync();

            return response.IsSuccessStatusCode;
        }
    }
}
