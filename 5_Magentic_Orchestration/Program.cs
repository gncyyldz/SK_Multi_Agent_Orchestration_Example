using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Magentic;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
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
    ChatCompletionAgent researchAgent = new ChatCompletionAgent
    {
        Name = "researchAgent",
        Instructions = "Bir araştırmacısın. Ek hesaplama ve nicel analize gerek kalmadan bilgiye ulaşabilmektesin.",
        Kernel = kernel,
        Description = "Web aramalarına erişimi olan yardımcı bir agent."
    };


    ChatCompletionAgent coderAgent = new ChatCompletionAgent
    {
        Name = "coderAgent",
        Instructions = "Soruları kod kullanarak çözmektesin. Detaylı analiz ve hesaplama süreçleri sağlıyorsun.",
        Kernel = kernel,
        Description = "Verileri işlemek ve analiz etmek için kod yazan ve çalıştıran agent."
    };

    StandardMagenticManager manager =
            new(kernel.GetRequiredService<IChatCompletionService>(), new OpenAIPromptExecutionSettings())
            {
                MaximumInvocationCount = 5,
            };

    MagenticOrchestration orchestration = new(manager, researchAgent, coderAgent)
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
        """
            Farklı makine öğrenimi model mimarilerinin enerji verimliliği üzerine bir rapor hazırlıyorum. 
            ResNet-50, BERT-base ve GPT-2 modellerinin standart veri kümeleri üzerinde (örneğin; ResNet için ImageNet, BERT için GLUE, GPT-2 için WikiText) tahmini eğitim ve çıkarım (inference) enerji tüketimlerini karşılaştır!
            Daha sonra, her biri için CO₂ emisyonlarını tahmin et. Her modelin Azure Standard_NC6s_v3 sanal makinesi üzerinde 24 saay boyunca eğitildiğini varsay.
        """,
        runtime);

    string texts = await result.GetValueAsync(TimeSpan.FromSeconds(120));

    await runtime.RunUntilIdleAsync();

    return string.Join(" | ", texts);
});

app.Run();