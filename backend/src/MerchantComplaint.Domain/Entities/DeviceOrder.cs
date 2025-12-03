using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MerchantComplaint.Domain.Entities
{
    public class DeviceOrder
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Merchant")]
        public int MerchantId { get; set; }
        public Merchant Merchant { get; set; }

        [Required]
        [StringLength(255)]
        public string DeviceOrderId { get; set; }

        [StringLength(100)]
        public string? DeviceType { get; set; }

        [StringLength(255)]
        public string? SerialNumber { get; set; }

        public DateTime? InstallationDate { get; set; }

        [StringLength(50)]
        public string? Status { get; set; }
    }
}