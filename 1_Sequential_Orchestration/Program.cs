using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.Sequential;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;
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
    ChatCompletionAgent coder = new ChatCompletionAgent
    {
        Name = "coderAgent",
        Instructions = "Sen kod yazýyorsun.",
        Kernel = kernel,
        Description = "Kod yazan agent."
    };

    ChatCompletionAgent analyst = new ChatCompletionAgent
    {
        Name = "analyst",
        Instructions = "Sen yazýlan kodu analiz ediyorsun.",
        Kernel = kernel,
        Description = "Kod analiz eden agent."
    };


    SequentialOrchestration orchestration = new(coder, analyst)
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

    OrchestrationResult<string> result = await orchestration.InvokeAsync(
        "1'den 100'e kadar olan tüm sayýlarý ekrana yazan C# kodunu yaz ve analiz ederek deðerlendir.",
        runtime);

    string text = await result.GetValueAsync(TimeSpan.FromSeconds(120));
    await runtime.RunUntilIdleAsync();

    return text;
});

app.Run();