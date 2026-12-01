using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace lts.DTOs
{
    public class FrameLookupRequest
    {
        [Required]
        public string DroneId { get; set; } = string.Empty;

        [Required]
        public DateTimeOffset? Utc { get; init; }
    }
}
