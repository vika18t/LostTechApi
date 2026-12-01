using LostTechApi.Models;
using LostTechApi.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;


namespace LostTechApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EquipmentController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(EquipmentStorage.Load());
        }


        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var item = EquipmentStorage.Load().FirstOrDefault(x => x.Id == id);
            if (item == null) return NotFound();
            return Ok(item);
        }


        [HttpGet("available")]
        public IActionResult GetAvailable()
        {
            var items = EquipmentStorage.Load().Where(x => !x.IsRented).ToList();
            return Ok(items);
        }

        [HttpGet("rented")]
        public IActionResult GetRented()
        {
            var items = EquipmentStorage.Load().Where(x => x.IsRented).ToList();
            return Ok(items);
        }

        [HttpGet("search")]
        public IActionResult Search([FromQuery] string? category)
        {
            var items = EquipmentStorage.Load();
            if (!string.IsNullOrWhiteSpace(category))
                items = items.Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
            return Ok(items);
        }

        [HttpGet("filter")]
        public IActionResult Filter([FromQuery] decimal maxPrice)
        {
            var items = EquipmentStorage.Load().Where(x => !x.IsRented && x.PricePerDay <= maxPrice).ToList();
            return Ok(items);
        }

        [HttpGet("statistics")]
        public IActionResult GetStatistics()
        {
            var items = EquipmentStorage.Load();
            var total = items.Count;
            var available = items.Count(x => !x.IsRented);
            var rented = items.Count(x => x.IsRented);
            var avgPrice = total == 0 ? 0 : items.Average(x => x.PricePerDay);
            var mostExpensiveFree = items.Where(x => !x.IsRented).OrderByDescending(x => x.PricePerDay).FirstOrDefault()?.Title;
            var totalRentCost = items.Where(x => x.IsRented).Sum(x => x.PricePerDay * x.RentalDays);

            return Ok(new
            {
                TotalCount = total,
                AvailableCount = available,
                RentedCount = rented,
                AveragePrice = avgPrice,
                MostExpensiveAvailable = mostExpensiveFree,
                TotalRentalCost = totalRentCost
            });
        }

        [HttpPost]
        public IActionResult Create([FromBody] Equipment item)
        {
            if (string.IsNullOrWhiteSpace(item.Title)
                || string.IsNullOrWhiteSpace(item.Category)
                || string.IsNullOrWhiteSpace(item.SerialNumber)
                || item.PricePerDay <= 0)
                return BadRequest("Некорректные данные");

            var items = EquipmentStorage.Load();

            if (items.Any(x => x.SerialNumber.Equals(item.SerialNumber,
                    StringComparison.OrdinalIgnoreCase)))
                return Conflict("Серийный номер уже существует");

            item.Id = items.Count == 0 ? 1 : items.Max(x => x.Id) + 1;
            item.IsRented = false;
            item.Renter = "";
            item.RentalDays = 0;

            items.Add(item);
            EquipmentStorage.Save(items);

            return Created($"/api/equipment/{item.Id}", item);
        }

        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] Equipment updated)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null) return NotFound();
            if (item.IsRented) return Conflict("Устройство выдано, изменение запрещено");

            if (string.IsNullOrWhiteSpace(updated.Title)
                || string.IsNullOrWhiteSpace(updated.Category)
                || string.IsNullOrWhiteSpace(updated.SerialNumber)
                || updated.PricePerDay <= 0)
                return BadRequest("Некорректные данные");

            if (items.Any(x => x.Id != id && x.SerialNumber.Equals(updated.SerialNumber,
                    StringComparison.OrdinalIgnoreCase)))
                return Conflict("Серийный номер уже существует");

            item.Title = updated.Title;
            item.Category = updated.Category;
            item.SerialNumber = updated.SerialNumber;
            item.PricePerDay = updated.PricePerDay;

            EquipmentStorage.Save(items);
            return Ok(item);
        }

        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null) return NotFound();
            if (item.IsRented) return Conflict("Устройство выдано, удаление запрещено");

            items.Remove(item);
            EquipmentStorage.Save(items);
            return NoContent();
        }

        [HttpPost("{id:int}/rent")]
        public IActionResult Rent(int id, [FromBody] RentRequest request)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null) return NotFound();
            if (item.IsRented) return Conflict("Устройство уже выдано");

            if (string.IsNullOrWhiteSpace(request.Renter)
                || request.Days < 1 || request.Days > 30)
                return BadRequest("Некорректные данные аренды");

            item.IsRented = true;
            item.Renter = request.Renter;
            item.RentalDays = request.Days;
            EquipmentStorage.Save(items);

            return Ok(new
            {
                Title = item.Title,
                Renter = item.Renter,
                Days = item.RentalDays,
                TotalCost = item.PricePerDay * item.RentalDays
            });
        }

        [HttpPost("{id:int}/return")]
        public IActionResult Return(int id)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null) return NotFound();
            if (!item.IsRented) return Conflict("Устройство уже свободно");

            item.IsRented = false;
            item.Renter = "";
            item.RentalDays = 0;
            EquipmentStorage.Save(items);

            return Ok(new { Message = "Устройство успешно возвращено" });
        }
    }
}

