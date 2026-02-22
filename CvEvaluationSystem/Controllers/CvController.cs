using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using System.Text.Json.Nodes;
using UglyToad.PdfPig;

namespace CvEvaluationSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CvController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly GeminiService _gemini;

        public CvController(AppDbContext context, GeminiService gemini)
        {
            _context = context;
            _gemini = gemini;
        }

        // Endpoint 1: Seed Rules
        [HttpPost("seed-rules")]
        public async Task<IActionResult> SeedRules([FromBody] string pdfContentText)
        {
            var splitSeparators = new[]
            {
        "1. Format and Design",
        "2. Content and Essential Information",
        "3. Writing and Language",
        "4. Skills and Experience",
        "5. Professionalism and Excellence",
        "Evaluation Criteria:",
        "Final Assessment"
    };

            var chunks = pdfContentText.Split(splitSeparators, StringSplitOptions.RemoveEmptyEntries);

            int count = 0;
            foreach (var chunk in chunks)
            {
                if (string.IsNullOrWhiteSpace(chunk) || chunk.Length < 10) continue;

                string ruleContent = $"Rule Part {++count}: {chunk.Trim()}";

                var embedding = await _gemini.GetEmbeddingAsync(ruleContent);

                _context.EvaluationRules.Add(new EvaluationRule
                {
                    RuleContent = ruleContent,
                    Embedding = new Vector(embedding)
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { Message = "Knowledge Base stored successfully", ChunksCount = count });
        }

        // Endpoint 2: CV Evaluate
        [HttpPost("evaluate")]
        public async Task<IActionResult> Evaluate([FromForm] CvUploadDto dto)
        {
            using var ms = new MemoryStream();
            await dto.CvFile.CopyToAsync(ms);
            var fileBytes = ms.ToArray();
            var base64Cv = Convert.ToBase64String(fileBytes);

            string cvText = "";
            using (var pdf = PdfDocument.Open(fileBytes))
            {
                foreach (var page in pdf.GetPages()) cvText += page.Text + " ";
            }

            // Vector Search
            var cvEmbedding = await _gemini.GetEmbeddingAsync(cvText.Substring(0, Math.Min(cvText.Length, 1000)));

            var relevantRules = await _context.EvaluationRules
                .OrderBy(x => x.Embedding.CosineDistance(new Vector(cvEmbedding)))
                .Take(5)
                .Select(x => x.RuleContent)
                .ToListAsync();

            string contextRules = string.Join("\n", relevantRules);

            var aiResponse = await _gemini.EvaluateCvAsync(cvText, contextRules, dto.Country);

            var jsonNode = JsonNode.Parse(aiResponse);

            var submission = new UserSubmission
            {
                Name = dto.Name,
                Age = dto.Age,
                Country = dto.Country,
                CvBase64 = base64Cv, //
                Score = (decimal)jsonNode["score"].AsValue(),
                SuggestedJobs = jsonNode["jobs"].ToString()
            };

            _context.UserSubmissions.Add(submission);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Evaluation Complete",
                Data = submission
            });
        }
    }
}