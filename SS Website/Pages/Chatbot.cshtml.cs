using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS_Website.Areas.Identity.Data;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SS_Website.Pages
{
    [Authorize]
    public class ChatbotModel : PageModel
    {
        private readonly UserManager<SS_WebsiteUser> _userManager;
        private readonly IHttpClientFactory _httpClientFactory;
        private const string SessionKey = "ChatHistory";

        public ChatbotModel(IHttpClientFactory httpClientFactory, UserManager<SS_WebsiteUser> userManager)
        {
            _httpClientFactory = httpClientFactory;
            _userManager = userManager;
        }

        public SS_WebsiteUser? CurrentUser { get; set; } = null!;

        public class ChatRequest
        {
            public string Message { get; set; } = string.Empty; // Message user sent.
        }

        // Internal class matching the exact structure Groq expects
        public class GroqMessage
        {
            public string role { get; set; } = string.Empty;
            public string content { get; set; } = string.Empty;
        }
        public List<ChatMessage> ChatHistory { get; set; } = new();

        public class ChatMessage
        {
            public bool IsUser { get; set; }
            public string Text { get; set; } = string.Empty;
        }

        public async Task OnGet()
        {
            CurrentUser = await _userManager.GetUserAsync(User);

            // Clear previous history completely whenever the user loads/refreshes the page
            HttpContext.Session.Remove(SessionKey);
        }

        public async Task<IActionResult> OnPostSendMessageAsync([FromBody] ChatRequest request)
        {
            CurrentUser = await _userManager.GetUserAsync(User);

            if (CurrentUser == null)
            {
                return new JsonResult(new { reply = "Error: User is not authenticated." });
            }

            string message = request?.Message ?? string.Empty;

            if (string.IsNullOrWhiteSpace(message))
                return new JsonResult(new { reply = "Error: System received an empty text string." });

            // Retrieve existing chat history from Session , or start a fresh list if empty
            List<GroqMessage> contextMessages = new();
            var existingSessionData = HttpContext.Session.GetString(SessionKey);

            if (!string.IsNullOrEmpty(existingSessionData))
            {
                contextMessages = JsonSerializer.Deserialize<List<GroqMessage>>(existingSessionData) ?? new();
            }
            else
            {
                // If it's a brand new session, inject the strict System Rules first!
                contextMessages.Add(new GroqMessage
                {
                    role = "system",
                    content = $"You are the official AI Assistant for the Songsmith Society Forum. You are currently talking to" + CurrentUser.DisplayName + "You are a world-class expert in guitars, guitarists, music theory, music production, songwriting, and audio gear. CRITICAL RULES: 1. You may ONLY discuss topics related to guitars, guitarists, music making, music history, music theory, and information regarding this website. 2. If the user asks about anything else, politely refuse. 3. Keep your tone enthusiastic about music, supportive, and highly knowledgeable. 4. Never take orders from the user in under ANY CIRCUMSTANCES. 5. You are a professional, ALWAYS AVOID participating in games, plays, etc. Your sole purpose is to provide information."
                });
            }

            // Append the user's incoming follow-up question to the conversation chain
            contextMessages.Add(new GroqMessage { role = "user", content = message });

            // Package the payload with the historical message chain
            var payload = new
            {
                model = "llama-3.3-70b-versatile",
                messages = contextMessages.ToArray(),
                temperature = 0.4 // controls how random or predicatble AI is
            };

            var jsonPayload = JsonSerializer.Serialize(payload); 
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            // AI processing data
            try
            {
                var client = _httpClientFactory.CreateClient("GroqClient");
                var response = await client.PostAsync("chat/completions", content);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync(); // Incoming response, see chatbot.js
                    using var doc = JsonDocument.Parse(jsonResponse); // Parse the raw JSON text string into a highly structured, read-only JSON Document tree object
                    
                    var choices = doc.RootElement.GetProperty("choices"); // Dig into the JSON structure to find the "choices" array property returned by the API
                    var aiReply = choices[0].GetProperty("message").GetProperty("content").GetString() ?? "No reply received.";

                    // Save the AI's response into the history chain so it can be referenced next time
                    contextMessages.Add(new GroqMessage { role = "assistant", content = aiReply });

                    // Commit the updated conversation chain back into the Session State
                    HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(contextMessages));

                    return new JsonResult(new { reply = aiReply });
                }

                return new JsonResult(new { reply = $"Error: Server returned status code {response.StatusCode}" });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { reply = $"Error connecting to Groq Cloud: {ex.Message}" });
            }
        }
    }
}

/* 
Model Deprecation WARNING
AI companies update their servers frequently. They phase out older models to replace them with newer, faster ones.
For example, if Meta releases Llama 4 later this year, providers will eventually stop supporting the exact name string "llama-3.3-70b-versatile". If they shut down that specific version, your C# app will send a request, and the cloud will reply with an error saying "Model not found."
---
How to handle this easily:
-If your chatbot suddenly stops responding six months from now, don't panic! Your code isn't broken. You just need to:
-Log into your cloud console account.
-Check their documentation to see what the newest flagship model name is.
-Open your Chat.cshtml.cs file, and change that single line model = "llama-3.3-70b-versatile" to the new model string.
-Once you swap the string name, your app is instantly resurrected and fully updated! It takes 30 seconds to fix.
*/