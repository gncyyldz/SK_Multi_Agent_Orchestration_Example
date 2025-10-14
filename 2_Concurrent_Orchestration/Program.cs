using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.Concurrent;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using OpenAI;
using System.ClientModel;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddKernel();
builder.Services.AddOpenAIChatCompletion(
    modelId: "qwen/qwen3-next-80b-a3b-instruct",
    openAIClient: new OpenAIClient(
            credential: new ApiKeyCredential(key: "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"),
            options: new OpenAIClientOptions()
            {
                Endpoint = new Uri("https://openrouter.ai/api/v1")
            }
        )
    );
var app = builder.Build();

app.MapGet("/run", async (Kernel kernel) =>
{
    ChatCompletionAgent physicist = new ChatCompletionAgent
    {
        Name = "physicist",
        Instructions = "Fizik konusunda uzmansýn. Sorulara fizik perspektifinden cevap veriyorsun.",
        Kernel = kernel,
        Description = "Fizik konusunda uzman agent."
    };

    ChatCompletionAgent chemist = new ChatCompletionAgent
    {
        Name = "chemist",
        Instructions = "Kimya konusunda uzmansýn. Sorulara kimya perspektifinden cevap veriyorsun.",
        Kernel = kernel,
        Description = "Kimya konusunda uzman agent."
    };


    ConcurrentOrchestration orchestration = new(physicist, chemist)
    {
        LoggerFactory = LoggerFactory.Create(builder => builder.AddConsole()),
        StreamingResponseCallback = async (response, final) =>
        {
            if (response.AuthorName != null)
            {
                Console.WriteLine($"\n[{response.AuthorName}]: {response.Content}");
            }
            else
            {
                Console.WriteLine($"[System]: {response.Content}");
            }
        }
    };

    InProcessRuntime runtime = new();
    await runtime.StartAsync();

    OrchestrationResult<string[]> result = await orchestration.InvokeAsync(
        "Sýcaklýk nedir?",
        runtime);

    string[] texts = await result.GetValueAsync(TimeSpan.FromSeconds(120));
    await runtime.RunUntilIdleAsync();

    return string.Join(" | ", texts);
});

app.Run();