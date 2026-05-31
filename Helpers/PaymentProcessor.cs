using System;
using System.Linq;
using SweetTreatsBakery.Models;

namespace SweetTreatsBakery.Helpers
{
    public class PaymentResult
    {
        public bool Success { get; set; }
        public string PaymentStatus { get; set; }
        public string PaymentReference { get; set; }
        public string ErrorMessage { get; set; }

        public static PaymentResult Succeeded(string paymentStatus, string paymentReference)
        {
            return new PaymentResult
            {
                Success = true,
                PaymentStatus = paymentStatus,
                PaymentReference = paymentReference
            };
        }

        public static PaymentResult Failed(string message)
        {
            return new PaymentResult
            {
                Success = false,
                ErrorMessage = message
            };
        }
    }

    public static class PaymentProcessor
    {
        public static PaymentResult Process(CheckoutViewModel checkout, decimal amount)
        {
            switch (checkout.PaymentMethod)
            {
                case PaymentMethods.Upi:
                    return ProcessUpi(checkout, amount);
                case PaymentMethods.CreditDebit:
                    return ProcessCard(checkout, amount);
                case PaymentMethods.Cod:
                    return PaymentResult.Succeeded(PaymentStatuses.PayOnDelivery, null);
                default:
                    return PaymentResult.Failed("Unsupported payment method.");
            }
        }

        private static PaymentResult ProcessUpi(CheckoutViewModel checkout, decimal amount)
        {
            var txnId = checkout.UpiTransactionId?.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(txnId))
            {
                return PaymentResult.Failed("UPI transaction ID is required.");
            }

            // Simulated verification: reject obviously fake IDs used for testing failures
            if (txnId.Equals("INVALID", StringComparison.OrdinalIgnoreCase))
            {
                return PaymentResult.Failed("UPI payment could not be verified. Check the transaction ID and try again.");
            }

            var reference = $"{checkout.UpiApp} | TXN:{txnId} | ${amount:F2}";
            return PaymentResult.Succeeded(PaymentStatuses.Paid, reference);
        }

        private static PaymentResult ProcessCard(CheckoutViewModel checkout, decimal amount)
        {
            var digits = new string((checkout.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());

            if (!PassesLuhnCheck(digits))
            {
                return PaymentResult.Failed("Card number is invalid.");
            }

            if (!IsValidExpiry(checkout.CardExpiry, out _))
            {
                return PaymentResult.Failed("Card expiry date is invalid or has passed.");
            }

            // Simulated decline for a known test failure card
            if (digits == "4000000000000002")
            {
                return PaymentResult.Failed("Payment declined by the bank. Try another card or use UPI/COD.");
            }

            var lastFour = digits.Substring(digits.Length - 4);
            var authCode = $"STB{DateTime.UtcNow:HHmmss}";
            var reference = $"****{lastFour} | Auth:{authCode} | ${amount:F2}";
            return PaymentResult.Succeeded(PaymentStatuses.Paid, reference);
        }

        public static bool PassesLuhnCheck(string cardNumber)
        {
            if (string.IsNullOrWhiteSpace(cardNumber))
            {
                return false;
            }

            var digits = cardNumber.Where(char.IsDigit).ToArray();
            if (digits.Length < 13 || digits.Length > 19)
            {
                return false;
            }

            int sum = 0;
            bool alternate = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int n = digits[i] - '0';
                if (alternate)
                {
                    n *= 2;
                    if (n > 9)
                    {
                        n -= 9;
                    }
                }

                sum += n;
                alternate = !alternate;
            }

            return sum % 10 == 0;
        }

        public static bool IsValidExpiry(string expiry, out DateTime expiryDate)
        {
            expiryDate = default;
            if (string.IsNullOrWhiteSpace(expiry))
            {
                return false;
            }

            var parts = expiry.Replace(" ", string.Empty).Split('/');
            if (parts.Length != 2 || parts[0].Length != 2 || parts[1].Length != 2)
            {
                return false;
            }

            if (!int.TryParse(parts[0], out int month) || !int.TryParse(parts[1], out int yearTwoDigit))
            {
                return false;
            }

            if (month < 1 || month > 12)
            {
                return false;
            }

            int year = 2000 + yearTwoDigit;
            expiryDate = new DateTime(year, month, DateTime.DaysInMonth(year, month));
            return expiryDate >= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        }
    }
}
