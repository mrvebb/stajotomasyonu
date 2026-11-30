using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace StajOtomasyonu.Web.Infrastructure;

// Onay kutusunun işaretlenmesini zorunlu kılar (ör. beyan onayı).
// [Range(typeof(bool), "true", "true")] tarayıcıda sayı aralığı olarak denetlendiği için
// işaretli kutuyu da hatalı sayıyordu; bu kural tarayıcıda _ValidationScriptsPartial'daki "isaretli" adaptörüyle çalışır.
[AttributeUsage(AttributeTargets.Property)]
public class IsaretlenmeliAttribute : ValidationAttribute, IClientModelValidator
{
    public override bool IsValid(object? value) => value is true;

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-isaretli", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
