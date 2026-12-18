using System;
using LaNieve.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace LaNieve.Infrastructure.Migrations
{
    [DbContext(typeof(LaNieveDbContext))]
    partial class LaNieveDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder.HasAnnotation("ProductVersion", "8.0.11");

            modelBuilder.Entity("LaNieve.Core.Entities.Category", b =>
            {
                b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
                b.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
                b.HasKey("Id");
                b.ToTable("Categories");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.Product", b =>
            {
                b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
                b.Property<int>("CategoryId").HasColumnType("INTEGER");
                b.Property<decimal>("CostPrice").HasPrecision(18, 2).HasColumnType("TEXT");
                b.Property<bool>("IsActive").HasColumnType("INTEGER");
                b.Property<int>("MinStock").HasColumnType("INTEGER");
                b.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
                b.Property<decimal>("SalePrice").HasPrecision(18, 2).HasColumnType("TEXT");
                b.Property<string>("Sku").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
                b.Property<int>("StockQuantity").HasColumnType("INTEGER");
                b.HasKey("Id");
                b.HasIndex("CategoryId");
                b.HasIndex("Sku").IsUnique();
                b.ToTable("Products");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.Sale", b =>
            {
                b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
                b.Property<DateTime>("CreatedAt").HasColumnType("TEXT");
                b.Property<string>("SaleNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
                b.Property<decimal>("Total").HasPrecision(18, 2).HasColumnType("TEXT");
                b.HasKey("Id");
                b.HasIndex("SaleNumber").IsUnique();
                b.ToTable("Sales");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.SaleItem", b =>
            {
                b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
                b.Property<int>("ProductId").HasColumnType("INTEGER");
                b.Property<int>("Quantity").HasColumnType("INTEGER");
                b.Property<int>("SaleId").HasColumnType("INTEGER");
                b.Property<decimal>("Subtotal").HasPrecision(18, 2).HasColumnType("TEXT");
                b.Property<decimal>("UnitPrice").HasPrecision(18, 2).HasColumnType("TEXT");
                b.HasKey("Id");
                b.HasIndex("ProductId");
                b.HasIndex("SaleId");
                b.ToTable("SaleItems");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.StockMovement", b =>
            {
                b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
                b.Property<DateTime>("CreatedAt").HasColumnType("TEXT");
                b.Property<string>("Notes").HasMaxLength(500).HasColumnType("TEXT");
                b.Property<int>("ProductId").HasColumnType("INTEGER");
                b.Property<int>("Quantity").HasColumnType("INTEGER");
                b.Property<string>("Type").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
                b.HasKey("Id");
                b.HasIndex("ProductId");
                b.ToTable("StockMovements");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.Product", b =>
            {
                b.HasOne("LaNieve.Core.Entities.Category", "Category")
                    .WithMany("Products")
                    .HasForeignKey("CategoryId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
                b.Navigation("Category");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.SaleItem", b =>
            {
                b.HasOne("LaNieve.Core.Entities.Product", "Product")
                    .WithMany("SaleItems")
                    .HasForeignKey("ProductId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
                b.HasOne("LaNieve.Core.Entities.Sale", "Sale")
                    .WithMany("Items")
                    .HasForeignKey("SaleId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
                b.Navigation("Product");
                b.Navigation("Sale");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.StockMovement", b =>
            {
                b.HasOne("LaNieve.Core.Entities.Product", "Product")
                    .WithMany("StockMovements")
                    .HasForeignKey("ProductId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
                b.Navigation("Product");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.Category", b =>
            {
                b.Navigation("Products");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.Product", b =>
            {
                b.Navigation("SaleItems");
                b.Navigation("StockMovements");
            });

            modelBuilder.Entity("LaNieve.Core.Entities.Sale", b =>
            {
                b.Navigation("Items");
            });
#pragma warning restore 612, 618
        }
    }
}
