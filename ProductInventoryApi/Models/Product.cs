using System.ComponentModel.DataAnnotations;

namespace ProductInventoryApi.Models
{
    public class Product
    {
        public int Id { get; set; }  // Primary key

        [Required]
        //[StringLength(100, ErrorMessage = "Product name must not exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        //[StringLength(1000, ErrorMessage = "Description must not exceed 1000 characters.")]
        public string? Description { get; set; }

        [Required]
        //[Range(0, 1_000_000, ErrorMessage = "Price must be between 0 and 1,000,000.")]
        public int Price { get; set; }

        [Required]
        //[Range(0, 1_000_000, ErrorMessage = "StockQuantity must be between 0 and 1,000,000.")]
        public int StockQuantity { get; set; }

        [Required]
        //[StringLength(100, ErrorMessage = "Category must not exceed 100 characters.")]
        public string Category { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;  // Soft delete flag
    }

    public class IdRequest
    {
        public int Id { get; set; }
    }
}
