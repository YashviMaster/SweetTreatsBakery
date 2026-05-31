using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using SweetTreatsBakery.Helpers;

namespace SweetTreatsBakery.Models
{
    public class CheckoutViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [StringLength(100)]
        [Display(Name = "Customer Email")]
        public string CustomerEmail { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone]
        [StringLength(20)]
        [Display(Name = "Customer Phone")]
        public string CustomerPhone { get; set; }

        [Required(ErrorMessage = "Delivery address is required.")]
        [StringLength(300)]
        [Display(Name = "Delivery Address")]
        public string DeliveryAddress { get; set; }

        [Required(ErrorMessage = "Please select a payment method.")]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = PaymentMethods.Cod;

        [Display(Name = "UPI App")]
        public string UpiApp { get; set; }

        [Display(Name = "UPI Transaction ID")]
        public string UpiTransactionId { get; set; }

        [Display(Name = "Card Number")]
        public string CardNumber { get; set; }

        [Display(Name = "Name on Card")]
        public string CardHolderName { get; set; }

        [Display(Name = "Expiry (MM/YY)")]
        public string CardExpiry { get; set; }

        [Display(Name = "CVV")]
        public string CardCvv { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!PaymentMethods.IsValid(PaymentMethod))
            {
                yield return new ValidationResult("Please select a valid payment method.", new[] { nameof(PaymentMethod) });
                yield break;
            }

            if (PaymentMethod == PaymentMethods.Upi)
            {
                if (string.IsNullOrWhiteSpace(UpiApp))
                {
                    yield return new ValidationResult("Please select your UPI app.", new[] { nameof(UpiApp) });
                }

                var txnId = UpiTransactionId?.Trim();
                if (string.IsNullOrWhiteSpace(txnId) || txnId.Length < 12 || !txnId.All(c => char.IsLetterOrDigit(c)))
                {
                    yield return new ValidationResult("Enter a valid UPI transaction ID (12+ letters/numbers from your payment app).", new[] { nameof(UpiTransactionId) });
                }
            }
            else if (PaymentMethod == PaymentMethods.CreditDebit)
            {
                if (string.IsNullOrWhiteSpace(CardHolderName) || CardHolderName.Trim().Length < 2)
                {
                    yield return new ValidationResult("Enter the name printed on your card.", new[] { nameof(CardHolderName) });
                }

                var digits = new string((CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
                if (!PaymentProcessor.PassesLuhnCheck(digits))
                {
                    yield return new ValidationResult("Enter a valid card number.", new[] { nameof(CardNumber) });
                }

                if (!PaymentProcessor.IsValidExpiry(CardExpiry, out _))
                {
                    yield return new ValidationResult("Enter a valid expiry date (MM/YY) that has not passed.", new[] { nameof(CardExpiry) });
                }

                var cvv = CardCvv?.Trim() ?? string.Empty;
                if (cvv.Length < 3 || cvv.Length > 4 || !cvv.All(char.IsDigit))
                {
                    yield return new ValidationResult("Enter a valid 3 or 4 digit CVV.", new[] { nameof(CardCvv) });
                }
            }
        }

        public Order ToOrder(int? customerId, decimal totalAmount, string paymentStatus, string paymentReference)
        {
            return new Order
            {
                CustomerId = customerId,
                CustomerName = CustomerName?.Trim(),
                CustomerEmail = CustomerEmail?.Trim(),
                CustomerPhone = CustomerPhone?.Trim(),
                DeliveryAddress = DeliveryAddress?.Trim(),
                PaymentMethod = PaymentMethod,
                PaymentStatus = paymentStatus,
                PaymentReference = paymentReference,
                TotalAmount = totalAmount,
                OrderDate = DateTime.Now,
                Status = "Pending"
            };
        }
    }
}
