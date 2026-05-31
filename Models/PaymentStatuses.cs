namespace SweetTreatsBakery.Models
{
    public static class PaymentStatuses
    {
        public const string Paid = "Paid";
        public const string PayOnDelivery = "PayOnDelivery";

        public static string GetDisplayName(string status)
        {
            return status switch
            {
                Paid => "Paid",
                PayOnDelivery => "Pay on Delivery",
                _ => status ?? "Unknown"
            };
        }
    }
}
