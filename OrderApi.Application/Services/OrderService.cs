using OrderApi.Application.DTOs;
using OrderApi.Application.DTOs.Conversions;
using OrderApi.Application.Interfaces;
using Polly;
using Polly.Registry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace OrderApi.Application.Services
{
    public class OrderService(IOrder orderInterface,HttpClient httpClient,
        ResiliencePipelineProvider<string> resiliencePipeline) : IOrderServices
    {

        //Get Product
        public async Task<ProductDTO> GetProduct(int productId)
        {
            //call product Api using HttpClient
            // Redirect this call to the Api Gateway since product Api is not response to outsider.
            var getProduct = await httpClient.GetAsync($"/api/products/{productId}");
            if (!getProduct.IsSuccessStatusCode)
                return null!;

            var product = await getProduct.Content.ReadFromJsonAsync<ProductDTO>();
            return product!;
        }

        //Get user
        public async Task<AppUserDTO> GetUser(int userId)
        {
            //call product Api using HttpClient
            var getUser = await httpClient.GetAsync($"api/authentication/{userId}");
            if (!getUser.IsSuccessStatusCode)
                return null!;

            var user = await getUser.Content.ReadFromJsonAsync<AppUserDTO>();
            return user!;
        }

        // Get order details by id
        public async Task<OrderDetailsDTO> GetOrderDetails(int orderId)
        {
            //Prepare order
            var order = await orderInterface.FindByIdAsync(orderId);
            if (order is null || order!.Id <=0)
                return null!;

            // Get retry pipeline
            var retryPipeline = resiliencePipeline.GetPipeline("my-retry-pipeline");

            //Prepare product
            var productDTO = await retryPipeline.ExecuteAsync(async token => await GetProduct(order.ProductId));

            // prepare client 
            var appUserDTO = await retryPipeline.ExecuteAsync(async token => await GetUser(order.ClientId));

            // product order deatails
            return new OrderDetailsDTO
                (
                order.Id,
                productDTO.Id,
                appUserDTO.Id,
                appUserDTO.Name,
                appUserDTO.Email,
                appUserDTO.Address,
                appUserDTO.TelephoneNumber,
                productDTO.Name,
                order.PurchaseQuantity,
                productDTO.Price,
                productDTO.Quantity * order.PurchaseQuantity,
                order.OrderedDate
                );

        }

        // Get orders by client id 
        public async Task<IEnumerable<OrderDTO>> GetOrdersByClientId(int ClientId)
        {
            // Get all client's orders 
            var orders = await orderInterface.GetOrdersAsync(o => o.ClientId == ClientId);
            if (!orders.Any()) return null!;

            //Convert from entity to DTO
            var (_, _orders) = OrderConversion.FromEntity(null, orders);
            return _orders!;
        }
    }
}
