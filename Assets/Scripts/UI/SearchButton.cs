using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Buscador de objetos del menú de objetos: filtra la lista de nombres disponibles (ChatSample.AllObjectsList)
/// según el texto escrito y lo muestra. Reload se enlaza al cambio de texto del campo de búsqueda.
/// </summary>
public class SearchButton : MonoBehaviour
{
    /// <summary>Texto donde se muestra la lista filtrada.</summary>
    [SerializeField] TextMeshProUGUI objectList;
    /// <summary>Campo de texto de búsqueda.</summary>
    [SerializeField] TMP_InputField input;

    // NOTA: se guarda la referencia a la lista estática al crearse el componente. Funciona porque ChatSample
    // la vacía y rellena (Clear/Add) sin crear una nueva, pero si algún día la reasignase, aquí quedaría obsoleta.
    // Usar ChatSample.AllObjectsList directamente evita ese riesgo.
    List<string> AllObjectsList = ChatSample.AllObjectsList;

    /// <summary>
    /// Actualiza el texto con "List: " + los objetos cuyo nombre contiene lo escrito (sin distinguir mayúsculas).
    /// Con el campo vacío muestra todos.
    /// </summary>
    // NOTA 1: input.text nunca es null en TMP_InputField, y string.IsNullOrEmpty(input.text) cubre las tres
    // comprobaciones de la condición.
    // NOTA 2: concatenar con "+=" dentro de un bucle crea un string nuevo en cada vuelta. Con
    // string.Join(", ", AllObjectsList.Where(...)) (System.Linq) se evita esto y también el recorte de la última coma.
    // NOTA 3: Contains(texto, StringComparison.OrdinalIgnoreCase) evita llamar a ToLower() por cada elemento.
    public void Reload()
    {
        if (input.text == "" || input.text == null || input.text.Length < 1) { objectList.text = "List: " + string.Join(", ", AllObjectsList); Debug.Log(string.Join(", ", AllObjectsList)); }
        else
        {
            objectList.text = "List: ";
            for (int i = 0; i < AllObjectsList.Count; i++)
            {
                if (AllObjectsList[i].ToLower().Contains(input.text.ToLower()))
                {
                    objectList.text += AllObjectsList[i] + ", ";
                }
            }
            // Quitar la última ", " (solo si hubo coincidencias: "List: " mide 6 caracteres)
            if (objectList.text.Length > 6)
                objectList.text = objectList.text.Substring(0, objectList.text.Length - 2);
        }
    }
}