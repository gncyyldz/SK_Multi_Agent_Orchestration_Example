using _4_Handoff_Orchestration.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.Handoff;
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
    ChatCompletionAgent triageAgent = new ChatCompletionAgent
    {
        Name = "triageAgent",
        Instructions = "Sorunlarý sýnýflandýran müþteri destek agent'ýsýn.",
        Kernel = kernel,
        Description = "Müþteri taleplerini karþýlayan agent."
    };

    ChatCompletionAgent statusAgent = new ChatCompletionAgent
    {
        Name = "statusAgent",
        Instructions = "Sipariþ durumu süreçlerini iþleyen bir agent'sýn.",
        Kernel = kernel,
        Description = "Sipariþ durumunu kontrol eden müþteri destek agent'ý."
    };
    statusAgent.Kernel.Plugins.AddFromObject(new OrderStatusPlugin(), nameof(OrderStatusPlugin));

    ChatCompletionAgent returnAgent = new ChatCompletionAgent
    {
        Name = "returnAgent",
        Instructions = "Sipariþ iade taleplerini yöneten agent'sýn.",
        Kernel = kernel,
        Description = "Sipariþ iadelerini yöneten müþteri destek agent'ý."
    };
    returnAgent.Kernel.Plugins.AddFromObject(new OrderReturnPlugin(), nameof(OrderReturnPlugin));

    ChatCompletionAgent refundAgent = new ChatCompletionAgent
    {
        Name = "refundAgent",
        Instructions = "Sipariþ için geri ödeme iade taleplerini yöneten agent'sýn.",
        Kernel = kernel,
        Description = "Sipariþ için geri ödemeleri yöneten müþteri destek agent'ý."
    };
    refundAgent.Kernel.Plugins.AddFromObject(new OrderRefundPlugin(), nameof(OrderRefundPlugin));


    HandoffOrchestration orchestration = new(OrchestrationHandoffs
                                                .StartWith(triageAgent)
                                                .Add(triageAgent, statusAgent, returnAgent, refundAgent)
                                                .Add(statusAgent, triageAgent, "Sorun sipariþ durumuyla ilgili deðilse bu agent'a yönlendir.")
                                                .Add(returnAgent, triageAgent, "Sorun iade ile ilgili deðilse bu agent'a yönlendir.")
                                                .Add(refundAgent, triageAgent, "Sorun geri ödeme ile ilgili deðilse bu agent'a yönlendir."),
                                                triageAgent,
                                                statusAgent,
                                                returnAgent,
                                                refundAgent)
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
        "'123' numaralý sipariþimle ilgili bilgi istiyorum.",
        runtime);

    string texts = await result.GetValueAsync(TimeSpan.FromSeconds(120));

    result = await orchestration.InvokeAsync(
            "'123' numaralý sipariþimin geri ödeme durumunu öðrenmek istiyorum!",
            runtime);

    texts += $"\n{(await result.GetValueAsync(TimeSpan.FromSeconds(120)))}";
    await runtime.RunUntilIdleAsync();

    return string.Join(" | ", texts);
});

app.Run();