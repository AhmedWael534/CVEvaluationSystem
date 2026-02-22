using Pgvector;
using System.ComponentModel.DataAnnotations.Schema;

namespace CvEvaluationSystem
{
    public class EvaluationRule
    {
        public int Id { get; set; }
        public string RuleContent { get; set; }

        [Column(TypeName = "vector(768)")]
        public Vector Embedding { get; set; }
    }

    public class UserSubmission
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Age { get; set; }
        public string Country { get; set; }
        public string CvBase64 { get; set; }
        public decimal Score { get; set; }
        public string SuggestedJobs { get; set; }
    }

    public class CvUploadDto
    {
        public string Name { get; set; }
        public int Age { get; set; }
        public string Country { get; set; }
        public IFormFile CvFile { get; set; }
    }
}