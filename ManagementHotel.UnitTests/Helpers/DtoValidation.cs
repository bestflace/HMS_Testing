using System.ComponentModel.DataAnnotations;

namespace ManagementHotel.UnitTests.Helpers;

public static class DtoValidation
{
    public static (bool ok, List<ValidationResult> results) Validate(object dto)
    {
        var results = new List<ValidationResult>();
        var ctx = new ValidationContext(dto);
        var ok = Validator.TryValidateObject(dto, ctx, results, validateAllProperties: true);
        return (ok, results);
    }
}
