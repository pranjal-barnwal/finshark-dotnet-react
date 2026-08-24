using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Dtos.Stock;
using api.Interfaces;
using api.Mappers;
using api.Models;
using Newtonsoft.Json;

namespace api.Service
{
    // Calls the Financial Modeling Prep external API to fetch stock data by symbol.
    // Node equivalent: a service file that uses axios to call a third-party REST API.
    public class FMPService : IFMPService
    {
        // HttpClient is injected via AddHttpClient<> in Program.cs.
        // .NET manages connection pooling — you should NOT create new HttpClient per request.
        // Node equivalent: an axios instance with base config.
        private HttpClient _httpClient;
        private IConfiguration _config;
        public FMPService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }
        public async Task<Stock> FindStockBySymbolAsync(string symbol)
        {
            try
            {
                // $"..." is string interpolation (like JS template literals `${var}`)
                var result = await _httpClient.GetAsync($"https://financialmodelingprep.com/api/v3/profile/{symbol}?apikey={_config["FMPKey"]}");
                if (result.IsSuccessStatusCode)
                {
                    var content = await result.Content.ReadAsStringAsync();
                    // Deserialize JSON string into C# objects (like JSON.parse() in JS)
                    var tasks = JsonConvert.DeserializeObject<FMPStock[]>(content);
                    var stock = tasks[0];
                    if (stock != null)
                    {
                        // Convert external API model → our internal Stock model via mapper
                        return stock.ToStockFromFMP();
                    }
                    return null;
                }
                return null;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return null;
            }
        }
    }
}