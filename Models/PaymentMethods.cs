namespace SweetTreatsBakery.Models
{
    public static class PaymentMethods
    {
        public const string Upi = "UPI";
        public const string CreditDebit = "CreditDebit";
        public const string Cod = "COD";

        public static string GetDisplayName(string method)
        {
            return method switch
            {
                Upi => "UPI",
                CreditDebit => "Credit / Debit Card",
                Cod => "Cash on Delivery (COD)",
                _ => method ?? "Cash on Delivery (COD)"
            };
        }

        public static bool IsValid(string method)
        {
            return method == Upi || method == CreditDebit || method == Cod;
        }
    }
}
