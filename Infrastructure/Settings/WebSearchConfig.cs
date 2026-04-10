namespace Infrastructure.Settings
{
    public class WebSearchConfig
    {
        public TavilyConfig? Tavily { get; set; }
        public OpenAiSearchConfig? OpenAi { get; set; }
        // Futuro: BingConfig?, GoogleConfig?, SerpApiConfig?
    }

    public class OpenAiSearchConfig
    {
        /// <summary>Si vacío, reutiliza la ApiKey de Infrastructure.OpenAiApiKey</summary>
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "gpt-4o-mini";
    }

    public class TavilyConfig
    {
        public string ApiKey { get; set; } = "";
    }
}
