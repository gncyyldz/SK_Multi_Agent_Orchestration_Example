using Microsoft.SemanticKernel;

namespace _4_Handoff_Orchestration.Plugins
{
    public sealed class OrderStatusPlugin
    {
        [KernelFunction]
        public string CheckOrderStatus(string orderId) => $"'{orderId}' numaralı siparişiniz kargoya verilmiştir. 2-3 gün içerisinde tarafınıza ulaşacaktır.";
    }
}
