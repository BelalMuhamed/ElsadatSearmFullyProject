namespace Application.DTOs
{
    // Used only by the old sales-invoice confirm (kept from the deleted StockDto.cs, D130); rewritten in M7.
    public class ProductStockPerStoreDto
    {
        public string? storeName { get; set; }
        public int storeId { get; set; }
        public bool? isStoreDeleted { get; set; }
        public decimal? avaliableQuantity { get; set; }
        public decimal? withdrawnQuantity { get; set; }
    }

    public class ProductStockDto
    {
        public int productId { get; set; }
        public string? productName { get; set; }
        public bool? isProductDeleted { get; set; }
        public bool? isCategoryDeleted { get; set; }
        public List<ProductStockPerStoreDto> stocks { get; set; } = [];
    }
}
