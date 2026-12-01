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

        //GET ALL PARKING SPACES
        [ProducesResponseType(StatusCodes.Status200OK)]
        [HttpGet]
        public ActionResult<IEnumerable<ParkingSpace>> GetAll()
        {
            return Ok(_repo.GetAll());
        }

        //GET PARKING SPACE BY ID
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
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [Authorize(AuthenticationSchemes = RaspberryPiApiKeyHandler.SchemeName)]
        [HttpPost("{id}/status")]
        public ActionResult<ParkingSpace> UpdateStatus(
            int id, [FromBody] bool isOccupied)
        {
            var updatedParkingSpace =
                _repo.RegisterStatus(id, isOccupied);

            if (updatedParkingSpace == null)
            {
                return NotFound();
            }

            return Ok(updatedParkingSpace);
        }






    }

}

