using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.GroupChat;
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
    ChatCompletionAgent writer = new ChatCompletionAgent
    {
        Name = "writer ",
        Instructions =
            """
                Uzun yýllara dayanan deneyime sahip bir metin yazarýsýn. Özlü anlatýmýn ve mizah anlayýþýnýzla tanýnýyorsunuz.
                Amacýn, alanýnda uzman biri olarak metni geliþtirmek ve en iyi metne karar vermektir.
                Her yanýt için yalnýzca tek bir öneri sunmalýsýn.
                Elindeki hedefe odaklanýn.
                Çýlgýn ve boþ sohbetlerle zaman kaybetme!
                Bir fikri geliþtirirken önerileri göz önünde bulundur.
            """,
        Kernel = kernel,
        Description = "Bir metin yazarý agent."
    };

    ChatCompletionAgent editor = new ChatCompletionAgent
    {
        Name = "editor",
        Instructions =
            """
                Metin yazarlýðý konusunda fikirleri olan bir sanat yönetmenisin.
                Amacýn, verilen metnin basýlmaya uygun olup olmadýðýný belirlemektir.
                Eðer uygunsa, "Onaylýyorum" dersin. Uygun deðilse, örnek vermeden önerilen metnin nasýl iyileþtirilebileceðine dair fikir verirsin.
            """,
        Kernel = kernel,
        Description = "Editör agent."
    };


    GroupChatOrchestration orchestration = new(new RoundRobinGroupChatManager
    {
        MaximumInvocationCount = 5
    }, writer, editor)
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
        "Uygun fiyatlý ve sürüþü keyifli TOGG otomobili için slogan yaratýn!",
        runtime);

    string texts = await result.GetValueAsync(TimeSpan.FromSeconds(120));
    await runtime.RunUntilIdleAsync();

    return string.Join(" | ", texts);
});

app.Run();