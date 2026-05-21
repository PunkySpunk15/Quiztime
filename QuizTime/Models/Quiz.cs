using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace QuizTime.Models
{
    public class Quiz
    {
        public int quiz_id { get; set; }
        public string quiz_name { get; set; }
        public string description { get; set; }
        public List<Question> questions { get; set; }
    }
}
