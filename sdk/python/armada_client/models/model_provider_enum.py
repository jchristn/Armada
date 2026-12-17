from ..enums import OpenStrEnum


class ModelProviderEnum(OpenStrEnum):
    ANTHROPIC = "Anthropic"
    AZURE_OPEN_AI = "AzureOpenAI"
    BEDROCK = "Bedrock"
    GEMINI = "Gemini"
    OLLAMA = "Ollama"
    OLLAMA_CLOUD = "OllamaCloud"
    OPEN_AI = "OpenAI"
    OPEN_AI_COMPATIBLE = "OpenAICompatible"
    VERTEX_AI = "VertexAI"
    VOYAGE_AI = "VoyageAI"
    XAI = "XAI"
