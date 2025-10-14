using Microsoft.SemanticKernel;

namespace _4_Handoff_Orchestration.Plugins
{
    public sealed class OrderReturnPlugin
    {
        [KernelFunction]
        public string ProcessReturn(string orderId, string reason) => $"'{orderId}' numaralı siparişinizin iadesi başarıyla sağlanmıştır.";
    }
}
