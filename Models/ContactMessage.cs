using System;
using System.ComponentModel.DataAnnotations;

namespace SweetTreatsBakery.Models
{
    public class ContactMessage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Your Name")]
        public string SenderName { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(100)]
        [Display(Name = "Your Email")]
        public string SenderEmail { get; set; }

        [Required]
        [StringLength(150)]
        public string Subject { get; set; }

        [Required]
        [StringLength(1000)]
        public string Message { get; set; }

        public DateTime SubmittedDate { get; set; } = DateTime.Now;

        public bool IsRead { get; set; } = false;
    }
}
