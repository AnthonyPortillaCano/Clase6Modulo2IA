using Chatbot.Backend.Models;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Chatbot.Backend.Services
{
    public class SearchService
    {
        private readonly OpenAiService _openAiService;
        private readonly CognitiveSearchOptions? _searchOptions;
        private readonly string _localStorePath;
        public SearchService(IOptions<CognitiveSearchOptions> searchOptions, OpenAiService openAiService)
        {
            _openAiService = openAiService;
            _searchOptions = searchOptions.Value;
            _localStorePath = Path.Combine(AppContext.BaseDirectory, "knowledge_vectors.json");
        }
        private static float CasineSimilarity(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return 0f;
            double dot = 0; double na = 0; double nb = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                na += a[i] * a[i];
                nb += b[i] * b[i];
            }
            if (na == 0 || nb == 0) return 0f;
            return (float)(dot / (Math.Sqrt(na) * Math.Sqrt(nb)));
        }

        private async Task PersistLocalAsync(List<SearchIndexEntry> entries)
        {
            var json = JsonSerializer.Serialize(entries);
            await File.WriteAllTextAsync(_localStorePath, json);
        }
        private async Task<List<SearchIndexEntry>> LoadLocalAsync()
        {
            if (!File.Exists(_localStorePath)) return new List<SearchIndexEntry>();
            var json = await File.ReadAllTextAsync(_localStorePath);
            return JsonSerializer.Deserialize<List<SearchIndexEntry>>(json) ?? new List<SearchIndexEntry>();
        }
        public async Task<List<SearchResultItem>> SearchAsync(string query, int topK = 3)
        {
            var local = await LoadLocalAsync();
            if (local.Count == 0) return new List<SearchResultItem>();
            var queryEmbedding = await _openAiService.GetEmbeddingsAsync(query);
            var scored = local.Select(e => new { Entry = e, Score = CasineSimilarity(queryEmbedding, e.Embedding) })
                              .OrderByDescending(x => x.Score)
                              .Take(topK)
                              .Select(x => new SearchResultItem
                              {
                                  Id = x.Entry.Id,
                                  Text = x.Entry.Text,
                                  Source = x.Entry.Source,
                                  Score = x.Score
                              }).ToList();

            return scored;
        }

        public async Task<IngestResult> IngestFolderAsync(string folderPath)
        {
            var mdFiles = Directory.GetFiles(folderPath, "*.md");
            var entries = new List<SearchIndexEntry>();
            foreach (var file in mdFiles)
            {
                var text = await File.ReadAllTextAsync(file);
                var embedding = await _openAiService.GetEmbeddingsAsync(text);
                entries.Add(new SearchIndexEntry
                {
                    Id = Guid.NewGuid().ToString(),
                    Text = text,
                    Embedding = embedding,
                    Source = file
                });
            }
            if (!string.IsNullOrEmpty(_searchOptions?.Endpoint) && !string.IsNullOrEmpty(_searchOptions?.ApiKey) && !string.IsNullOrEmpty(_searchOptions?.IndexName))
            {
                // TODO: push to Azure Cognitive Search index using Azure.Search.Documents SDK
                // For now, also persist a local copy.
            }
            await PersistLocalAsync(entries);
            return new IngestResult { DocumentsIngested = entries.Count };
        }
    }
}
