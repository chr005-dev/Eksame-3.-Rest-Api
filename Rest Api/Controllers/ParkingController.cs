using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Rest_Api.Authentication;
using Rest_Api.Model;

namespace Rest_Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [EnableCors("AllowAny")]
    public class ParkingController : ControllerBase
    {
        private readonly IParkingRepository _repo;

        public ParkingController(IParkingRepository repo)
        {
            _repo = repo;
        }

        //  GET /<ParkingController>
        //  Gets all parking spaces.
        [ProducesResponseType(StatusCodes.Status200OK)]
        [HttpGet]
        public ActionResult<IEnumerable<ParkingSpace>> GetAll()
        {
            return Ok(_repo.GetAll());
        }

        //  GET /<ParkingController>/1
        //  Gets parkingspace of specifik ID.
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [HttpGet("{id}")]
        public ActionResult<ParkingSpace> GetByID(int id)
        {
            var parkingSpace = _repo.GetByID(id);
            if (parkingSpace == null)
            {
                return NotFound();
            }
            return Ok(parkingSpace);
        }

        //  POST /<ParkingController>/1/status
        //  Updates the parkingspaces status and makes a new object to document status history.
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Authorize(Roles = "Admin")]
        [HttpPost("{id}/status")]
        public ActionResult<ParkingSpace> UpdateStatus(int id, [FromBody] bool isOccupied)
        {
            var updatedParkingSpace = _repo.RegisterStatus(id, isOccupied);

            if (updatedParkingSpace == null)
            {
                return NotFound();
            }

            return Ok(updatedParkingSpace);
        }

        //  GET /<ParkingController>/history
        //  Gets all of the statuschange history.
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Authorize(Roles = "Admin")]
        [HttpGet("history")]
        public ActionResult<IEnumerable<ParkingStatusChange>> GetHistory(
            [FromQuery] int? id,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var history = _repo.GetHistory(id, startDate, endDate);
            return Ok(history);
        }

    }

}

