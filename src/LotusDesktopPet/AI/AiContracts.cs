namespace LotusDesktopPet.AI;

/// <summary>Future AI response contract. The desktop app remains offline until the user explicitly configures an AI provider.</summary>
public enum PetEmotion { Neutral, Happy, Shy, Curious, Surprised, Sad, Angry, Sleepy }
public enum PetAction { None, Idle, Blink, TouchHead, Walk, Sit, Sleep, Think, Special }
public sealed record AiReply(string Text, PetEmotion Emotion, PetAction Action);
public sealed record ChatTurn(string Role, string Content, DateTimeOffset Timestamp);

/// <summary>Provider boundary for a later Ollama / OpenAI-compatible integration.</summary>
public interface IAiProvider
{
    string Name { get; }
    Task<AiReply> ReplyAsync(string userMessage, IReadOnlyList<ChatTurn> history, CancellationToken cancellationToken);
}
