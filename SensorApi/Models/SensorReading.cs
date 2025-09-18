using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SensorApi.Models
{
    public class SensorReading
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [MaxLength(64)]
        public string SensorId { get; set; } = string.Empty;

        public double Value { get; set; }

        // UTC time stored as DateTime for better SQLite translation support
        public DateTime Timestamp { get; set; }
    }
}


