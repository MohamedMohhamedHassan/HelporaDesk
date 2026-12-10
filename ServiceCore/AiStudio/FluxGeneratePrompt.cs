namespace ServiceCore.AiStudio
{
    /// <summary>
    /// Formats free-form user requests for FLUX.1-dev text-to-image generation.
    /// </summary>
    public static class FluxGeneratePrompt
    {
        public static string WrapUserInstruction(string userPrompt) =>
            $"""
            Create a new image from this user request: {userPrompt.Trim()}

            Build a coherent, high-quality image by making the prompt precise across:
            SUBJECT, ACTION, ENVIRONMENT, COMPOSITION, LIGHTING, STYLE, MATERIALS, CAMERA, and QUALITY.

            Follow the user's explicit request above. Use realistic detail, coherent anatomy, natural materials, physically plausible lighting, sharp subject detail, and high-quality rendering. Do not add text, logos, watermarks, borders, UI elements, or unrelated objects unless explicitly requested.
            """;
    }
}
