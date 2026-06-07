using AppointmentSchedulingAssistant.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddSingleton(sp =>
{
    var kernelBuilder = Kernel.CreateBuilder();

    kernelBuilder.AddGoogleAIGeminiChatCompletion(
        modelId: builder.Configuration["Gemini:ModelId"]!,
        apiKey : builder.Configuration["Gemini:ApiKey"]!
        );
    kernelBuilder.Plugins.AddFromType<AppointmentPlugin>("AppointmentPlugin");

    return kernelBuilder.Build();
});
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton(new ConcurrentDictionary<string, List<ChatTurn>>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/chat", async (
    ChatRequest request,
    Kernel kernel,
    ConcurrentDictionary<string, List<ChatTurn>> conversations,
    IWebHostEnvironment environment,
    ILogger<Program> logger) =>
{
    var sessionId = string.IsNullOrWhiteSpace(request.SessionId)
        ? Guid.NewGuid().ToString("N")
        : request.SessionId.Trim();

    var message = request.Message?.Trim();
    if (string.IsNullOrWhiteSpace(message))
    {
        return Results.BadRequest(new { error = "Message is required." });
    }

    var conversation = conversations.GetOrAdd(sessionId, _ => new List<ChatTurn>());
    string transcript;

    lock (conversation)
    {
        var recentTurns = conversation.TakeLast(12).Select(turn => $"{turn.Role}: {turn.Content}");
        transcript = string.Join(Environment.NewLine, recentTurns);
        conversation.Add(new ChatTurn("User", message));
    }

    var settings = new OpenAIPromptExecutionSettings
    {
        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
    };

    var prompt = $"""
    You are an appointment scheduling assistant.

    Your tasks:
    - Extract appointment intent.
    - Extract exam type, such as MRI, CT, X-Ray, or Ultrasound.
    - Extract requested date range.
    - Call the appointment search function when the user asks about availability.
    - Return available appointment options.
    - Do not confirm appointment until user selects a slot.
    - If the user selects a slot, hold it before asking for any remaining confirmation details.
    - Keep replies concise and conversational.

    Conversation so far:
    {transcript}

    Current user message:
    {message}
    """;

    string reply;

    try
    {
        var result = await kernel.InvokePromptAsync(prompt, new(settings));
        reply = result.ToString();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Chat completion failed.");

        var statusCode = ex.Message.Contains("429", StringComparison.OrdinalIgnoreCase)
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status503ServiceUnavailable;

        return Results.Json(new
        {
            error = statusCode == StatusCodes.Status429TooManyRequests
                ? "Gemini is currently rate-limited or out of quota. Please try again later or use a different Gemini API key."
                : "The scheduling assistant is temporarily unavailable. Please check the Gemini API key and model configuration.",
            details = environment.IsDevelopment() ? ex.Message : null
        }, statusCode: statusCode);
    }

    lock (conversation)
    {
        conversation.Add(new ChatTurn("Assistant", reply));
    }

    return Results.Ok(new
    {
        sessionId,
        reply
    });
});
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public record ChatRequest(
    string SessionId,
    string Message);

public record ChatTurn(
    string Role,
    string Content);
