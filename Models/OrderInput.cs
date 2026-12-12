using System.ComponentModel.DataAnnotations;

namespace TruckFlow.Models;

public class OrderInput
{
    [Required(ErrorMessage = "Вкажіть номер замовлення"), MaxLength(40)]
    [Display(Name = "Номер замовлення")]
    public string OrderNumber { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть вантаж"), MaxLength(160)]
    [Display(Name = "Вантаж")]
    public string Cargo { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть пункт завантаження"), MaxLength(180)]
    [Display(Name = "Пункт завантаження")]
    public string Origin { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть пункт доставки"), MaxLength(180)]
    [Display(Name = "Пункт доставки")]
    public string Destination { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть дату завантаження")]
    [Display(Name = "Дата завантаження")]
    public DateTime LoadingDate { get; set; } = DateTime.Today;

    [Display(Name = "Дата доставки")]
    public DateTime? DeliveryDate { get; set; }

    [Range(0, 999999, ErrorMessage = "Некоректна відстань")]
    [Display(Name = "Відстань, км")]
    public decimal Distance { get; set; }

    [Range(0, 999999999, ErrorMessage = "Некоректна вартість")]
    [Display(Name = "Вартість, ₴")]
    public decimal Price { get; set; }

    [Display(Name = "Статус")]
    public OrderStatus Status { get; set; } = OrderStatus.Planned;

    [Display(Name = "Клієнт")]
    public Guid? ClientId { get; set; }

    [Display(Name = "Водій")]
    public Guid? DriverId { get; set; }

    [Display(Name = "Автомобіль")]
    public Guid? VehicleId { get; set; }

    [MaxLength(2000), Display(Name = "Нотатки")]
    public string Notes { get; set; } = "";

    public static OrderInput From(TransportOrder order) => new()
    {
        OrderNumber = order.OrderNumber,
        Cargo = order.Cargo,
        Origin = order.Origin,
        Destination = order.Destination,
        LoadingDate = order.LoadingDate,
        DeliveryDate = order.DeliveryDate,
        Distance = order.Distance,
        Price = order.Price,
        Status = order.Status,
        ClientId = order.ClientId,
        DriverId = order.DriverId,
        VehicleId = order.VehicleId,
        Notes = order.Notes
    };
}
