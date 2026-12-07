using System.ComponentModel.DataAnnotations;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Web.Models;

public sealed class ManageRouteViewModel
{
    [Range(1, int.MaxValue)] public int SellerId { get; set; }
    [Required, DataType(DataType.DateTime)]
    [Display(Name = "Início da nova rota (horário local)")]
    public DateTime EffectiveAtLocal { get; set; } = DateTime.Now.AddDays(2);
    public IReadOnlyList<UserDto> Sellers { get; set; } = [];
    public IReadOnlyList<RouteVisitDto> CurrentVisits { get; set; } = [];
    public IReadOnlyList<RoutePlanDto> Plans { get; set; } = [];
    public List<RouteEntryEditViewModel> Entries { get; set; } = [];
}

public sealed class RouteEntryEditViewModel
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    [Range(1, int.MaxValue)] public int VisitCode { get; set; }
    [Range(1, int.MaxValue)] public int VisitOrder { get; set; }
}
