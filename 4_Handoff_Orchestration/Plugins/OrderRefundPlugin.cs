using Microsoft.SemanticKernel;

namespace _4_Handoff_Orchestration.Plugins
{
    public sealed class OrderRefundPlugin
    {
        [KernelFunction]
        public string ProcessReturn(string orderId, string reason) => $"'{orderId}' numaralı siparişin para iadesi başarıyla sağlanmıştır.";
    }
}
