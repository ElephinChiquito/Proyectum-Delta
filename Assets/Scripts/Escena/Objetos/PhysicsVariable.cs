using UnityEngine;

/// <summary>
/// Guarda si un objeto de la sala tiene físicas activadas.
/// Se añade a los objetos personalizados al crearlos (GeneradorDeEscena3D) y lo leen:
/// - FlyCamera: para decidir si el jugador puede agarrar el objeto;
/// - ClickMenu: para mostrar/cambiar el toggle de físicas en el editor;
/// - GeneradorDeEscena3D.RellenarObjeto3D: para guardarlo en el JSON.
/// </summary>
public class PhysicsVariable : MonoBehaviour
{
    /// <summary>True = el objeto tiene físicas (se puede mover/agarrar).</summary>
    public bool value = true;

    /// <summary>Activa o desactiva las físicas del objeto.</summary>
    public void SetValue(bool x) { value = x; }

    /// <summary>Devuelve si el objeto tiene físicas.</summary>
    public bool GetValue() { return value; }
}