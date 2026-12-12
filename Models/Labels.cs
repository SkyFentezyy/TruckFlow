using System.Globalization;

namespace TruckFlow.Models;

public static class Labels
{
    public static string ToLabel(this OrderStatus status) => status switch
    {
        OrderStatus.Draft => "Чернетка",
        OrderStatus.Planned => "Заплановано",
        OrderStatus.InTransit => "У рейсі",
        OrderStatus.Delivered => "Доставлено",
        OrderStatus.Cancelled => "Скасовано",
        _ => status.ToString()
    };

    public static string BadgeClass(this OrderStatus status) => status switch
    {
        OrderStatus.Draft => "badge-neutral",
        OrderStatus.Planned => "badge-info",
        OrderStatus.InTransit => "badge-warn",
        OrderStatus.Delivered => "badge-good",
        OrderStatus.Cancelled => "badge-bad",
        _ => "badge-neutral"
    };

    public static string ToLabel(this TaskStatus status) => status switch
    {
        TaskStatus.Open => "Відкрите",
        TaskStatus.InProgress => "У роботі",
        TaskStatus.Done => "Виконане",
        _ => status.ToString()
    };

    public static string BadgeClass(this TaskStatus status) => status switch
    {
        TaskStatus.Open => "badge-info",
        TaskStatus.InProgress => "badge-warn",
        _ => "badge-good"
    };

    public static string ToLabel(this TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "Низький",
        TaskPriority.Normal => "Звичайний",
        TaskPriority.High => "Високий",
        _ => priority.ToString()
    };

    public static string BadgeClass(this TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "badge-neutral",
        TaskPriority.Normal => "badge-info",
        _ => "badge-bad"
    };

    public static string ToMoney(this decimal value) =>
        value.ToString("N2", CultureInfo.GetCultureInfo("uk-UA"));
    public static string ToDate(this DateTime value) => value.ToString("dd.MM.yyyy");
    public static string ToDate(this DateTime? value) => value?.ToString("dd.MM.yyyy") ?? "—";
    public static string ToDateTime(this DateTime value) => value.ToString("dd.MM.yyyy HH:mm");
    public static string ToDateTime(this DateTime? value) => value?.ToString("dd.MM.yyyy HH:mm") ?? "—";
}
