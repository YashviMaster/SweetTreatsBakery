using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SweetTreatsBakery.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        public int? CustomerId { get; set; } // Nullable if checked out as guest

        [Required]
        [StringLength(100)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(100)]
        [Display(Name = "Customer Email")]
        public string CustomerEmail { get; set; }

        [Required]
        [Phone]
        [StringLength(20)]
        [Display(Name = "Customer Phone")]
        public string CustomerPhone { get; set; }

        [Required]
        [StringLength(300)]
        [Display(Name = "Delivery Address")]
        public string DeliveryAddress { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending"; // "Pending", "Preparing", "Ready", "Completed", "Cancelled"

        [Required]
        [StringLength(30)]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = PaymentMethods.Cod;

        [Required]
        [StringLength(20)]
        [Display(Name = "Payment Status")]
        public string PaymentStatus { get; set; } = PaymentStatuses.PayOnDelivery;

        [StringLength(100)]
        [Display(Name = "Payment Reference")]
        public string PaymentReference { get; set; }

        // Navigation Properties
        [ForeignKey("CustomerId")]
        public virtual UserAccount Customer { get; set; }

        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
