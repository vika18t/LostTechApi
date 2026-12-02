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
    
            var items = EquipmentStorage.Load();
       
            return Ok(ApiResponse<List<Equipment>>.Ok(
                items, "Список оборудования получен"));
        }


        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var item = EquipmentStorage.Load().FirstOrDefault(x => x.Id == id);
            if (item == null)
                return NotFound(ApiResponse<Equipment>.Fail("Оборудование не найдено"));
         
            return Ok(ApiResponse<Equipment>.Ok(item, "Оборудование найдено"));

        }

        [HttpGet("available")]
        public IActionResult GetAvailable()
        {
            var items = EquipmentStorage.Load().Where(x => !x.IsRented).ToList();
            return Ok(ApiResponse<List<Equipment>>.Ok(items, "Cвободное оборудование получено"));
        }

        [HttpGet("rented")]
        public IActionResult GetRented()
        {
            var items = EquipmentStorage.Load().Where(x => x.IsRented).ToList();
            return Ok(ApiResponse<List<Equipment>>.Ok(items, "Выданное оборудование получено"));
        }

        [HttpGet("search")]
        public IActionResult Search([FromQuery] string? category)
        {
            var items = EquipmentStorage.Load();
            if (!string.IsNullOrWhiteSpace(category))
                items = items.Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
            return Ok(ApiResponse<List<Equipment>>.Ok(items, "Поиск выполнен"));
        }

        [HttpGet("filter")]
        public IActionResult Filter([FromQuery] decimal maxPrice)
        {
            var items = EquipmentStorage.Load().Where(x => !x.IsRented && x.PricePerDay <= maxPrice).ToList();
            return Ok(ApiResponse<List<Equipment>>.Ok(items, "Фильтрация выполнена"));
        }

        [HttpGet("statistics")]
        public IActionResult GetStatistics()
        {
            var equipment = EquipmentStorage.Load();

            var total = equipment.Count;
            var available = equipment.Count(x => !x.IsRented);
            var rented = equipment.Count(x => x.IsRented);
            var avgPrice = total == 0 ? 0 : equipment.Average(x => x.PricePerDay);
            var mostExpensiveFree = equipment.Where(x => !x.IsRented).OrderByDescending(x => x.PricePerDay).FirstOrDefault()?.Title;
            var totalRentCost = equipment.Where(x => x.IsRented).Sum(x => x.PricePerDay * x.RentalDays);

            var stats = new
            {
                TotalCount = total,
                AvailableCount = available,
                RentedCount = rented,
                AveragePrice = avgPrice,
                MostExpensiveAvailable = mostExpensiveFree,
                TotalRentalCost = totalRentCost
            };
            return Ok(ApiResponse<object>.Ok(stats,"Статистика получена"));
        }

        [HttpPost]
        public IActionResult Create([FromBody] Equipment item)
        {
            if (string.IsNullOrWhiteSpace(item.Title)
                || string.IsNullOrWhiteSpace(item.Category)
                || string.IsNullOrWhiteSpace(item.SerialNumber)
                || item.PricePerDay <= 0)
                return BadRequest(ApiResponse<Equipment>.Fail("Некорректные данные"));

            var items = EquipmentStorage.Load();

            if (items.Any(x => x.SerialNumber.Equals(item.SerialNumber,
                    StringComparison.OrdinalIgnoreCase)))
                return Conflict(ApiResponse<Equipment>.Fail("Серийный номер уже существует"));

            item.Id = items.Count == 0 ? 1 : items.Max(x => x.Id) + 1;
            item.IsRented = false;
            item.Renter = "";
            item.RentalDays = 0;

            items.Add(item);
            EquipmentStorage.Save(items);

            return Created($"/api/equipment/{item.Id}",
            ApiResponse<Equipment>.Ok(item, "Оборудование добавлено"));
        }

        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] Equipment updated)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null) 
                return NotFound(ApiResponse<Equipment>.Fail("Оборудование не найдено"));
            if (item.IsRented) 
                return Conflict(ApiResponse<Equipment>.Fail("Нельзя изменить выданное устройство."));

            if (string.IsNullOrWhiteSpace(updated.Title)
                || string.IsNullOrWhiteSpace(updated.Category)
                || string.IsNullOrWhiteSpace(updated.SerialNumber)
                || updated.PricePerDay <= 0)
                return BadRequest(ApiResponse<Equipment>.Fail("Некорректныен данные"));

            if (items.Any(x => x.Id != id && x.SerialNumber.Equals(updated.SerialNumber,StringComparison.OrdinalIgnoreCase)))
                return Conflict(ApiResponse<Equipment>.Fail("Серийный номер уже используется"));

            item.Title = updated.Title;
            item.Category = updated.Category;
            item.SerialNumber = updated.SerialNumber;
            item.PricePerDay = updated.PricePerDay;

            EquipmentStorage.Save(items);

            return Ok(ApiResponse<Equipment>.Ok(item, "Оборудование обновлено"));

        }

        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null)
                return NotFound(ApiResponse<object>.Fail("Оборудование не найдено"));
            if (item.IsRented) 
                return Conflict(ApiResponse<object>.Fail("Нельзя удалить выданное устройство"));

            items.Remove(item);
            EquipmentStorage.Save(items);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Оборудование удалено",
                Data = null
            });


        }

        [HttpPost("{id:int}/rent")]
        public IActionResult Rent(int id, [FromBody] RentRequest request)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null) 
                return NotFound(ApiResponse<object>.Fail("Оборудование не найдено"));
            if (item.IsRented) 
                return Conflict(ApiResponse<object>.Fail("Устройство уже выдано"));

            if (string.IsNullOrWhiteSpace(request.Renter)
                || request.Days < 1 || request.Days > 30)
                return BadRequest(ApiResponse<object>.Fail("Некорректные данные аренды"));

            item.IsRented = true;
            item.Renter = request.Renter;
            item.RentalDays = request.Days;
            EquipmentStorage.Save(items);

            var rentData = new
            {
                Title = item.Title,
                Renter = item.Renter,
                Days = item.RentalDays,
                TotalCost = item.PricePerDay * item.RentalDays
            };
            return Ok(ApiResponse<Equipment>.Ok(item, "Оборудование выдано"));
        }

        [HttpPost("{id:int}/return")]
        public IActionResult Return(int id)
        {
            var items = EquipmentStorage.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null)
                return NotFound(ApiResponse<object>.Fail("Оборудование не найдено"));
            if (!item.IsRented)
                return Conflict(ApiResponse<object>.Fail("Устройство уже свободно"));

            item.IsRented = false;
            item.Renter = "";
            item.RentalDays = 0;
            EquipmentStorage.Save(items);

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Устройство успешно возвращено",
                Data = null
            });

        }
    }
}

