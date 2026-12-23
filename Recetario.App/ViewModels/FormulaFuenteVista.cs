using Recetario.Core.Calculo;

namespace Recetario.App.ViewModels;

/// <summary>
/// Vista de fórmula para UNA fuente: su nombre y los renglones ya calculados
/// (gramos + % según la vista activa). Es solo un "sobre" para mostrar en
/// pantalla — no vive en la BD ni se guarda nunca.
/// </summary>
public class FormulaFuenteVista
{
    public string NombreFuente { get; set; } = string.Empty;

    public List<RenglonFormula> Renglones { get; set; } = [];
}
