using UnityEngine;

/// <summary>
/// Controla el cuadro de ayuda (tooltip) con los controles. El jugador lo oculta/muestra con la tecla H
/// (ver FlyCamera.FreeCameraCode), y el programa lo oculta automáticamente al abrir menús.
/// Recuerda si el jugador lo ocultó A MANO para no volver a mostrarlo al cerrar un menú.
/// </summary>
// NOTA: los nombres de métodos empiezan en minúscula (toggleToolTipVisibility, setToolTipVisibility);
// en C# lo habitual es PascalCase. Si los renombras y están enlazados en algún OnClick del Inspector,
// hay que volver a asignarlos.
public class HideToolTipToggle : MonoBehaviour
{
    /// <summary>Objeto del tooltip que se muestra/oculta.</summary>
    [SerializeField] GameObject toolTip;

    // True si el jugador ocultó el tooltip con la tecla H
    private bool wasToolTipHidden = false;

    /// <summary>
    /// Alterna la visibilidad (tecla H) y recuerda la decisión del jugador:
    /// si estaba visible y lo oculta, wasToolTipHidden pasa a true; si estaba oculto y lo muestra, a false.
    /// </summary>
    public void toggleToolTipVisibility()
    {
        wasToolTipHidden = toolTip.activeSelf;

        toolTip.SetActive(!toolTip.activeSelf);
    }

    /// <summary>
    /// Fija la visibilidad desde el programa (por ejemplo, al abrir o cerrar menús).
    /// Solo se muestra si x es true Y (el jugador no lo ocultó a mano O forceSet es true).
    /// </summary>
    /// <param name="x">Si debería verse.</param>
    /// <param name="forceSet">True para ignorar que el jugador lo ocultó (se usa al arrancar).</param>
    public void setToolTipVisibility(bool x, bool forceSet)
    {
        toolTip.SetActive(x && (!wasToolTipHidden || forceSet));
    }
}