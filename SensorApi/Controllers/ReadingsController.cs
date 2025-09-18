using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SensorApi.Data;

namespace SensorApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReadingsController : ControllerBase
    {
        private readonly SensorDbContext _db;

        public ReadingsController(SensorDbContext db)
        {
            _db = db;
        }

        [HttpGet("recent")]
        public async Task<IActionResult> GetRecent([FromQuery] int limit = 1000)
        {
            limit = Math.Clamp(limit, 1, 100000);
            var data = await _db.Readings
                .OrderByDescending(r => r.Timestamp)
                .Take(limit)
                .OrderBy(r => r.Timestamp)
                .ToListAsync();
            return Ok(data);
        }

        [HttpGet("range")]
        public async Task<IActionResult> GetRange([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            if (from >= to)
            {
                return BadRequest("from must be earlier than to");
            }
            var data = await _db.Readings
                .Where(r => r.Timestamp >= from && r.Timestamp <= to)
                .OrderBy(r => r.Timestamp)
                .ToListAsync();
            return Ok(data);
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats([FromQuery] int minutes = 1)
        {
            minutes = Math.Clamp(minutes, 1, 60);
            var cutoff = DateTime.UtcNow.AddMinutes(-minutes);
            var query = _db.Readings.Where(r => r.Timestamp >= cutoff);

            var count = await query.CountAsync();
            var avg = count > 0 ? await query.AverageAsync(r => r.Value) : 0;
            var max = count > 0 ? await query.MaxAsync(r => r.Value) : 0;
            var min = count > 0 ? await query.MinAsync(r => r.Value) : 0;

            return Ok(new { count, avg, max, min });
        }
    }
}


