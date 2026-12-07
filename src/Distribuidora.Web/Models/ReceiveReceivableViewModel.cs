using System.ComponentModel.DataAnnotations;
using Distribuidora.Core.Contracts;

namespace Distribuidora.Web.Models;

public sealed class ReceiveReceivableViewModel
{
    public long Id { get; set; }
    [Required, DataType(DataType.Date)] public DateOnly ReceivedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public ReceivablePaymentPreviewDto? Preview { get; set; }
}
