using Common.Dto;
using ZimmerMatch.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Repository.Entities;
using Service.Interfaces;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ZimmerMatch.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AvailabilityController : ControllerBase
    {
        private readonly IService<AvailabilityDto> _service;
        private readonly IZimmerService _zimmerService;

        public AvailabilityController(IService<AvailabilityDto> service, IZimmerService zimmerService)
        {
            _service = service;
            _zimmerService = zimmerService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                var availabilities = await _service.GetAll();
                return Ok(availabilities);
            }
            catch
            {
                return StatusCode(500, "Failed to retrieve availabilities.");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var availability = await _service.GetById(id);
                if (availability == null)
                    return NotFound();

                return Ok(availability);
            }
            catch
            {
                return StatusCode(500, "Failed to retrieve availability.");
            }
        }
        [HttpGet("zimmer/{zimmerId}")]
        public async Task<IActionResult> GetByZimmer(int zimmerId)
        {
            try
            {
                var availabilities = await _service.GetAll();

                var result = availabilities
                    .Where(a => a.ZimmerId == zimmerId)
                    .ToList();

                return Ok(result);
            }
            catch
            {
                return StatusCode(500, "Failed to retrieve availability.");
            }
        }

        [HttpPost]
        [Authorize(Roles = "Owner,Admin")]
        public async Task<IActionResult> Post([FromBody] AvailabilityDto availability)
        {
            if (availability == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                if (!await CanManageZimmer(availability.ZimmerId)) return Forbid();

                var newAvailability = await _service.AddItem(availability);
                return Ok(newAvailability);
            }
            catch
            {
                return StatusCode(500, "Failed to create availability.");
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Owner,Admin")]
        public async Task<IActionResult> Put(int id,[FromBody] AvailabilityDto availability)
        {
            if (availability == null || !ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var existing = await _service.GetById(id);
                if (existing == null) return NotFound();
                if (!await CanManageZimmer(existing.ZimmerId) || !await CanManageZimmer(availability.ZimmerId))
                    return Forbid();

                var updatedAvailability = await _service.UpdateItem(id, availability);
                if (updatedAvailability == null)
                    return NotFound();

                return Ok(updatedAvailability);
            }
            catch
            {
                return StatusCode(500, "Failed to update availability.");
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Owner,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var existing = await _service.GetById(id);
                if (existing == null) return NotFound();
                if (!await CanManageZimmer(existing.ZimmerId)) return Forbid();

                await _service.DeleteItem(id);
                return NoContent();
            }
            catch
            {
                return StatusCode(500, "Failed to delete availability.");
            }
        }

        // Owners can manage dates only for their own properties
        private async Task<bool> CanManageZimmer(int zimmerId)
        {
            if (User.IsInRole("Admin")) return true;

            var zimmer = await _zimmerService.GetById(zimmerId);
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return zimmer != null && zimmer.OwnerId.ToString() == userId;
        }
    }
}
