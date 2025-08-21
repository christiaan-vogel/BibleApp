using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace BibleApp.Pages
{
    public class IndexModel : PageModel
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        [BindProperty(SupportsGet = true)]
        public string? Reference { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Translation { get; set; } = "kjv";

        public string? VerseText { get; set; }
        public string? TranslationName { get; set; }
        public string? TranslationId { get; set; }
        public string? Error { get; set; }

        // Simple dropdown; bible-api.com has limited PD translations.
        public IReadOnlyList<(string id, string label)> Translations { get; } =
            new List<(string, string)>
            {
                ("kjv", "KJV (King James Version)"),
                ("web", "WEB (World English Bible)")
                // Add more if your API key/source supports them & are public domain.
            };

        public async Task OnGetAsync()
        {
            if (string.IsNullOrWhiteSpace(Reference)) return;

            Reference = Reference.Trim();
            Translation = string.IsNullOrWhiteSpace(Translation) ? "kjv" : Translation!.Trim().ToLowerInvariant();

            try
            {
                var url = $"https://bible-api.com/{Uri.EscapeDataString(Reference)}?translation={Uri.EscapeDataString(Translation!)}";
                using var resp = await Http.GetAsync(url);

                if (!resp.IsSuccessStatusCode)
                {
                    Error = $"Bible API returned {(int)resp.StatusCode} ({resp.ReasonPhrase}).";
                    return;
                }

                var data = await resp.Content.ReadFromJsonAsync<BibleApiResponse>();
                if (data is null) { Error = "Could not parse response."; return; }

                Reference = data.reference ?? Reference;
                VerseText = data.text ?? string.Join("", data.verses?.Select(v => v.text) ?? Array.Empty<string>());
                TranslationId = data.translation_id;
                TranslationName = data.translation_name;

                if (string.IsNullOrWhiteSpace(VerseText))
                    Error = "No text found for that reference. Try a different range (e.g., 'John 1:1-5').";
            }
            catch (TaskCanceledException)
            {
                Error = "The request timed out. Please try again.";
            }
            catch (Exception ex)
            {
                Error = $"Unexpected error: {ex.Message}";
            }
        }

        private sealed class BibleApiResponse
        {
            public string? reference { get; set; }
            public string? text { get; set; }
            public string? translation_id { get; set; }
            public string? translation_name { get; set; }
            public Verse[]? verses { get; set; }
        }
        private sealed class Verse { public string? text { get; set; } }
    }
}
