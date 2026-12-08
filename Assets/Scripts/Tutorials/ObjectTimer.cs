using System.Collections;
using UnityEngine;

/// <summary>
/// Muestra un objeto (por ejemplo, un aviso en pantalla) durante unos segundos y lo vuelve a ocultar.
/// Lo usan GeneradorDeEscena3D (al generar la escena) y ForceJson (al cargar un JSON válido).
/// </summary>
public class ObjectTimer : MonoBehaviour
{
    /// <summary>Objeto que se muestra temporalmente (se arrastra desde la jerarquía).</summary>
    public GameObject objetoAMostrar;

    /// <summary>Segundos que permanece visible.</summary>
    public float segundos = 3.0f;

    /// <summary>
    /// Inicia la secuencia mostrar -> esperar -> ocultar. Se asigna al OnClick de un botón o se llama desde código.
    /// </summary>
    // NOTA: si se llama dos veces seguidas, las dos corrutinas se solapan y la primera oculta el objeto
    // antes de tiempo. Se arregla guardando la corrutina y deteniéndola (StopCoroutine) antes de lanzar otra.
    public void IniciarMostrado()
    {
        StartCoroutine(MostrarYEsconder());
    }

    // NOTA: WaitForSeconds depende de Time.timeScale; si algún día pausas el juego con timeScale = 0,
    // este temporizador no avanzaría. WaitForSecondsRealtime no depende de él.
    IEnumerator MostrarYEsconder()
    {
        // 1. Activar el objeto
        objetoAMostrar.SetActive(true);

        // 2. Esperar los segundos configurados
        yield return new WaitForSeconds(segundos);

        // 3. Volver a desactivarlo
        objetoAMostrar.SetActive(false);
    }
}