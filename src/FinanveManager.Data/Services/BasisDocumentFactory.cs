using FinanveManager.Data.Models;

namespace FinanveManager.Data.Services;

/// <summary>
/// Создаёт первичный документ-основание для платёжной заявки, у которой
/// документ отсутствует (старые данные, импорт банковской выписки).
/// Благодаря этому каждый платёж в реестрах подкреплён документом
/// того же контрагента — «висячих» ссылок не возникает.
/// </summary>
internal static class BasisDocumentFactory
{
    public static Document Create(PaymentRequest request, Contract? contract)
    {
        bool sales = contract?.Direction == ContractDirection.CustomerIncoming;
        decimal gross = request.Amount > 0m ? request.Amount : request.PayableAmount;
        decimal vatRate = request.VatRate > 0m ? request.VatRate : 20m;
        decimal net = request.VatIncluded
            ? Math.Round(gross * 100m / (100m + vatRate), 2, MidpointRounding.AwayFromZero)
            : gross;

        return new Document
        {
            PaymentRequestId = request.Id,
            ContractId = request.ContractId,
            ConstructionObjectId = request.ConstructionObjectId,
            Type = request.Type == RequestType.Advance
                ? DocumentType.Contract
                : sales ? DocumentType.ActS2 : DocumentType.Invoice,
            Number = $"АВТ-{request.Number}",
            Date = DateTime.UtcNow.Date,
            GrossAmount = gross,
            NetAmount = net,
            VatIncluded = request.VatIncluded,
            Currency = request.Currency,
            ActWorkDescription = request.Purpose,
            IsVerifiedByInstruction53 = false
        };
    }
}
