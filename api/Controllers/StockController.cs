using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Data;
using api.Dtos.Stock;
using api.Helpers;
using api.Interfaces;
using api.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace api.Controllers
{
    // [Route] sets the base URL — all methods in this class start with /api/stock
    // Node equivalent: const router = express.Router(); app.use("/api/stock", router)
    [Route("api/stock")]
    // [ApiController] enables: automatic model validation, automatic 400 for bad requests,
    // and automatic [FromBody] inference. Without it, you'd need more boilerplate.
    [ApiController]
    public class StockController : ControllerBase
    {
        // Injected by DI — declared in Program.cs as AddScoped.
        // "readonly" = can only be set in constructor (immutability).
        private readonly ApplicationDBContext _context;
        private readonly IStockRepository _stockRepo;

        // Constructor Injection: .NET auto-passes registered implementations.
        // Node equivalent: there's no DI — you just require() the module.
        public StockController(ApplicationDBContext context, IStockRepository stockRepo)
        {
            _stockRepo = stockRepo;
            _context = context;
        }

        // GET /api/stock?Symbol=AAPL&SortBy=Symbol&PageNumber=1&PageSize=10
        // [FromQuery] auto-binds query string params to QueryObject properties.
        // Node equivalent: router.get("/", authMiddleware, (req, res) => { const { symbol } = req.query; })
        [HttpGet]
        [Authorize] // Requires valid JWT — returns 401 without it
        public async Task<IActionResult> GetAll([FromQuery] QueryObject query)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var stocks = await _stockRepo.GetAllAsync(query);

            // .Select() = .map() in JS — converts each Stock model to a StockDto
            var stockDto = stocks.Select(s => s.ToStockDto()).ToList();

            return Ok(stockDto); // HTTP 200 with JSON body
        }

        // GET /api/stock/5
        // {id:int} = route constraint — only matches integers, rejects /api/stock/abc
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id) // [FromRoute] = req.params.id
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var stock = await _stockRepo.GetByIdAsync(id);

            if (stock == null)
            {
                return NotFound(); // HTTP 404
            }

            return Ok(stock.ToStockDto());
        }

        // POST /api/stock — [FromBody] deserializes JSON body into the DTO
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateStockRequestDto stockDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var stockModel = stockDto.ToStockFromCreateDTO(); // DTO → Model via mapper
            await _stockRepo.CreateAsync(stockModel);

            // HTTP 201 + Location header pointing to GET /api/stock/{id}
            return CreatedAtAction(nameof(GetById), new { id = stockModel.Id }, stockModel.ToStockDto());
        }

        // PUT /api/stock/5 — [FromRoute] for ID, [FromBody] for payload
        [HttpPut]
        [Route("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] UpdateStockRequestDto updateDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var stockModel = await _stockRepo.UpdateAsync(id, updateDto);

            if (stockModel == null)
            {
                return NotFound();
            }

            return Ok(stockModel.ToStockDto());
        }

        // DELETE /api/stock/5
        [HttpDelete]
        [Route("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var stockModel = await _stockRepo.DeleteAsync(id);

            if (stockModel == null)
            {
                return NotFound();
            }

            return NoContent(); // HTTP 204 — standard for successful DELETE
        }

    }
}